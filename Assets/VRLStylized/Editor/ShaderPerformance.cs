using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Experimental.Rendering;

namespace VRL.Stylized
{
    internal sealed class ShaderPerformance
    {
        internal int renderers, skinned, slots, cuts, dynamicMasks;
        internal long triangles, bytes;
        internal readonly Dictionary<Material,int> materials=new Dictionary<Material,int>();
        internal readonly Dictionary<Texture,long> textures=new Dictionary<Texture,long>();
        internal readonly List<string> notes=new List<string>();
        internal readonly List<Material> mismatches=new List<Material>();
        internal static bool Toon(Material m) => m && m.shader && m.shader.name=="VRL/Stylized Toon";

        internal static long Estimate(Texture t)
        {
            long total=0;
            int layers=t is Cubemap ? 6 : t is Texture2DArray array ? array.depth :
                t is CubemapArray cubes ? cubes.cubemapCount*6 : 1;
            if (t.graphicsFormat==GraphicsFormat.None) return 0;
            for (int i=0;i<t.mipmapCount;i++)
            {
                int depth=t is Texture3D volume ? Mathf.Max(1,volume.depth>>i) : 1;
                total+=(long)GraphicsFormatUtility.ComputeMipmapSize(Mathf.Max(1,t.width>>i),
                    Mathf.Max(1,t.height>>i),t.graphicsFormat)*depth*layers;
            }
            return total;
        }

        internal static ShaderPerformance Analyze(List<Renderer> meshes)
        {
            var report=new ShaderPerformance();
            foreach (var r in meshes)
            {
                if (!r || !r.enabled || !r.gameObject.activeInHierarchy || r.forceRenderingOff) continue;
                var mesh=UVRegionGeometry.MeshOf(r);
                if (!mesh || mesh.subMeshCount==0) continue;
                report.renderers++;
                if (r is SkinnedMeshRenderer) report.skinned++;
                var frame=r.GetComponent<FaceFrame>();
                if (frame && frame.enabled && frame.dynamicHair && frame.hairSource && frame.faceMaterial &&
                    Toon(frame.faceMaterial) && frame.faceMaterial.GetFloat("_FringeEnabled")>.5f) report.dynamicMasks++;
                var slots=r.sharedMaterials;
                if (slots.Length>4) report.notes.Add(r.name+" uses "+slots.Length+" slots. Review material splits.");
                for (int i=0;i<slots.Length;i++)
                {
                    var m=slots[i];
                    if (!m) continue;
                    report.slots++;
                    int sub=Mathf.Min(i,mesh.subMeshCount-1);
                    if (mesh.GetTopology(sub)==MeshTopology.Triangles) report.triangles+=mesh.GetIndexCount(sub)/3;
                    report.materials.TryGetValue(m,out int count);
                    report.materials[m]=count+1;
                }
            }
            var signatures=new Dictionary<string,Material>();
            var images=new Dictionary<Hash128,Texture>();
            foreach (var m in report.materials.Keys)
            {
                if (!m.shader) continue;
                if (Toon(m))
                {
                    bool clip=m.IsKeywordEnabled("_ALPHATEST_ON");
                    if (clip) report.cuts++;
                    if (clip!=(m.GetFloat("_AlphaClip")>.5f)) report.mismatches.Add(m);
                }
                var sig=new System.Text.StringBuilder();
                sig.Append(m.shader.GetInstanceID()).Append('|').Append(m.renderQueue).Append('|')
                    .Append(m.enableInstancing).Append('|').Append(string.Join(",",m.shaderKeywords.OrderBy(x=>x)));
                for (int i=0;i<m.shader.GetPropertyCount();i++)
                {
                    string k=m.shader.GetPropertyName(i);
                    sig.Append('|');
                    switch (m.shader.GetPropertyType(i))
                    {
                        case ShaderPropertyType.Texture:
                            var t=m.GetTexture(k);
                            sig.Append(t ? t.GetInstanceID() : 0).Append(m.GetTextureScale(k).ToString("F5")).Append(m.GetTextureOffset(k).ToString("F5"));
                            if (!t || report.textures.ContainsKey(t)) break;
                            long size=Estimate(t);
                            report.textures.Add(t,size);
                            report.bytes+=size;
                            if (size>=16L*1024*1024) report.notes.Add(t.name+" is at least 16 MiB. Review mobile max size and compression.");
                            if (t is Texture2D tex && tex.isReadable) report.notes.Add(t.name+" keeps a CPU copy. Check tool requirements before disabling Read/Write.");
                            var hash=t.imageContentsHash;
                            if (hash.isValid && images.TryGetValue(hash,out var match))
                                report.notes.Add(t.name+" and "+match.name+" have matching image hashes. Check import settings before sharing.");
                            else if (hash.isValid) images.Add(hash,t);
                            break;
                        case ShaderPropertyType.Color: sig.Append(m.GetColor(k).ToString("F5")); break;
                        case ShaderPropertyType.Vector: sig.Append(m.GetVector(k).ToString("F5")); break;
                        case ShaderPropertyType.Int: sig.Append(m.GetInteger(k)); break;
                        default: sig.Append(m.GetFloat(k).ToString("F5")); break;
                    }
                }
                string key=sig.ToString();
                if (signatures.TryGetValue(key,out var other))
                    report.notes.Add(m.name+" and "+other.name+" have matching shader properties (rounded). Check for redundant materials.");
                else signatures.Add(key,m);
            }
            int Enabled(string k) => report.materials.Keys.Count(m=>Toon(m) && m.GetFloat(k)>.5f);
            int flow=report.materials.Keys.Count(m=>Toon(m) && m.GetFloat("_HairEnabled")>.5f && m.GetFloat("_HairFlowStrength")>0);
            if (flow>0) report.notes.Add($"Standard · {flow} hair materials use flow sampling. Compare highlight direction before disabling.");
            int layers=Enabled("_MatCapEnabled")+Enabled("_SkinEnabled")+Enabled("_ClothEnabled")+Enabled("_StylizedSpecular");
            if (layers>0) report.notes.Add($"Mobile · {layers} optional surface effects configured across materials. Review the optimization preview for visual changes.");
            if (report.dynamicMasks>0) report.notes.Add("Dynamic hair draws a mask per eligible camera. Consider a baked mask for characters without strand animation.");
            return report;
        }

