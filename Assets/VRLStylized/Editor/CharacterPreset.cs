using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace VRL.Stylized
{
    public sealed class CharacterPreset : ScriptableObject
    {
        public enum Role { Other, Skin, Face, Hair, Cloth, Eye, Accessory }
        [Serializable] public class Entry
        {
            public string label, assetId;
            public Role role;
            public StylizedPreset style;
        }
        public List<Entry> entries = new List<Entry>();
        [SerializeField] bool hasKey, hasRig, hasRenderer;
        [SerializeField] Color keyColor;
        [SerializeField] float intensity, shadow;
        [SerializeField] Quaternion rotation;
        // Only portable appearance fields. Exclude object references, debug modes,
        // project layer assignments and the target rig's original light backup.
        [Serializable] class RigSettings
        {
            public bool fillEnabled, rimEnabled;
            public Color fillColor, rimColor;
            public float fillIntensity, rimIntensity, fillYaw, rimYaw, fillElevation, rimElevation, rimWidth, rimSoftness;
        }
        [Serializable] class RenderSettingsData
        {
            public bool innerOutline, smoothNormalOutline, screenRim, silhouetteOnly, hairTransparency,
                contactShadows, protectFace, stylizedBloom, emissionOnly, colorGrading, characterOnly;
            public int smoothingRadius, innerWidth, rimDirection;
            public Color innerColor, screenRimColor, contactTint, bloomTint, shadowColor, midtoneColor, highlightColor;
            public float normalSmoothing, smoothingAngle, smoothingDepth, depthSensitivity, normalSensitivity,
                innerOpacity, rimAngle, screenRimIntensity, screenRimWidth, screenRimSoftness, rimDepthThreshold,
                contactStrength, contactLength, contactThickness, contactBias, contactSoftness, bloomThreshold,
                bloomIntensity, bloomRadius, bloomSoftness, gradeStrength, exposure, contrast, saturation,
                temperature, tint, colorBalance;
        }
        [SerializeField] string rigJson, renderJson;
        internal bool HasKey => hasKey;
        internal bool HasRenderer => hasRenderer;

        static string Id(Material m) => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m,out string guid,out long file)
            && !string.IsNullOrEmpty(guid) && EditorUtility.IsPersistent(m) ? guid+"-"+file : "";

        internal int Match(Material m,Role role)
        {
            string id=Id(m);
            if (id.Length>0)
            {
                int exact=entries.FindIndex(e=>e.assetId==id && e.role==role);
                if (exact>=0) return exact;
            }
            var candidates=entries.FindAll(e=>e.role==role);
            var named=candidates.FindAll(e=>string.Equals(e.label,m.name,StringComparison.OrdinalIgnoreCase));
            if (named.Count==1) return entries.IndexOf(named[0]);
            return role!=Role.Other && candidates.Count==1 ? entries.IndexOf(candidates[0]) : -1;
        }

        internal static CharacterPreset Save(string path,List<Material> materials,List<Role> roles,Light key,StylizedOutlineFeature renderer)
        {
            var p=CreateInstance<CharacterPreset>();
            if (key)
            {
                p.hasKey=true;
                p.keyColor=key.color;
                p.intensity=key.intensity;
                p.shadow=key.shadowStrength;
                p.rotation=key.transform.rotation;
                var rig=key.GetComponent<StylizedLightingController>();
                if (rig && rig.enabled)
                {
                    p.hasRig=true;
                    p.rigJson=JsonUtility.ToJson(JsonUtility.FromJson<RigSettings>(JsonUtility.ToJson(rig)));
                }
            }
            if (renderer)
            {
                p.hasRenderer=true;
                p.renderJson=JsonUtility.ToJson(JsonUtility.FromJson<RenderSettingsData>(JsonUtility.ToJson(renderer)));
            }
            AssetDatabase.CreateAsset(p,AssetDatabase.GenerateUniqueAssetPath(path));
            for (int i=0;i<materials.Count;i++)
            {
                var m=materials[i];
                var style=CreateInstance<StylizedPreset>();
                style.name=$"{i+1} {m.name}";
                style.Capture(m);
                AssetDatabase.AddObjectToAsset(style,p);
                p.entries.Add(new Entry { label=m.name,assetId=Id(m),role=roles[i],style=style });
            }
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssetIfDirty(p);
            return p;
        }

        internal void Apply(List<Material> materials,List<int> mapping,Light key,StylizedOutlineFeature renderer)
        {
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            const string action="Apply character preset";
            Undo.SetCurrentGroupName(action);
            for (int i=0;i<materials.Count;i++)
            {
                int index=mapping[i];
                if (index<0 || index>=entries.Count || !entries[index].style) continue;
                Material m=materials[i];
                Undo.RecordObject(m,action);
                var style=entries[index].style;
                m.SetFloat("_HairEnabled",style.hasHairStyle ? 1 : 0);
                style.ApplyTo(m);
                EditorUtility.SetDirty(m);
            }
            if (hasKey && key)
            {
                Undo.RecordObjects(new UnityEngine.Object[]{key,key.transform},action);
                var rig=key.GetComponent<StylizedLightingController>();
                if (hasRig && !rig) rig=Undo.AddComponent<StylizedLightingController>(key.gameObject);
                if (rig)
                {
                    Undo.RecordObject(rig,action);
                    if (hasRig) JsonUtility.FromJsonOverwrite(rigJson,rig);
                    rig.enabled=hasRig;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(rig);
                }
                key.color=keyColor;
                key.intensity=intensity;
                key.shadowStrength=shadow;
                key.transform.rotation=rotation;
                PrefabUtility.RecordPrefabInstancePropertyModifications(key);
                PrefabUtility.RecordPrefabInstancePropertyModifications(key.transform);
            }
            if (hasRenderer && renderer)
            {
                Undo.RecordObject(renderer,action);
                JsonUtility.FromJsonOverwrite(renderJson,renderer);
                EditorUtility.SetDirty(renderer);
            }
            Undo.CollapseUndoOperations(group);
            SceneView.RepaintAll();
            EditorApplication.QueuePlayerLoopUpdate();
        }
    }
}
