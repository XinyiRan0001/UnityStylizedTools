using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Role = VRL.Stylized.CharacterPreset.Role;

namespace VRL.Stylized
{
    public sealed partial class StylizedModelWindow
    {
        bool checkerOpen, managerOpen, scanUV=true, includeLight, includeRenderer;
        CharacterPreset characterPreset;
        StylizedOutlineFeature renderTarget;
        List<ModelCompatibility.Finding> findings;
        List<Renderer> lastMeshes=new List<Renderer>();
        List<Material> targets=new List<Material>();
        readonly List<Role> roles=new List<Role>();
        readonly List<int> mapping=new List<int>();
        string presetStatus;

        internal static Role GuessRole(Material m,string names)
        {
            if (m.GetFloat("_HairEnabled")>.5f) return Role.Hair;
            if (m.GetFloat("_ClothEnabled")>.5f) return Role.Cloth;
            if (m.GetFloat("_FaceEnabled")>.5f) return Role.Face;
            if (m.GetFloat("_SkinEnabled")>.5f) return Role.Skin;
            Role Guess(string value)
            {
                value=value.ToLowerInvariant();
                bool Has(params string[] words) => System.Array.Exists(words,value.Contains);
                if (Has("hair","bangs","fringe","髪","发","髮")) return Role.Hair;
                if (Has("eye","iris","pupil","brow","lash","眼","眉","瞳")) return Role.Eye;
                if (Has("face","head","顔","脸","臉")) return Role.Face;
                if (Has("skin","body","肌","皮肤")) return Role.Skin;
                if (Has("cloth","dress","pants","skirt","shirt","coat","fabric","服","衣","裙")) return Role.Cloth;
                return Role.Other;
            }
            var role=Guess(m.name);
            return role==Role.Other ? Guess(names) : role;
        }

        void Remap()
        {
            mapping.Clear();
            for (int i=0;i<targets.Count;i++)
                mapping.Add(characterPreset ? characterPreset.Match(targets[i],roles[i]) : -1);
            presetStatus=null;
        }