        internal static string Effects(Material m)
        {
            if (!Toon(m)) return m.shader ? m.shader.name : "Missing shader";
            var list=new List<string>();
            bool On(string k) => m.GetFloat(k)>.5f;
            if (On("_HairEnabled")) list.Add("Hair");
            else
            {
                if (On("_ClothEnabled")) list.Add("Cloth");
                if (On("_StylizedSpecular")) list.Add("Specular");
            }
            if (On("_SkinEnabled")) list.Add("Skin");
            if (On("_FaceEnabled")) list.Add("Face SDF");
            if (On("_FringeEnabled")) list.Add("Bangs");
            if (On("_MatCapEnabled")) list.Add("MatCap");
            if (On("_GlowEnabled")) list.Add("Emission");
            if (On("_PaintEnabled")) list.Add("Paint");
            if (On("_EditNormals")) list.Add("Normal editing");
            if (m.GetFloat("_OutlineWidth")>0) list.Add("Outline");
            if (m.GetFloat("_RampStrength")>0 && !On("_Style")) list.Add("Ramp");
            return list.Count==0 ? "Toon base" : string.Join(", ",list);
        }
    }

    internal enum QualityTier { Mobile, Standard, High }

    [System.Serializable]
    internal class FeatureChange
    {
        public Object target;
        public string key, label;
        public float original, next;
        public bool keyword;

        public float Read()
        {
            if (target is Material m) return keyword ? (m.IsKeywordEnabled(key) ? 1 : 0) : m.GetFloat(key);
            using var data=new SerializedObject(target);
            return data.FindProperty(key).boolValue ? 1 : 0;
        }

        public void Write(float value)
        {
            if (target is Material m)
            {
                if (!keyword) m.SetFloat(key,value);
                else if (value>.5f) m.EnableKeyword(key);
                else m.DisableKeyword(key);
            }
            else
            {
                using var data=new SerializedObject(target);
                data.FindProperty(key).boolValue=value>.5f;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(target);
        }
    }

    internal static class FeaturePlan
    {
        internal static List<FeatureChange> Build(IEnumerable<Material> materials,StylizedOutlineFeature renderer,
            QualityTier tier,List<FeatureChange> saved,bool fix)
        {
            var changes=new List<FeatureChange>();
            void Add(Object target,string key,string label,QualityTier keep,bool keyword=false)
            {
                var row=new FeatureChange{target=target,key=key,label=label,keyword=keyword};
                float current=row.Read();
                var prior=saved.Find(x=>x.target==target && x.key==key);
                // Only restore values still matching the last change made by this tool.
                row.original=prior!=null && current==prior.next ? prior.original : current;
                row.next=keyword ? (((Material)target).GetFloat("_AlphaClip")>.5f ? 1 : 0) :
                    tier<keep ? 0 : row.original;
                if (row.next!=current) changes.Add(row);
            }
            foreach (var m in materials)
            {
                if (!ShaderPerformance.Toon(m)) continue;
                Add(m,"_HairFlowStrength","Hair flow sampling",QualityTier.High);
                Add(m,"_HairRing","Hair ring",QualityTier.Standard);
                Add(m,"_MatCapEnabled","MatCap",QualityTier.Standard);
                Add(m,"_ClothEnabled","Cloth reflection",QualityTier.Standard);
                Add(m,"_SkinEnabled","Skin scattering",QualityTier.Standard);
                Add(m,"_StylizedSpecular","Stylized specular",QualityTier.Standard);
                if (fix) Add(m,"_ALPHATEST_ON","Sync alpha clip keyword",QualityTier.Mobile,true);
            }
            if (renderer)
            {
                Add(renderer,"contactShadows","Contact shadows",QualityTier.High);
                Add(renderer,"smoothNormalOutline","Normal smoothing",QualityTier.High);
                Add(renderer,"stylizedBloom","Bloom",QualityTier.Standard);
                Add(renderer,"screenRim","Screen rim",QualityTier.Standard);
                Add(renderer,"hairTransparency","Hair transparency",QualityTier.Standard);
                Add(renderer,"colorGrading","Color grading",QualityTier.Standard);
                Add(renderer,"innerOutline","Inner outlines",QualityTier.Standard);
            }
            return changes;
        }

