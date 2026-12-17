using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace VRL.Stylized
{
    public sealed class StylizedModelWindow : EditorWindow
    {
        const string Folder = "Assets/VRLStylized/Generated";
        string message = "Select a model in the Hierarchy, then apply Toon materials.";
        Material inspected;
        [SerializeField] Material socketTarget;
        bool socketDetails;
        bool hairExpanded;
        [SerializeField] GameObject targetModel;
        [SerializeField] StylizedPreset preset;
        [SerializeField] FaceSdfEditor faceSdf = new FaceSdfEditor();
        [MenuItem("Tools/VRL/Stylized Model")]
        static void Open() => GetWindow<StylizedModelWindow>("VRL Stylized Model");
        void OnSelectionChange() { if (!targetModel) socketTarget = null; Repaint(); }
        Vector2 scroll;
        void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            DrawTarget();
            EditorGUILayout.HelpBox("Select an imported model in the Hierarchy. Base texture, tint, UV tiling and alpha clipping are preserved. Normal maps, metallic maps and transparent materials are not converted in this version.", MessageType.Info);
            if (GUILayout.Button("Enable outlines in active URP renderers"))
                message = OutlineSetup.Install();
            OutlineSetup.DrawInnerSettings();
            if (GUILayout.Button("Enable animation-driven outlines on selected models")) EnableDynamicOutlines();
            if (GUILayout.Button("Create Toon demo (sphere + light)")) CreateDemo();
            using (new EditorGUI.DisabledScope(Renderers().Count == 0))
            {
                if (GUILayout.Button("Apply Toon to selected models")) Apply();
                EditorGUILayout.LabelField("Compare model (keep settings)", EditorStyles.boldLabel);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Original")) Compare(true);
                if (GUILayout.Button("Toon")) SwitchStyle(0);
                if (GUILayout.Button("Cool / Warm")) SwitchStyle(1);
                EditorGUILayout.EndHorizontal();
                if (GUILayout.Button("Restore originals and end comparison")) Restore();
            }
            EditorGUILayout.HelpBox(message, MessageType.None);
            DrawMaterials();
            EditorGUILayout.EndScrollView();
        }
        static bool HasSockets(Material m)
        {
            if (!m || !IsToon(m) || !m.HasProperty("_SocketAreaB")) return false;
            var a = m.GetVector("_SocketArea");
            var b = m.GetVector("_SocketAreaB");
            return a.z > 0 && a.w > 0 && b.z > 0 && b.w > 0;
        }

        void DrawSocketColors(List<Material> materials)
        {
            EditorGUILayout.LabelField("Eye socket lighting", EditorStyles.boldLabel);
            if (!socketTarget) socketTarget = materials.Find(HasSockets);
            var chosen = (Material)EditorGUILayout.ObjectField("Socket material", socketTarget, typeof(Material), false);
            if (!chosen || IsToon(chosen)) socketTarget = chosen;
            var target = socketTarget;
            if (!target)
            {
                EditorGUILayout.HelpBox("Select the character root or assign a material with both eye sockets configured.", MessageType.Info);
                return;
            }
            socketDetails = EditorGUILayout.Foldout(socketDetails, "Socket UV regions", true);
            EditorGUI.BeginChangeCheck();
            var color = EditorGUILayout.ColorField("Socket base color", target.GetColor("_SocketColor"));
            float fill = EditorGUILayout.Slider("Socket fill", target.GetFloat("_SocketFill"), 0, 1);
            var shadow = EditorGUILayout.ColorField("Socket shadow color", target.GetColor("_SocketShadowColor"));
            float strength = EditorGUILayout.Slider("Shadow strength", target.GetFloat("_SocketShadowStrength"), 0, 1);
            float lineHeight = EditorGUILayout.Slider(new GUIContent("Shadow line height",
                "Rest height before lighting. 0 = bottom, 0.5 = middle, 1 = top."),
                target.GetFloat("_SocketLineHeight"), 0, 1);
            float lidFollow = EditorGUILayout.Slider(new GUIContent("Lid Light Influence",
                "Rotate the main directional light to move and tilt the lid shadow. Zero locks the line."),
                target.GetFloat("_SocketLidFollow"), 0, 1);
            float lineSoftness = EditorGUILayout.Slider(new GUIContent("Shadow Line Softness",
                "Width of the transition around the shadow line. Zero keeps a hard edge."),
                target.GetFloat("_SocketLineSoftness"), 0, 1);
            EditorGUILayout.LabelField("Pupil shadow", EditorStyles.boldLabel);
            float castFollow = EditorGUILayout.Slider(new GUIContent("Pupil Light Influence",
                "Move the shadow away from the main light. Zero uses only the X and Y offsets."),
                target.GetFloat("_SocketCastFollow"), 0, 1);
            float radius = EditorGUILayout.Slider("Pupil shadow size", target.GetFloat("_SocketCastRadius"), 0, 1.5f);
            float softness = EditorGUILayout.Slider("Pupil shadow softness", target.GetFloat("_SocketShadowSoftness"), 0, 0.5f);
            var offset = target.GetVector("_SocketCastOffset");
            offset.x = EditorGUILayout.Slider("Pupil shadow X", offset.x, -1, 1);
            offset.y = EditorGUILayout.Slider("Pupil shadow Y", offset.y, -1, 1);
            var area = target.GetVector("_SocketArea");
            var areaB = target.GetVector("_SocketAreaB");
            if (fill == 0) EditorGUILayout.HelpBox("Socket fill is zero. Increase it to show socket lighting.", MessageType.Info);
            if (socketDetails)
            {
                area = EditorGUILayout.Vector4Field("Socket A · UV center XY / half size ZW", area);
                areaB = EditorGUILayout.Vector4Field("Socket B · UV center XY / half size ZW", areaB);
            }
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(target, "Edit eye socket lighting");
                target.SetColor("_SocketShadowColor", shadow);
                target.SetFloat("_SocketShadowStrength", strength);
                target.SetFloat("_SocketLineHeight", lineHeight);
                target.SetFloat("_SocketLidFollow", lidFollow);
                target.SetFloat("_SocketCastFollow", castFollow);
                target.SetFloat("_SocketLineSoftness", lineSoftness);
                target.SetFloat("_SocketShadowSoftness", softness);
                target.SetFloat("_SocketCastRadius", radius);
                target.SetVector("_SocketCastOffset", offset);
                target.SetFloat("_SocketFill", fill);
                target.SetColor("_SocketColor", color);
                target.SetVector("_SocketArea", area);
                target.SetVector("_SocketAreaB", areaB);
                EditorUtility.SetDirty(target);
                SceneView.RepaintAll();
            }
            EditorGUILayout.Space();
        }

        internal static Texture2D CreateFlowSample()
        {
            const int size = 128;
            var map = new Texture2D(size,size,TextureFormat.RGBA32,true,true)
                { name = "Wavy Hair Flow", wrapMode = TextureWrapMode.Repeat };
            var pixels = new Color32[size*size];
            for (int y=0; y<size; y++)
            for (int x=0; x<size; x++)
            {
                float angle = 0.65f * Mathf.Sin(2*Mathf.PI*(2*x+y)/size);
                pixels[y*size+x] = new Color(0.5f+0.5f*Mathf.Sin(angle),0.5f+0.5f*Mathf.Cos(angle),0,1);
            }
            map.SetPixels32(pixels);
            map.Apply(true);
            return map;
        }

        void DrawHair(Material m)
        {
            hairExpanded = EditorGUILayout.Foldout(hairExpanded, "Hair Shading", true);
            if (!hairExpanded) return;
            EditorGUILayout.HelpBox("Select a hair material and enable shading. Rotate the main light or orbit the camera to see the highlights. Reduce MatCap intensity if the hair looks too bright.", MessageType.Info);
            EditorGUI.BeginChangeCheck();
            bool enabled = EditorGUILayout.Toggle("Enable Hair Shading", m.GetFloat("_HairEnabled") > 0.5f);
            bool createdFlow = false;
            using (new EditorGUI.DisabledScope(!enabled))
            {
                EditorGUILayout.LabelField("1   Strand Highlights", EditorStyles.boldLabel);
                EditorGUILayout.HelpBox("Start with (0, 1, 0) for upright hair. Position slides the band. Set Breakup to 0 for a smooth band. This replaces standard specular highlights.", MessageType.None);
                Vector3 axis = EditorGUILayout.Vector3Field("Strand Direction (Local)", m.GetVector("_HairDirection"));
                if (axis.sqrMagnitude < 0.0001f)
                    EditorGUILayout.HelpBox("Use a nonzero direction, such as (0, 1, 0).", MessageType.Warning);
                var color = EditorGUILayout.ColorField("Highlight Color", m.GetColor("_HairColor"));
                float strength = EditorGUILayout.Slider("Highlight Strength",m.GetFloat("_HairStrength"),0,2);
                float width = EditorGUILayout.Slider("Highlight Width",m.GetFloat("_HairWidth"),0.01f,0.5f);
                float softness = EditorGUILayout.Slider("Highlight Softness",m.GetFloat("_HairSoftness"),0.001f,0.3f);
                float position = EditorGUILayout.Slider("Highlight Position",m.GetFloat("_HairPosition"),-1,1);
                float breakup = EditorGUILayout.Slider("Highlight Breakup",m.GetFloat("_HairBreakup"),0,0.15f);
                EditorGUILayout.LabelField("Secondary Highlight", EditorStyles.boldLabel);
                var second = EditorGUILayout.ColorField("Secondary Color",m.GetColor("_HairSecondaryColor"));
                float secondary = EditorGUILayout.Slider("Secondary Strength",m.GetFloat("_HairSecondary"),0,1);
                float offset = EditorGUILayout.Slider("Secondary Offset",m.GetFloat("_HairSecondaryOffset"),-0.8f,0.8f);
                EditorGUILayout.LabelField("2   Flow Map (Optional)", EditorStyles.boldLabel);
                EditorGUILayout.HelpBox("Paint strand direction in UV space. Red controls U and green controls V. Use (0.5, 1) for up, (1, 0.5) for right and (0.5, 0.5) for the local direction. Import as Default with sRGB off.", MessageType.None);
                var previous = m.GetTexture("_HairFlow") as Texture2D;
                var flow = (Texture2D)EditorGUILayout.ObjectField("Flow Map (RG)",previous,typeof(Texture2D),false);
                if (GUILayout.Button("Create and Assign Wavy Flow Sample"))
                {
                    string path = EditorUtility.SaveFilePanelInProject("Save Hair Flow Map","HairFlow","asset","Save a reusable linear texture.");
                    if (!string.IsNullOrEmpty(path))
                    {
                        flow = CreateFlowSample();
                        AssetDatabase.CreateAsset(flow,AssetDatabase.GenerateUniqueAssetPath(path));
                        createdFlow = true;
                    }
                }
                float influence = flow != previous ? (flow ? 1 : 0) : m.GetFloat("_HairFlowStrength");
                if (flow)
                {
                    if (flow.isDataSRGB) EditorGUILayout.HelpBox("Disable sRGB in the texture import settings to avoid incorrect strand directions.",MessageType.Warning);
                    influence = EditorGUILayout.Slider("Flow Influence",influence,0,1);
                    EditorGUILayout.HelpBox("Set to 1 for painted directions or 0 to compare with the local axis. Flow affects both strand bands, not the ring.",MessageType.None);
                }
                EditorGUILayout.LabelField("3   Ring Highlight", EditorStyles.boldLabel);
                EditorGUILayout.HelpBox("No texture needed. Try Ring Strength 0.45. Raise Ring Height toward the crown. To see only the ring, set Highlight Strength to 0.",MessageType.None);
                float ring = EditorGUILayout.Slider("Ring Strength",m.GetFloat("_HairRing"),0,2);
                var ringColor = EditorGUILayout.ColorField("Ring Color",m.GetColor("_HairRingColor"));
                float height = EditorGUILayout.Slider("Ring Height",m.GetFloat("_HairRingHeight"),-1,1);
                float ringWidth = EditorGUILayout.Slider("Ring Width",m.GetFloat("_HairRingWidth"),0.01f,0.4f);
                float ringSoftness = EditorGUILayout.Slider("Ring Softness",m.GetFloat("_HairRingSoftness"),0.001f,0.25f);
                float follow = EditorGUILayout.Slider(new GUIContent("Ring Motion","How much the light and camera move the ring. Zero locks its height."),m.GetFloat("_HairRingFollow"),0,1);
                EditorGUILayout.LabelField("4   Shared Highlight Mask", EditorStyles.boldLabel);
                EditorGUILayout.HelpBox("Optional. White shows all three highlights and black hides them. Use the red channel with sRGB off. Both maps follow the base texture UVs.",MessageType.None);
                var mask = (Texture2D)EditorGUILayout.ObjectField("Highlight Mask (R)",m.GetTexture("_HairMask"),typeof(Texture2D),false);
                if (!EditorGUI.EndChangeCheck() && !createdFlow) return;
                Undo.RecordObject(m,"Edit hair shading");
                m.SetTexture("_HairFlow",flow);
                m.SetFloat("_HairFlowStrength",influence);
                m.SetFloat("_HairRing",ring);
                m.SetColor("_HairRingColor",ringColor);
                m.SetFloat("_HairRingHeight",height);
                m.SetFloat("_HairRingWidth",ringWidth);
                m.SetFloat("_HairRingSoftness",ringSoftness);
                m.SetFloat("_HairRingFollow",follow);
                m.SetFloat("_HairEnabled",enabled ? 1 : 0);
                m.SetVector("_HairDirection",axis);
                m.SetColor("_HairColor",color);
                m.SetFloat("_HairStrength",strength);
                m.SetFloat("_HairWidth",width);
                m.SetFloat("_HairSoftness",softness);
                m.SetFloat("_HairPosition",position);
                m.SetFloat("_HairBreakup",breakup);
                m.SetTexture("_HairMask",mask);
                m.SetColor("_HairSecondaryColor",second);
                m.SetFloat("_HairSecondary",secondary);
                m.SetFloat("_HairSecondaryOffset",offset);
                EditorUtility.SetDirty(m);
                SceneView.RepaintAll();
            }
        }

        void DrawMaterials()
        {
            var materials = SelectedToonMaterials();
            if (materials.Count == 0)
            {
                inspected = null; socketTarget = null;
                EditorGUILayout.HelpBox("Select a scene model and apply Toon, or select a Toon material asset to edit its settings here.", MessageType.Info);
                return;
            }
            DrawSocketColors(materials);
            int index = Mathf.Max(0, materials.IndexOf(inspected));
            string[] names = materials.ConvertAll(m => m.name).ToArray();
            index = EditorGUILayout.Popup("Material to edit", index, names);
            inspected = materials[index];
            EditorGUILayout.ObjectField("Current material", inspected, typeof(Material), false);
            EditorGUILayout.HelpBox("Changes affect all objects sharing this material. Use Ctrl+Z to undo.", MessageType.None);
            if (GUILayout.Button("Apply Graphic Toon look to selected materials"))
            {
                Undo.RecordObjects(materials.ToArray(), "Apply Graphic Toon look");
                foreach (var m in materials)
                {
                    m.SetFloat("_OutlineWidth",1.25f);
                    m.SetFloat("_Style",0); m.SetFloat("_CelStrength",1);
                    m.SetFloat("_TextureSimplify",0.55f); m.SetFloat("_ColorSteps",6);
                    m.SetFloat("_Saturation",1.15f); m.SetFloat("_Softness",0.015f);
                    m.SetFloat("_Threshold",0.35f); m.SetFloat("_AmbientStrength",0.15f);
                    m.SetFloat("_SpecularStrength",0.12f); m.SetFloat("_RimStrength",0.2f);
                    m.SetColor("_ShadowTint",new Color(0.38f,0.3f,0.52f,1));
                    EditorUtility.SetDirty(m);
                }
                Compare(false); SceneView.RepaintAll();
            }
            EditorGUI.BeginChangeCheck();
            var texture = (Texture)EditorGUILayout.ObjectField("Base texture", inspected.GetTexture("_BaseMap"), typeof(Texture), false);
            var tint = EditorGUILayout.ColorField("Base color", inspected.GetColor("_BaseColor"));
            var darkGrade = EditorGUILayout.ColorField("Final shadow tint", inspected.GetColor("_DarkGrade"));
            var lightGrade = EditorGUILayout.ColorField("Final light tint", inspected.GetColor("_LightGrade"));
            if (inspected.GetFloat("_RampStrength") >= 0.999f && inspected.GetFloat("_Style") < 0.5f)
                EditorGUILayout.HelpBox("The ramp controls the main light palette. Edit the gradient or adjust the final tints above. White preserves the original color.", MessageType.Info);
            int style = EditorGUILayout.Popup("Material style", Mathf.RoundToInt(inspected.GetFloat("_Style")), new[] { "Toon", "Cool / Warm" });
            var cool = inspected.GetColor("_CoolColor"); var warm = inspected.GetColor("_WarmColor");
            if (style == 1)
            {
                cool = EditorGUILayout.ColorField("Cool color (shadows)", cool);
                warm = EditorGUILayout.ColorField("Warm color (light)", warm);
            }
            var shadow = EditorGUILayout.ColorField("Shadow tint", inspected.GetColor("_ShadowTint"));
            float threshold = EditorGUILayout.Slider("Light threshold", inspected.GetFloat("_Threshold"), -1, 1);
            float softness = EditorGUILayout.Slider("Band softness", inspected.GetFloat("_Softness"), 0.005f, 0.5f);
            int bodyMode = EditorGUILayout.Popup("Body Shading", Mathf.RoundToInt(inspected.GetFloat("_BodyShading")),
                new[] { "Auto", "Match Face", "Original" });
            float bodySoftness = inspected.GetFloat("_BodySoftness");
            if (bodyMode != 2)
            {
                bodySoftness = EditorGUILayout.Slider("Body Shadow Softness", bodySoftness, 0.001f, 0.5f);
                EditorGUILayout.HelpBox("Auto matches clean face lighting on shared two-socket skin materials. Choose Match Face for separate skin materials. Matched areas skip cast shadows and MatCap.", MessageType.Info);
            }
            EditorGUILayout.LabelField("Light / Shadow Boundary", EditorStyles.boldLabel);
            float lineWidth = EditorGUILayout.Slider("Line width (px)", inspected.GetFloat("_TerminatorWidth"), 0, 12);
            var lineColor = EditorGUILayout.ColorField("Line color", inspected.GetColor("_TerminatorColor"));
            float lineOpacity = EditorGUILayout.Slider("Line opacity", inspected.GetFloat("_TerminatorOpacity"), 0, 1);
            float lineFeather = EditorGUILayout.Slider("Line softness", inspected.GetFloat("_TerminatorFeather"), 0, 1);
            float rampEdge = inspected.GetFloat("_TerminatorRamp");
            if (style == 0 && inspected.GetFloat("_RampStrength") > 0)
                rampEdge = EditorGUILayout.Slider("Ramp boundary", rampEdge, 0, 1);
            EditorGUILayout.LabelField("Lighting", EditorStyles.boldLabel);
            float ambient = EditorGUILayout.Slider("Environment fill", inspected.GetFloat("_AmbientStrength"), 0, 2);
            float specular = EditorGUILayout.Slider("Highlight strength", inspected.GetFloat("_SpecularStrength"), 0, 2);
            float power = EditorGUILayout.Slider("Highlight tightness", inspected.GetFloat("_SpecularPower"), 4, 128);
            float cel = EditorGUILayout.Slider("Cel shading strength", inspected.GetFloat("_CelStrength"),0,1);
            float simplify = EditorGUILayout.Slider("Texture simplification", inspected.GetFloat("_TextureSimplify"),0,1);
            float steps = EditorGUILayout.IntSlider("Color steps", Mathf.RoundToInt(inspected.GetFloat("_ColorSteps")),2,16);
            float saturation = EditorGUILayout.Slider("Color saturation", inspected.GetFloat("_Saturation"),0,2);
            float rim = EditorGUILayout.Slider("Rim strength", inspected.GetFloat("_RimStrength"),0,1);
            var rimColor = EditorGUILayout.ColorField("Rim color", inspected.GetColor("_RimColor"));
            float rimPower = EditorGUILayout.Slider("Rim tightness", inspected.GetFloat("_RimPower"),1,8);
            float outline = EditorGUILayout.Slider("Outline width (pixels)", inspected.GetFloat("_OutlineWidth"),0,5);
            var outlineColor = EditorGUILayout.ColorField("Outline color", inspected.GetColor("_OutlineColor"));
            float influence = EditorGUILayout.Slider("Deformation influence",inspected.GetFloat("_DeformationInfluence"),0,1);
            float minimumWidth = EditorGUILayout.Slider("Minimum dynamic width",inspected.GetFloat("_OutlineMinWidth"),0,5);
            float maximumWidth = EditorGUILayout.Slider("Maximum dynamic width",inspected.GetFloat("_OutlineMaxWidth"),minimumWidth,5);
            bool alpha = EditorGUILayout.Toggle("Alpha clipping", inspected.GetFloat("_AlphaClip") > 0.5f);
            float cutoff = inspected.GetFloat("_Cutoff");
            if (alpha) cutoff = EditorGUILayout.Slider("Alpha cutoff", cutoff, 0, 1);
            var cull = (CullMode)EditorGUILayout.EnumPopup("Culling", (CullMode)(int)inspected.GetFloat("_Cull"));
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(inspected, "Edit Toon material");
                inspected.SetFloat("_DeformationInfluence",influence);
                inspected.SetFloat("_OutlineMinWidth",minimumWidth); inspected.SetFloat("_OutlineMaxWidth",maximumWidth);
                inspected.SetFloat("_OutlineWidth",outline); inspected.SetColor("_OutlineColor",outlineColor);
                inspected.SetFloat("_CelStrength",cel); inspected.SetFloat("_TextureSimplify",simplify);
                inspected.SetFloat("_ColorSteps",steps); inspected.SetFloat("_Saturation",saturation);
                inspected.SetFloat("_RimStrength",rim); inspected.SetColor("_RimColor",rimColor); inspected.SetFloat("_RimPower",rimPower);
                inspected.SetFloat("_Style", style);
                inspected.SetColor("_CoolColor", cool); inspected.SetColor("_WarmColor", warm);
                inspected.SetColor("_DarkGrade", darkGrade);
                inspected.SetColor("_LightGrade", lightGrade);
                inspected.SetTexture("_BaseMap", texture);
                inspected.SetColor("_BaseColor", tint); inspected.SetColor("_ShadowTint", shadow);
                inspected.SetFloat("_Threshold", threshold); inspected.SetFloat("_Softness", softness);
                inspected.SetFloat("_BodyShading", bodyMode);
                inspected.SetFloat("_BodySoftness", bodySoftness);
                inspected.SetFloat("_TerminatorWidth", lineWidth);
                inspected.SetColor("_TerminatorColor", lineColor);
                inspected.SetFloat("_TerminatorOpacity", lineOpacity);
                inspected.SetFloat("_TerminatorFeather", lineFeather);
                inspected.SetFloat("_TerminatorRamp", rampEdge);
                inspected.SetFloat("_AmbientStrength", ambient); inspected.SetFloat("_SpecularStrength", specular);
                inspected.SetFloat("_SpecularPower", power); inspected.SetFloat("_AlphaClip", alpha ? 1 : 0);
                inspected.SetFloat("_Cutoff", cutoff); inspected.SetFloat("_Cull", (float)cull);
                if (alpha) inspected.EnableKeyword("_ALPHATEST_ON"); else inspected.DisableKeyword("_ALPHATEST_ON");
                inspected.renderQueue = (int)(alpha ? RenderQueue.AlphaTest : RenderQueue.Geometry);
                inspected.SetOverrideTag("RenderType", alpha ? "TransparentCutout" : "Opaque");
                EditorUtility.SetDirty(inspected); SceneView.RepaintAll();
            }
            EditorGUILayout.HelpBox("Lighting: select Demo directional light in the Hierarchy and press E to rotate. Move point and spot lights; rotate directional lights.", MessageType.Info);
            EditorGUILayout.Space();
            if (inspected.GetFloat("_Style") < 0.5f) ToonRamp.Draw(inspected);
            faceSdf.Draw(inspected, Renderers());
            ToonMatCap.Draw(inspected);
            DrawHair(inspected);
            EditorGUILayout.LabelField("Style presets (preserve base texture and alpha)", EditorStyles.boldLabel);
            preset = (StylizedPreset)EditorGUILayout.ObjectField("Preset", preset, typeof(StylizedPreset), false);
            if (GUILayout.Button("Save current material as new preset"))
            {
                string path = EditorUtility.SaveFilePanelInProject("Save style preset", "StylePreset", "asset", "Choose a save location");
                if (!string.IsNullOrEmpty(path))
                {
                    if (AssetDatabase.LoadMainAssetAtPath(path) != null) message = "Choose a new filename. Existing presets will not be overwritten.";
                    else
                    {
                        preset = CreateInstance<StylizedPreset>(); preset.Capture(inspected);
                        AssetDatabase.CreateAsset(preset,path); AssetDatabase.SaveAssets();
                        message = "Style preset saved. You can reuse it on other models.";
                    }
                }
            }
            using (new EditorGUI.DisabledScope(preset == null || preset.version != 1))
            {
                if (GUILayout.Button("Apply preset to current material")) ApplyPreset(new List<Material> { inspected });
                if (GUILayout.Button("Apply preset to all selected stylized materials")) ApplyPreset(materials);
            }
            if (GUILayout.Button("Locate material in Project")) EditorGUIUtility.PingObject(inspected);
        }
        List<Renderer> Renderers()
        {
            var result = new List<Renderer>();
            var seen = new HashSet<Renderer>();
            foreach (var go in targetModel != null ? new[] { targetModel } : Selection.gameObjects)
                if (!EditorUtility.IsPersistent(go) && go.scene.IsValid())
                    foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
                        if ((renderer is MeshRenderer || renderer is SkinnedMeshRenderer) && seen.Add(renderer)) result.Add(renderer);
            return result;
        }
        public List<Material> SelectedToonMaterials()
        {
            var result = new List<Material>();
            foreach (var obj in targetModel == null ? Selection.objects : new UnityEngine.Object[0])
                if (obj is Material m && IsToon(m) && !result.Contains(m)) result.Add(m);
            foreach (var renderer in Renderers())
                foreach (var material in renderer.sharedMaterials)
                    if (IsToon(material) && !result.Contains(material)) result.Add(material);
            foreach (var renderer in Renderers())
            {
                var backup = renderer.GetComponent<StylizedMaterialBackup>();
                var entry = backup != null ? backup.entries.Find(e => e.renderer == renderer) : null;
                if (entry != null && entry.applied != null)
                    foreach (var m in entry.applied)
                        if (IsToon(m) && !result.Contains(m)) result.Add(m);
            }
            return result;
        }
        void ApplyPreset(List<Material> materials)
        {
            Undo.RecordObjects(materials.ToArray(), "Apply style preset");
            foreach (var material in materials) { preset.ApplyTo(material); EditorUtility.SetDirty(material); }
            AssetDatabase.SaveAssets(); SceneView.RepaintAll();
            message = "Preset applied. Model textures, base colors and alpha settings are preserved.";
        }
        void EnableDynamicOutlines()
        {
            int count = 0;
            foreach (var renderer in Renderers())
            {
                if (!(renderer is SkinnedMeshRenderer skin)) continue;
                if (skin.sharedMesh == null || !skin.sharedMesh.isReadable) continue;
                var component = skin.GetComponent<DeformationOutline>();
                if (component == null) component = Undo.AddComponent<DeformationOutline>(skin.gameObject);
                Undo.RecordObject(component,"Enable deformation outlines"); component.enabled = true; Mark(component); ++count;
            }
            var materials = SelectedToonMaterials();
            Undo.RecordObjects(materials.ToArray(),"Enable dynamic outline widths");
            foreach (var material in materials)
            {
                material.SetFloat("_DeformationInfluence",1);
                if (material.GetFloat("_OutlineWidth") <= 0) material.SetFloat("_OutlineWidth",2);
                EditorUtility.SetDirty(material);
            }
            string setup = OutlineSetup.Install();
            message = $"Enabled deformation sampling on {count} readable skinned renderers. Play an animation to test. CPU BakeMesh prototype. " + setup;
        }
        void SwitchStyle(int style)
        {
            Apply();
            var materials = SelectedToonMaterials();
            Undo.RecordObjects(materials.ToArray(), "Switch style");
            foreach (var material in materials) { material.SetFloat("_Style",style); EditorUtility.SetDirty(material); }
            Compare(false);
        }
        void Compare(bool original)
        {
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Switch material comparison");
            int count = 0;
            foreach (var renderer in Renderers())
            {
                var backup = renderer.GetComponent<StylizedMaterialBackup>();
                var entry = backup != null ? backup.entries.Find(e => e.renderer == renderer) : null;
                if (entry == null) continue;
                Undo.RecordObject(renderer,"Switch material comparison");
                renderer.sharedMaterials = original ? entry.originals : entry.applied; Mark(renderer); ++count;
            }
            Undo.CollapseUndoOperations(group); SceneView.RepaintAll();
            message = $"Switched {count} renderers to {(original ? "original" : "stylized")} materials. Edited settings are preserved.";
        }
        static bool IsToon(Material m) => m != null && m.shader != null && m.shader.name == "VRL/Stylized Toon";
        static void Mark(Component component)
        {
            EditorUtility.SetDirty(component);
            PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            EditorSceneManager.MarkSceneDirty(component.gameObject.scene);
        }
        void Apply()
        {
            Shader shader = Shader.Find("VRL/Stylized Toon");
            if (shader == null) { message = "Toon shader not found. Check the Console for import errors."; return; }
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/VRLStylized", "Generated");
            int changed = 0, skipped = 0;
            var converted = new Dictionary<Material, Material>();
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Apply VRL Toon");
            foreach (var renderer in Renderers())
            {
                var backup = renderer.GetComponent<StylizedMaterialBackup>();
                if (backup != null && backup.entries.Exists(e => e.renderer == renderer)) continue;
                var originals = renderer.sharedMaterials;
                var applied = (Material[])originals.Clone();
                bool any = false;
                for (int i = 0; i < originals.Length; ++i)
                {
                    var source = originals[i];
                    if (source == null || source.shader == shader) continue;
                    if (source.renderQueue >= 3000 || (source.HasProperty("_Surface") && source.GetFloat("_Surface") > 0)) { ++skipped; continue; }
                    if (!converted.TryGetValue(source, out var material))
                    {
                        material = Convert(source, shader);
                        var path = AssetDatabase.GenerateUniqueAssetPath(Folder + "/Toon.mat");
                        AssetDatabase.CreateAsset(material, path);
                        converted.Add(source, material);
                    }
                    applied[i] = material; any = true;
                }
                if (!any) continue;
                if (backup == null) backup = Undo.AddComponent<StylizedMaterialBackup>(renderer.gameObject);
                Undo.RecordObject(backup, "Record original materials");
                backup.entries.Add(new StylizedMaterialBackup.Entry { renderer = renderer, originals = originals, applied = applied });
                Undo.RecordObject(renderer, "Assign Toon materials"); renderer.sharedMaterials = applied;
                Mark(backup); Mark(renderer); ++changed;
            }
            Undo.CollapseUndoOperations(group);
            AssetDatabase.SaveAssets();
            message = $"Converted {changed} renderers; skipped {skipped} transparent slots. Generated materials are saved assets. Restore or Undo restores assignments; assets remain reusable.";
        }
        public static Material Convert(Material source, Shader shader)
        {
            var material = new Material(shader) { name = source.name + " Toon" };
            string map = source.HasProperty("baseColorTexture") ? "baseColorTexture" : source.HasProperty("_BaseMap") ? "_BaseMap" : source.HasProperty("_MainTex") ? "_MainTex" : null;
            if (map != null)
            {
                material.SetTexture("_BaseMap", source.GetTexture(map));
                material.SetTextureScale("_BaseMap", source.GetTextureScale(map));
                material.SetTextureOffset("_BaseMap", source.GetTextureOffset(map));
            }
            if (source.HasProperty("baseColorFactor")) material.SetColor("_BaseColor", source.GetColor("baseColorFactor"));
            else if (source.HasProperty("_BaseColor")) material.SetColor("_BaseColor", source.GetColor("_BaseColor"));
            else if (source.HasProperty("_Color")) material.SetColor("_BaseColor", source.GetColor("_Color"));
            if (source.HasProperty("_Cull")) material.SetFloat("_Cull", source.GetFloat("_Cull"));
            else if (source.HasProperty("_CullMode")) material.SetFloat("_Cull", source.GetFloat("_CullMode"));
            else if (source.doubleSidedGI) material.SetFloat("_Cull", 0);
            bool cutout = source.IsKeywordEnabled("_ALPHATEST_ON") || (source.HasProperty("_AlphaClip") && source.GetFloat("_AlphaClip") > 0.5f);
            if (cutout)
            {
                material.SetFloat("_AlphaClip", 1); material.EnableKeyword("_ALPHATEST_ON");
                if (source.HasProperty("_Cutoff")) material.SetFloat("_Cutoff", source.GetFloat("_Cutoff"));
                else if (source.HasProperty("alphaCutoff")) material.SetFloat("_Cutoff", source.GetFloat("alphaCutoff"));
                material.renderQueue = (int)RenderQueue.AlphaTest;
                material.SetOverrideTag("RenderType", "TransparentCutout");
            }
            return material;
        }
        void Restore()
        {
            int restored = 0;
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Restore VRL materials");
            foreach (var renderer in Renderers())
            {
                var backup = renderer.GetComponent<StylizedMaterialBackup>();
                if (backup == null) continue;
                var entry = backup.entries.Find(e => e.renderer == renderer);
                if (entry == null) continue;
                Undo.RecordObject(renderer, "Restore materials"); renderer.sharedMaterials = entry.originals; Mark(renderer);
                Undo.RecordObject(backup, "Remove backup"); backup.entries.Remove(entry); Mark(backup);
                if (backup.entries.Count == 0) Undo.DestroyObjectImmediate(backup);
                ++restored;
            }
            Undo.CollapseUndoOperations(group);
            message = $"Restored {restored} renderers. Generated material assets are retained.";
        }
        void CreateDemo()
        {
            var shader = Shader.Find("VRL/Stylized Toon");
            if (shader == null) { message = "Shader has not imported successfully. Check Console."; return; }
            var root = new GameObject("VRL Toon Demo"); Undo.RegisterCreatedObjectUndo(root,"Create Toon demo");
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere); sphere.transform.SetParent(root.transform); sphere.transform.position = Vector3.up;
            var plane = GameObject.CreatePrimitive(PrimitiveType.Plane); plane.transform.SetParent(root.transform); plane.transform.localScale = Vector3.one * 0.5f;
            var lightObject = new GameObject("Demo directional light", typeof(Light)); lightObject.transform.SetParent(root.transform);
            lightObject.transform.rotation = Quaternion.Euler(40,-35,0);
            var light = lightObject.GetComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.5f; light.shadows = LightShadows.Soft;
            socketTarget = null; targetModel = root; Selection.activeGameObject = root; Apply();
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.Frame(new Bounds(Vector3.up, Vector3.one * 5),false);
            message = "Demo created in the current scene. Rotate Demo directional light to inspect bands and shadows. Existing scene lights also contribute.";
        }
        void DrawTarget()
        {
            EditorGUILayout.LabelField("Model target",EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            var next = (GameObject)EditorGUILayout.ObjectField("Target model",targetModel,typeof(GameObject),true);
            if (EditorGUI.EndChangeCheck()) { targetModel = next; inspected = null; socketTarget = null; }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Use selected model")) { targetModel = Selection.activeGameObject; inspected = null; socketTarget = null; }
            if (GUILayout.Button("Clear target")) { targetModel = null; inspected = null; socketTarget = null; }
            EditorGUILayout.EndHorizontal();
            if (targetModel != null && EditorUtility.IsPersistent(targetModel))
            {
                EditorGUILayout.HelpBox("Model asset selected. Add a scene instance before applying styles. FBX, GLB and converted Blender models use the same workflow.",MessageType.Info);
                if (GUILayout.Button("Add target model to scene")) InstantiateTarget();
            }
            else if (targetModel != null)
            {
                var renderers = Renderers(); int skinned = 0;
                foreach (var r in renderers) if (r is SkinnedMeshRenderer) ++skinned;
                EditorGUILayout.LabelField($"{renderers.Count} renderers / {skinned} skinned renderers");
                EditorGUILayout.HelpBox("All model operations use this target, even when you select a light or material. Clear target to follow the current selection.",MessageType.None);
            }
            else EditorGUILayout.HelpBox("Drag a scene model or imported model asset here. With no target, tools follow the current scene selection.",MessageType.Info);
            EditorGUILayout.HelpBox("Blender: import .blend into Assets with Blender installed, or export FBX/GLB. Wait for Unity to create a model asset, then assign it above. Blender shader nodes are not converted by this tool.",MessageType.None);
        }
        void InstantiateTarget()
        {
            if (targetModel == null || !EditorUtility.IsPersistent(targetModel)) return;
            if (!PrefabUtility.IsPartOfPrefabAsset(targetModel))
            { message = "Choose an imported model or prefab asset. Check the Console if model import failed."; return; }
            var instance = PrefabUtility.InstantiatePrefab(targetModel) as GameObject;
            if (instance == null) { message = "Could not instantiate the model asset."; return; }
            Undo.RegisterCreatedObjectUndo(instance,"Add model to scene");
            targetModel = instance; inspected = null; socketTarget = null; Selection.activeGameObject = instance;
            var renderers = Renderers();
            if (renderers.Count > 0)
            {
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                SceneView.lastActiveSceneView?.Frame(bounds,false);
                message = "Model added. Click Apply Toon to style it. Original materials and animation setup are preserved.";
            }
            else message = "Model added but no mesh renderers were found. Check the asset import settings.";
        }
    }
}