        static List<StylizedOutlineFeature> Features()
        {
            var result=new List<StylizedOutlineFeature>();
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)) return result;
            using var so=new SerializedObject(pipeline);
            var list=so.FindProperty("m_RendererDataList");
            if (list!=null)
                for (int i=0;i<list.arraySize;i++)
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue is UniversalRendererData data)
                        foreach (var f in data.rendererFeatures)
                            if (f is StylizedOutlineFeature feature && feature.isActive && !result.Contains(feature)) result.Add(feature);
            return result;
        }

        void DrawCharacterTools()
        {
            bool setup=workspace==Tab.Setup;
            if (setup)
            {
                if (!Section(ref checkerOpen,"Model Compatibility Checker")) return;
            }
            else if (!Section(ref managerOpen,"Character Preset Manager")) return;
            var meshes=Renderers();
            var mats=new List<Material>();
            foreach (var r in meshes)
                foreach (var m in r.sharedMaterials)
                    if (IsToon(m) && !mats.Contains(m)) mats.Add(m);
            if (!System.Linq.Enumerable.SequenceEqual(meshes,lastMeshes) || !System.Linq.Enumerable.SequenceEqual(mats,targets))
            {
                lastMeshes=meshes;
                targets=mats;
                findings=null;
                roles.Clear();
                foreach (var m in mats)
                {
                    var users=meshes.FindAll(r=>System.Array.IndexOf(r.sharedMaterials,m)>=0);
                    roles.Add(GuessRole(m,users.Count==1 ? users[0].name : ""));
                }
                Remap();
            }
            if (setup)
            {
                EditorGUILayout.LabelField($"{meshes.Count} renderers · {mats.Count} active Toon materials");
                scanUV=EditorGUILayout.Toggle("Sample UV overlap",scanUV);
                using (new EditorGUI.DisabledScope(meshes.Count==0))
                    if (GUILayout.Button("Scan Current Model")) findings=ModelCompatibility.Scan(meshes,scanUV);
                EditorGUILayout.HelpBox("Scan again after edits. Sampling can miss small overlaps. Mirrored UVs may be intentional.",MessageType.Info);
                if (findings!=null)
                {
                    int errors=findings.FindAll(f=>f.level==MessageType.Error).Count;
                    int warnings=findings.FindAll(f=>f.level==MessageType.Warning).Count;
                    EditorGUILayout.LabelField($"{errors} errors · {warnings} warnings · {findings.Count-errors-warnings} notes");
                    foreach (var f in findings)
                    {
                        EditorGUILayout.BeginHorizontal();
                        EditorGUILayout.HelpBox(f.text,f.level);
                        if (GUILayout.Button("Ping",GUILayout.Width(46))) EditorGUIUtility.PingObject(f.target);
                        EditorGUILayout.EndHorizontal();
                    }
                }
                return;
            }
            if (!managerOpen) return;
            if (mats.Count==0)
            {
                EditorGUILayout.HelpBox("Choose a scene root and apply Toon or exit Original comparison first.",MessageType.Info);
                return;
            }
            var chosen=(CharacterPreset)EditorGUILayout.ObjectField("Character preset",characterPreset,typeof(CharacterPreset),false);
            if (chosen!=characterPreset) { characterPreset=chosen; Remap(); }
            EditorGUILayout.HelpBox("Review roles before saving. Choose a source for each target before applying. Skip leaves it unchanged. Shared materials affect every user.",MessageType.Info);
            var labels=new List<string>{"Skip"};
            if (characterPreset)
            {
                foreach (var entry in characterPreset.entries)
                    labels.Add($"{labels.Count}. {entry.label.Replace('/','-')} ({entry.role})");
                if (GUILayout.Button("Auto Match Again")) Remap();
            }
            var options=labels.ToArray();
            for (int i=0;i<mats.Count;i++)
            {
                var m=mats[i];
                var r=meshes.Find(x=>System.Array.IndexOf(x.sharedMaterials,m)>=0);
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField($"{i+1}. {m.name} · {r.name}",EditorStyles.boldLabel);
                var role=(Role)EditorGUILayout.EnumPopup("Target role",roles[i]);
                if (role!=roles[i])
                {
                    roles[i]=role;
                    mapping[i]=characterPreset ? characterPreset.Match(m,role) : -1;
                }
                if (characterPreset)
                    mapping[i]=EditorGUILayout.Popup("Apply from",Mathf.Clamp(mapping[i]+1,0,options.Length-1),options)-1;
                EditorGUILayout.EndVertical();
            }
            includeLight=EditorGUILayout.ToggleLeft("Include scene lighting",includeLight);
            if (includeLight)
            {
                if (!lightingKey) lightingKey=FindKey();
                lightingKey=(Light)EditorGUILayout.ObjectField("Directional light",lightingKey,typeof(Light),true);
                if (!lightingKey || lightingKey.type!=LightType.Directional || EditorUtility.IsPersistent(lightingKey))
                    EditorGUILayout.HelpBox("Choose a scene directional light.",MessageType.Warning);
                else if (characterPreset && !characterPreset.HasKey) EditorGUILayout.HelpBox("No lighting stored. Apply skips the light.",MessageType.Info);
            }
            includeRenderer=EditorGUILayout.ToggleLeft("Include shared URP effects",includeRenderer);
            if (includeRenderer)
            {
                var features=Features();
                if (features.Count==0)
                {
                    renderTarget=null;
                    EditorGUILayout.HelpBox("Enable VRL Rendering on the Rendering tab first.",MessageType.Warning);
                }
                else
                {
                    var names=features.ConvertAll(f=>System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(f)));
                    renderTarget=features[EditorGUILayout.Popup("Renderer",Mathf.Max(0,features.IndexOf(renderTarget)),names.ToArray())];
                    if (characterPreset && !characterPreset.HasRenderer) EditorGUILayout.HelpBox("No renderer settings stored. Apply skips URP effects.",MessageType.Info);
                }
            }
            if (includeLight || includeRenderer)
                EditorGUILayout.HelpBox("These options affect the scene or shared renderer, including other characters. Lighting can add or disable the VRL light rig.",MessageType.Warning);
            var key=includeLight ? lightingKey : null;
            var feature=includeRenderer ? renderTarget : null;
            using (new EditorGUI.DisabledScope((includeLight && (!key || key.type!=LightType.Directional || EditorUtility.IsPersistent(key))) || (includeRenderer && !feature)))
            {
                if (GUILayout.Button("Save New Character Preset"))
                {
                    string path=EditorUtility.SaveFilePanelInProject("Save Character Preset","CharacterStyle","asset","Save all active Toon materials.");
                    if (!string.IsNullOrEmpty(path))
                    {
                        characterPreset=CharacterPreset.Save(path,mats,roles,key,feature);
                        Remap();
                        presetStatus="Saved "+AssetDatabase.GetAssetPath(characterPreset);
                    }
                }
                if (characterPreset)
                {
                    int count=mapping.FindAll(x=>x>=0).Count;
                    using (new EditorGUI.DisabledScope(count==0 && !(key && characterPreset.HasKey) && !(feature && characterPreset.HasRenderer)))
                        if (GUILayout.Button($"Apply Preset · {count} of {mats.Count} materials"))
                        {
                            characterPreset.Apply(mats,mapping,key,feature);
                            presetStatus="Applied. Use Undo to revert the entire change.";
                            findings=null;
                        }
                }
            }
            if (!string.IsNullOrEmpty(presetStatus)) EditorGUILayout.HelpBox(presetStatus,MessageType.Info);
        }
    }
}