        internal static void Apply(List<FeatureChange> changes,List<FeatureChange> saved)
        {
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            const string action="Apply VRL shader quality";
            Undo.SetCurrentGroupName(action);
            Undo.RecordObjects(changes.Select(x=>x.target).Distinct().ToArray(),action);
            saved.RemoveAll(x=>!x.target);
            foreach (var row in changes)
            {
                row.Write(row.next);
                if (row.keyword || row.original==row.next) continue;
                saved.RemoveAll(x=>x.target==row.target && x.key==row.key);
                saved.Add(row);
            }
            Undo.FlushUndoRecordObjects();
            Undo.CollapseUndoOperations(group);
            SceneView.RepaintAll();
            EditorApplication.QueuePlayerLoopUpdate();
        }
    }

    public sealed partial class StylizedModelWindow
    {
        bool analyzerOpen, optimizationOpen, showTextures, showMaterials, optimizeRenderer, fixClip;
        [SerializeField] QualityTier quality=QualityTier.Standard;
        [SerializeField] List<FeatureChange> savedQuality=new List<FeatureChange>();
        StylizedOutlineFeature optimizationTarget;
        ShaderPerformance perf;
        List<Renderer> perfMeshes;
        List<Material> perfSlots;
        string optimizationStatus;
        static string MiB(long bytes) => (bytes/1048576.0).ToString("0.00")+" MiB";

        void DrawPerformanceTools()
        {
            Section(ref analyzerOpen,"Shader Performance Analyzer");
            if (!analyzerOpen) Section(ref optimizationOpen,"Shader Feature Optimization");
            if (!analyzerOpen && !optimizationOpen) return;
            var meshes=Renderers().Where(r=>r.enabled && r.gameObject.activeInHierarchy && !r.forceRenderingOff).ToList();
            var slots=meshes.SelectMany(r=>r.sharedMaterials).ToList();
            if (perfMeshes==null || !meshes.SequenceEqual(perfMeshes) || !slots.SequenceEqual(perfSlots))
            {
                perfMeshes=meshes;
                perfSlots=slots;
                perf=null;
                optimizationStatus=null;
            }
            var toon=slots.Where(ShaderPerformance.Toon).Distinct().ToList();
            if (analyzerOpen)
            {
                EditorGUILayout.HelpBox("Select a scene character root. This snapshot includes enabled meshes and every active LOD object. Re-analyze after edits.",MessageType.Info);
                using (new EditorGUI.DisabledScope(meshes.Count==0))
                    if (GUILayout.Button("Analyze Current Model")) perf=ShaderPerformance.Analyze(meshes);
                if (perf!=null)
                {
                    EditorGUILayout.LabelField("Model snapshot",EditorStyles.boldLabel);
                    EditorGUILayout.LabelField("Renderers / skinned",$"{perf.renderers} / {perf.skinned}");
                    EditorGUILayout.LabelField("Triangle submissions",$"{perf.triangles:N0}");
                    EditorGUILayout.LabelField("Material slots / unique",$"{perf.slots} / {perf.materials.Count}");
                    EditorGUILayout.LabelField("Toon / alpha clipped",$"{toon.Count} / {perf.cuts}");
                    EditorGUILayout.LabelField("Dynamic hair masks",perf.dynamicMasks.ToString());
                    EditorGUILayout.LabelField("Textures / estimated GPU",$"{perf.textures.Count} / {MiB(perf.bytes)}");
                    EditorGUILayout.HelpBox("Slots indicate draw pressure before culling, batching and extra passes. Texture estimates include assigned mip chains once per texture, excluding render targets created by effects. Verify GPU cost on device with Profiler and Frame Debugger.",MessageType.None);
                    if (perf.mismatches.Count>0) EditorGUILayout.HelpBox($"{perf.mismatches.Count} alpha clip keyword mismatches. Review Sync Alpha Clip in optimization.",MessageType.Warning);
                    showMaterials=EditorGUILayout.Foldout(showMaterials,"Materials and enabled features",true);
                    if (showMaterials)
                    {
                        foreach (var item in perf.materials.OrderByDescending(p=>p.Value))
                        {
                            if (!item.Key) continue;
                            if (GUILayout.Button($"{item.Key.name} · {item.Value} slots",EditorStyles.linkLabel)) EditorGUIUtility.PingObject(item.Key);
                            GUILayout.Label(ShaderPerformance.Effects(item.Key),EditorStyles.wordWrappedMiniLabel);
                        }
                    }
                    showTextures=EditorGUILayout.Foldout(showTextures,"Textures by estimated size",true);
                    if (showTextures)
                        foreach (var pair in perf.textures.OrderByDescending(p=>p.Value))
                        {
                            var t=pair.Key;
                            if (!t) continue;
                            if (GUILayout.Button($"{t.name} · {MiB(pair.Value)}",EditorStyles.linkLabel)) EditorGUIUtility.PingObject(t);
                            GUILayout.Label($"{t.width} × {t.height} · {t.graphicsFormat} · {t.mipmapCount} mip levels",EditorStyles.wordWrappedMiniLabel);
                        }
                    foreach (var note in perf.notes) EditorGUILayout.HelpBox(note,MessageType.Info);
                }
                Section(ref optimizationOpen,"Shader Feature Optimization");
            }
            if (!optimizationOpen) return;
            EditorGUILayout.HelpBox("Changes shared Toon materials on enabled meshes. Standard trims hair flow. Mobile also reduces surface effects. High restores previous values tracked in this window. Save a character preset for a permanent backup.",MessageType.Info);
            quality=(QualityTier)GUILayout.Toolbar((int)quality,new[]{"Mobile","Standard","High Quality"});
            fixClip=EditorGUILayout.ToggleLeft("Sync Alpha Clip keyword to material toggle",fixClip);
            if (fixClip) EditorGUILayout.HelpBox("Can change cutout visibility. Keyword fixes are independent of quality. Use Undo to revert.",MessageType.Warning);
            optimizeRenderer=EditorGUILayout.ToggleLeft("Include shared URP effects",optimizeRenderer);
            if (optimizeRenderer)
            {
                var features=Features();
                if (features.Count==0)
                {
                    optimizationTarget=null;
                    EditorGUILayout.HelpBox("No active VRL renderer feature.",MessageType.Warning);
                }
                else
                {
                    var labels=features.ConvertAll(f=>System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(f)));
                    int index=EditorGUILayout.Popup("Renderer",Mathf.Max(0,features.IndexOf(optimizationTarget)),labels.ToArray());
                    optimizationTarget=features[index];
                    EditorGUILayout.HelpBox("Changes all cameras using this renderer. Include it again when restoring High Quality.",MessageType.Warning);
                    var f=optimizationTarget;
                    string[] names={ f.contactShadows?"Contact shadows":null, f.innerOutline?"Inner outlines":null,
                        f.stylizedBloom?"Bloom":null, f.colorGrading?"Grading":null, f.screenRim?"Screen rim":null,
                        f.hairTransparency?"Hair transparency":null };
                    GUILayout.Label("Enabled: "+string.Join(", ",names.Where(x=>x!=null)),EditorStyles.wordWrappedMiniLabel);
                }
            }
            var plan=FeaturePlan.Build(toon,optimizeRenderer ? optimizationTarget : null,quality,savedQuality,fixClip);
            EditorGUILayout.LabelField($"Preview · {toon.Count} Toon materials · {plan.Count} changes",EditorStyles.boldLabel);
            if (toon.Count==0) EditorGUILayout.HelpBox("Select a character with active Toon materials, or exit Original comparison.",MessageType.Info);
            foreach (var changes in plan.GroupBy(x=>x.target))
            {
                if (GUILayout.Button(changes.Key.name,EditorStyles.linkLabel)) EditorGUIUtility.PingObject(changes.Key);
                foreach (var row in changes)
                    GUILayout.Label($"{row.label}   {row.Read():0.###} → {row.next:0.###}",EditorStyles.wordWrappedMiniLabel);
            }
            using (new EditorGUI.DisabledScope(plan.Count==0))
                if (GUILayout.Button("Apply Previewed Changes"))
                {
                    FeaturePlan.Apply(plan,savedQuality);
                    perf=null;
                    optimizationStatus=$"Applied {plan.Count} changes. Undo reverts the batch. Analyze again to refresh.";
                }
            if (!string.IsNullOrEmpty(optimizationStatus)) EditorGUILayout.HelpBox(optimizationStatus,MessageType.Info);
        }
    }
}
