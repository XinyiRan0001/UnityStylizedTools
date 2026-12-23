using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace VRL.Stylized
{
    public sealed partial class StylizedModelWindow : EditorWindow
    {
        internal static void EnsureGeneratedFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/VRLStylized")) AssetDatabase.CreateFolder("Assets","VRLStylized");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/VRLStylized","Generated");
        }
        const string Folder = "Assets/VRLStylized/Generated";
        string message = "";
        [SerializeField] Material inspected;
        bool socketDetails;
        bool hairExpanded;
        [SerializeField] GameObject targetModel;
        [SerializeField] StylizedPreset preset;
        [SerializeField] FaceSdfEditor faceSdf = new FaceSdfEditor();
        [MenuItem("Tools/VRL/Stylized Model")]
        static void Open() => GetWindow<StylizedModelWindow>("VRL Stylized Model");
        [SerializeField] bool basic = true, shadows, paintPanel, normalsPanel, emissionPanel, specPanel, clothPanel, skinPanel, revealPanel, capPanel, rimPanel, outlinePanel, presets, eyes, extras;

        static bool Section(ref bool open, string label)
        {
            EditorGUILayout.Space(3);
            open = EditorGUILayout.Foldout(open, label, true, EditorStyles.foldoutHeader);
            return open;
        }

        void OnSelectionChange()
        {
            if (!targetModel) ResetContext();
            Repaint();
        }
        void ResetContext()
        {
            inspected = null;
            message = "";
            socketDetails = false;
            System.Array.Clear(scroll,0,scroll.Length);
        }

        static readonly string[] Views = { "Final", "Base Color", "World Normal", "Shadow", "Face SDF",
            "Specular", "Rim Light", "UV Checker", "Emission", "Hair Shadow", "Shadow Mask", "Shadow Overlap" };
        static readonly string[] Hints = {
            "Preview all VRL Toon surfaces in Scene and Game without editing materials.",
            "Base texture multiplied by its tint, before lighting and color simplification.",
            "Edited world normals mapped to RGB. Look for abrupt color changes along seams.",
            "Main light band after painted and face adjustments. White is lit. Black is shadow.",
            "Directional face lighting inside the SDF mask. Rotate the main light. Inactive areas are black.",
            "Stylized specular, hair highlights and cloth reflection. Black means no contribution.",
            "Material and lighting controller rim before compositing. Screen space rim is paused.",
            "Check the tiled base UVs. Stretched squares indicate distortion.",
            "Surface emission before bloom. Non-emissive areas are black.",
            "White shows stronger bangs shadow before socket lighting. Check binding and light direction.",
            "Applied paint adjustment. Gray is neutral, black darkens and white lightens.",
            "Red shows Face SDF shadow, green shows bangs and yellow shows overlap. Brighter channels indicate stronger masks."
        };
        [NonSerialized] int debugView;
        int checkerTiles = 16;

        void SetView(int mode)
        {
            debugView = mode;
            Shader.SetGlobalFloat("_VRLCheckerTiles",checkerTiles);
            Shader.SetGlobalFloat("_VRLDebugView",mode);
            SceneView.RepaintAll();
            EditorApplication.QueuePlayerLoopUpdate();
        }

        void OnDisable()
        {
            if (debugView!=0) SetView(0);
        }

        void DrawDebugView()
        {
            EditorGUILayout.LabelField("Rendering Debug View",EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            int next = EditorGUILayout.Popup("View",debugView,Views);
            if (next==7) checkerTiles = EditorGUILayout.IntSlider("Tiles",checkerTiles,2,128);
            if (EditorGUI.EndChangeCheck()) SetView(next);
            EditorGUILayout.HelpBox(Hints[debugView],MessageType.Info);
            EditorGUILayout.Space();
        }

        void OnGUI()
        {
            DrawTarget();
            var materials = SelectedToonMaterials();
            if (materials.Count > 0)
            {
                var labels = materials.ConvertAll(m => m.name);
                var meshes = Renderers();
                for (int i=0; i<materials.Count; i++)
                {
                    var m = materials[i];
                    var r = meshes.Find(x => System.Array.IndexOf(x.sharedMaterials,m) >= 0);
                    labels[i] = ($"{i+1}. {m.name}" + (r ? "  -  " + r.name : "")).Replace('/', '-');
                }
                int slot = EditorGUILayout.Popup("Material to edit", Mathf.Max(0, materials.IndexOf(inspected)), labels.ToArray());
                if (inspected && inspected != materials[slot]) ResetContext();
                inspected = materials[slot];
            }
            else
            {
                inspected = null;
                EditorGUILayout.LabelField("Material to edit", "No Toon materials");
            }
            Navigation();
            if (debugView!=0)
            {
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label("Debug · "+Views[debugView],EditorStyles.boldLabel);
                if (GUILayout.Button("Return to Final")) SetView(0);
                EditorGUILayout.EndHorizontal();
            }
            if (query.Length>0 || favorites) { Results(); return; }
            int index=(int)workspace;
            scroll[index]=EditorGUILayout.BeginScrollView(scroll[index]);
            EditorGUILayout.LabelField(Help[index],EditorStyles.wordWrappedMiniLabel);
            if (!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message,MessageType.None);
            if (workspace==Tab.Lighting) DrawLighting();
            else if (workspace==Tab.Rendering)
            {
                DrawDebugView();
                if (GUILayout.Button("Enable VRL Rendering in URP")) message=OutlineSetup.Install();
                DrawDepthOfField();
                EditorGUILayout.Space();
                effect=EditorGUILayout.Popup("Renderer effects",effect,Effects);
                EditorGUILayout.HelpBox("Shared by all cameras on the configured renderer.",MessageType.None);
                OutlineSetup.DrawInnerSettings(effect);
            }
            else if (workspace==Tab.Performance) DrawPerformanceTools();
            else if (workspace==Tab.Presets)
            {
                DrawCharacterTools();
                if (inspected) DrawMaterialPresets(materials);
            }
            else if (workspace==Tab.Setup)
            {
                DrawSetupStatus();
                DrawCharacterTools();
                EditorGUILayout.LabelField("Model Setup", EditorStyles.boldLabel);
                EditorGUILayout.HelpBox("Choose a scene root. Apply Toon once to convert opaque and cutout materials. Transparent slots are skipped. Normal and metallic maps are not transferred.",MessageType.Info);
                using (new EditorGUI.DisabledScope(Renderers().Count == 0))
                {
                    if (GUILayout.Button("Apply Toon to selected models")) Apply();
                    EditorGUILayout.LabelField("Compare model (keep settings)", EditorStyles.boldLabel);
                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button("Original")) Compare(true);
                    if (GUILayout.Button("Toon")) SwitchStyle(0);
                    if (GUILayout.Button("Cool / Warm")) SwitchStyle(1);
                    EditorGUILayout.EndHorizontal();
                    if (GUILayout.Button("Open Before / After")) SplitComparisonWindow.Open(Renderers(),targetModel ? targetModel : Selection.activeGameObject);
                    EditorGUILayout.HelpBox("Use Freeze Pose and Shadow Comparison to inspect bangs over Face SDF. Reopen to change the target.", MessageType.None);
                    if (GUILayout.Button("Restore originals and end comparison")) Restore();
                }
                if (Section(ref extras,"Additional Tools") && GUILayout.Button("Create Toon demo (sphere + light)")) CreateDemo();
                if (inspected && GUILayout.Button("Edit Material")) Navigate(Tab.Material);
            }
            else if (workspace==Tab.Character)
            {
                if (inspected)
                {
                    EditorGUILayout.HelpBox("Choose the face material above. Face and socket settings affect all objects using it.",MessageType.None);
                    if (Section(ref eyes,"Eye Socket Lighting")) DrawSocketColors(inspected);
                    faceSdf.Draw(inspected, Renderers());
                }
                else DrawMissingMaterial();
                using (new EditorGUI.DisabledScope(Renderers().Count==0))
                    if (GUILayout.Button("Enable animation-driven outlines on selected models")) EnableDynamicOutlines();
            }
            else if (inspected) DrawMaterials(materials);
            else DrawMissingMaterial();
            EditorGUILayout.EndScrollView();
        }
        void DrawMissingMaterial()
        {
            EditorGUILayout.HelpBox("Choose a scene root and apply Toon in Setup, or clear the target and select a Toon material in Project.",MessageType.Info);
            if (GUILayout.Button("Open Setup")) Navigate(Tab.Setup);
        }

        [SerializeField] Camera focusCamera;
        [SerializeField] bool focusOpen;

        void DrawDepthOfField()
        {
            if (!Section(ref focusOpen,"Depth of Field")) return;
            if (!focusCamera) focusCamera = Camera.main;
            focusCamera = (Camera)EditorGUILayout.ObjectField("Game Camera",focusCamera,typeof(Camera),true);
            if (!focusCamera || EditorUtility.IsPersistent(focusCamera))
            {
                EditorGUILayout.HelpBox("Choose a camera from the scene.",MessageType.Info);
                return;
            }
            EditorGUILayout.HelpBox("View the result in Game. Only this camera is affected. Enable VRL Rendering above and turn off any Volume Depth of Field to avoid double blur.",MessageType.Info);
            var focus = focusCamera.GetComponent<StylizedDepthOfField>();
            if (!focus)
            {
                if (GUILayout.Button("Add Depth of Field to Camera"))
                {
                    focus = Undo.AddComponent<StylizedDepthOfField>(focusCamera.gameObject);
                    FocusCharacter(focus);
                }
                return;
            }
            bool active = EditorGUILayout.Toggle("Enable Depth of Field",focus.enabled);
            if (active != focus.enabled)
            {
                Undo.RecordObject(focus,"Toggle Depth of Field");
                focus.enabled = active;
                Mark(focus);
                EditorApplication.QueuePlayerLoopUpdate();
            }
            if (!active) return;
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Focus on Character")) FocusCharacter(focus);
                if (GUILayout.Button("Lock Distance"))
                {
                    Undo.RecordObject(focus,"Lock focus distance");
                    focus.focusDistance = focus.Distance;
                    focus.focusTarget = null;
                    focus.localOffset = Vector3.zero;
                    Mark(focus);
                    EditorApplication.QueuePlayerLoopUpdate();
                }
            }
            using var data = new SerializedObject(focus);
            var target = data.FindProperty("focusTarget");
            EditorGUILayout.PropertyField(target);
            if (target.objectReferenceValue)
            {
                EditorGUILayout.PropertyField(data.FindProperty("localOffset"));
                EditorGUILayout.LabelField("Focus depth",focus.Distance.ToString("0.###") + " units");
                if (focus.TargetDepth <= 0) EditorGUILayout.HelpBox("Target is behind the camera. Using the saved distance.",MessageType.Warning);
            }
            else EditorGUILayout.PropertyField(data.FindProperty("focusDistance"));
            EditorGUILayout.PropertyField(data.FindProperty("previewFocus"),new GUIContent("Preview Focus"));
            EditorGUILayout.HelpBox("Green stays sharp. Orange shows foreground blur and blue shows background blur. Turn Preview Focus off for the final picture.",MessageType.None);
            EditorGUILayout.PropertyField(data.FindProperty("focusRange"),new GUIContent("Sharp Range","Full depth of the sharp region centered on the target."));
            EditorGUILayout.PropertyField(data.FindProperty("nearTransition"));
            EditorGUILayout.PropertyField(data.FindProperty("farTransition"));
            EditorGUILayout.PropertyField(data.FindProperty("foreground"),new GUIContent("Foreground Blur"));
            EditorGUILayout.PropertyField(data.FindProperty("radius"),new GUIContent("Blur Radius (px)"));
            EditorGUILayout.HelpBox("Shorter transitions increase blur closer to the subject. Set Foreground Blur to zero for background only. Distances use world units.",MessageType.None);
            if (data.ApplyModifiedProperties()) EditorApplication.QueuePlayerLoopUpdate();
        }

        void FocusCharacter(StylizedDepthOfField focus)
        {
            var meshes = Renderers();
            if (meshes.Count == 0)
            {
                message = "Choose the character root as Target model or assign a Focus Target directly.";
                return;
            }
            Transform anchor = null;
            Vector3 offset = Vector3.zero;
            foreach (var mesh in meshes)
            {
                var frame = mesh.GetComponent<FaceFrame>();
                if (!frame || !frame.head || !frame.isActiveAndEnabled) continue;
                anchor = frame.head;
                offset = frame.center;
                break;
            }
            if (!anchor)
                foreach (var mesh in meshes)
                {
                    if (!(mesh is SkinnedMeshRenderer)) continue;
                    anchor = FaceSdfEditor.FindHead(mesh);
                    if (anchor) break;
                }
            if (!anchor)
            {
                var bounds = meshes[0].bounds;
                foreach (var mesh in meshes) bounds.Encapsulate(mesh.bounds);
                anchor = targetModel ? targetModel.transform : meshes[0].transform;
                offset = anchor.InverseTransformPoint(bounds.center);
            }
            if (anchor.gameObject.scene != focus.gameObject.scene)
            {
                message = "Choose a focus target in the camera scene.";
                return;
            }
            Undo.RecordObject(focus,"Focus on character");
            focus.focusTarget = anchor;
            focus.localOffset = offset;
            focus.focusDistance = focus.Distance;
            Mark(focus);
            message = "Tracking " + anchor.name + ". Use Preview Focus in Game to check the sharp area.";
            EditorApplication.QueuePlayerLoopUpdate();
        }

        [SerializeField] Light lightingKey;

        internal static Light FindKey()
        {
            if (RenderSettings.sun && RenderSettings.sun.isActiveAndEnabled && RenderSettings.sun.type == LightType.Directional)
                return RenderSettings.sun;
            Light best = null;
            foreach (var candidate in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (candidate.isActiveAndEnabled && candidate.type == LightType.Directional &&
                    (!best || candidate.intensity > best.intensity)) best = candidate;
            return best;
        }

        void DrawLighting()
        {
            EditorGUILayout.LabelField("Stylized Lighting Controller",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("The key is a scene Directional Light. Fill and rim affect all VRL Toon surfaces. Pin a model above if you want to keep its material selection.",MessageType.Info);
            if (!lightingKey) lightingKey = FindKey();
            lightingKey = (Light)EditorGUILayout.ObjectField("Key Light",lightingKey,typeof(Light),true);
            if (GUILayout.Button("Find Scene Main Light")) lightingKey = FindKey();
            var key = lightingKey;
            if (!key)
            {
                if (GUILayout.Button("Create Directional Key Light"))
                {
                    var go = new GameObject("VRL Key Light",typeof(Light));
                    lightingKey = go.GetComponent<Light>();
                    lightingKey.type = LightType.Directional;
                    lightingKey.shadows = LightShadows.Soft;
                    go.transform.rotation = Quaternion.Euler(35,-35,0);
                    Undo.RegisterCreatedObjectUndo(go,"Create VRL Key Light");
                }
                return;
            }
            if (EditorUtility.IsPersistent(key) || !key.isActiveAndEnabled || key.type != LightType.Directional)
            {
                EditorGUILayout.HelpBox("Choose an enabled Directional Light in the scene.",MessageType.Warning);
                return;
            }
            if (key != FindKey())
            {
                EditorGUILayout.HelpBox("Choose Find Scene Main Light or set this light as the Sun Source in Window > Rendering > Lighting > Environment.",MessageType.Warning);
                return;
            }
            var rig = key.GetComponent<StylizedLightingController>();
            if (!rig)
            {
                EditorGUILayout.HelpBox("Adding the controller stores the current key settings and enables Toon fill and rim. It leaves the key unchanged.",MessageType.Info);
                if (GUILayout.Button("Add Lighting Controller"))
                {
                    rig = Undo.AddComponent<StylizedLightingController>(key.gameObject);
                    Undo.RecordObject(rig,"Capture original key");
                    rig.CaptureKey();
                    Mark(rig);
                    SceneView.RepaintAll();
                }
                return;
            }
            bool enabled = EditorGUILayout.Toggle("Enable Fill and Rim",rig.enabled);
            if (enabled != rig.enabled)
            {
                Undo.RecordObject(rig,"Toggle Toon lights");
                rig.enabled = enabled;
                Mark(rig);
                SceneView.RepaintAll();
            }
            EditorGUILayout.HelpBox("Presets change the scene key and both Toon lights. Use Ctrl+Z to undo. With several directional lights, set Sun Source to keep this key active.",MessageType.None);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Studio")) ApplyLighting(rig,0);
                if (GUILayout.Button("Daylight")) ApplyLighting(rig,1);
                if (GUILayout.Button("Sunset")) ApplyLighting(rig,2);
                if (GUILayout.Button("Night")) ApplyLighting(rig,3);
            }
            EditorGUILayout.LabelField("Key Light",EditorStyles.boldLabel);
            var rotation = key.transform.eulerAngles;
            EditorGUI.BeginChangeCheck();
            var tint = EditorGUILayout.ColorField("Color",key.color);
            float power = EditorGUILayout.FloatField("Intensity",key.intensity);
            float shadow = key.shadowStrength;
            if (key.shadows != LightShadows.None)
                shadow = EditorGUILayout.Slider("Shadow Strength",shadow,0,1);
            bool lightChanged = EditorGUI.EndChangeCheck();
            EditorGUI.BeginChangeCheck();
            float yaw = EditorGUILayout.Slider("Yaw",Mathf.DeltaAngle(0,rotation.y),-180,180);
            float pitch = EditorGUILayout.Slider("Elevation",Mathf.DeltaAngle(0,rotation.x),-90,90);
            bool turned = EditorGUI.EndChangeCheck();
            if (lightChanged || turned)
            {
                Undo.RecordObjects(new UnityEngine.Object[]{key,key.transform},"Adjust scene key");
                if (lightChanged) { key.color = tint; key.intensity = Mathf.Max(0,power); key.shadowStrength = shadow; }
                if (turned) key.transform.rotation = Quaternion.Euler(pitch,yaw,rotation.z);
                Mark(key); Mark(key.transform);
                SceneView.RepaintAll();
            }
            if (rig.hasOriginal && GUILayout.Button("Restore Original Key"))
            {
                Undo.RecordObjects(new UnityEngine.Object[]{key,key.transform},"Restore key");
                rig.RestoreKey();
                Mark(key); Mark(key.transform);
                SceneView.RepaintAll();
            }
            EditorGUILayout.HelpBox("Yaw offsets follow the key. Elevation is measured from the horizon. Rim width follows surface normals. For pixel width use Rendering > Screen Space Rim Light.",MessageType.None);
            using (new EditorGUI.DisabledScope(!rig.enabled))
            using (var data = new SerializedObject(rig))
            {
                DrawAccent(data,"fill","Fill Light");
                DrawAccent(data,"rim","Rim Light");
                if (data.ApplyModifiedProperties()) SceneView.RepaintAll();
            }
        }

        static void DrawAccent(SerializedObject data,string prefix,string title)
        {
            var active = data.FindProperty(prefix+"Enabled");
            EditorGUILayout.PropertyField(active,new GUIContent(title));
            if (!active.boolValue) return;
            using (new EditorGUI.IndentLevelScope())
            {
                EditorGUILayout.PropertyField(data.FindProperty(prefix+"Color"),new GUIContent("Color"));
                EditorGUILayout.PropertyField(data.FindProperty(prefix+"Intensity"),new GUIContent("Intensity"));
                EditorGUILayout.PropertyField(data.FindProperty(prefix+"Yaw"),new GUIContent("Yaw Offset"));
                EditorGUILayout.PropertyField(data.FindProperty(prefix+"Elevation"),new GUIContent("Elevation"));
                if (prefix == "rim")
                {
                    EditorGUILayout.PropertyField(data.FindProperty("rimWidth"),new GUIContent("Width"));
                    EditorGUILayout.PropertyField(data.FindProperty("rimSoftness"),new GUIContent("Softness"));
                }
            }
        }

        static void ApplyLighting(StylizedLightingController rig,int preset)
        {
            var key = rig.GetComponent<Light>();
            Undo.RecordObjects(new UnityEngine.Object[]{rig,key,key.transform},"Apply lighting preset");
            rig.enabled = rig.fillEnabled = rig.rimEnabled = true;
            rig.fillYaw = 70; rig.rimYaw = -105;
            rig.fillElevation = 12; rig.rimElevation = 25;
            rig.rimWidth = 0.32f; rig.rimSoftness = 0.5f;
            void Set(float pitch,float yaw,Color main,float intensity,Color fill,float bounce,Color rim,float edge)
            {
                key.transform.rotation = Quaternion.Euler(pitch,yaw,0);
                key.color = main; key.intensity = intensity;
                rig.fillColor = fill; rig.fillIntensity = bounce;
                rig.rimColor = rim; rig.rimIntensity = edge;
            }
            switch (preset)
            {
                case 1: Set(52,-28,new Color(1,.97f,.9f),1.25f,new Color(.72f,.85f,1),.32f,Color.white,.48f); break;
                case 2: Set(15,-62,new Color(1,.68f,.42f),1.4f,new Color(.66f,.55f,1),.48f,new Color(1,.52f,.28f),1.3f); break;
                case 3: Set(32,-45,new Color(.52f,.64f,1),.65f,new Color(.52f,.42f,.9f),.22f,new Color(.35f,.78f,1),1.1f); break;
                default: Set(32,-35,new Color(1,.94f,.9f),1,new Color(.8f,.86f,1),.28f,new Color(1,.82f,.85f),.7f); break;
            }
            Mark(key); Mark(key.transform); Mark(rig);
            SceneView.RepaintAll();
        }

        void DrawSocketColors(Material target)
        {
            EditorGUILayout.HelpBox("Optional. Use two distinct UV regions on this material. Leave Socket fill at zero for painted eyes.",MessageType.Info);
            if (GUILayout.Button("Open UV Region Picker")) UVRegionPicker.Open(target,Renderers(),true);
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

        static void DrawEmission(Material m)
        {
            EditorGUI.BeginChangeCheck();
            bool enabled = EditorGUILayout.Toggle("Enable Emission",m.GetFloat("_GlowEnabled") > 0.5f);
            var color = m.GetColor("_GlowColor");
            var map = m.GetTexture("_GlowMap");
            float power = m.GetFloat("_GlowPower"), contribution = m.GetFloat("_GlowContribution");
            if (enabled)
            {
                EditorGUILayout.HelpBox("Adds color even in shadow. Use an RGB map on the base UVs. Black stays dark, white uses the full color. An empty map lights the entire material.",MessageType.Info);
                color = EditorGUILayout.ColorField(new GUIContent("Emission Color (HDR)"),color,true,false,true);
                power = EditorGUILayout.Slider("Emission Intensity",power,0,8);
                map = (Texture)EditorGUILayout.ObjectField("Emission Map (RGB)",map,typeof(Texture2D),false);
                contribution = EditorGUILayout.Slider("Bloom Contribution",contribution,0,2);
                EditorGUILayout.HelpBox("For a halo, enable Rendering > Stylized Bloom > Emission Only. Set Contribution to zero to keep the surface bright without a halo in that mode.",MessageType.None);
            }
            if (!EditorGUI.EndChangeCheck()) return;
            Undo.RecordObject(m,"Edit Emission");
            m.SetFloat("_GlowEnabled",enabled ? 1 : 0);
            m.SetColor("_GlowColor",color);
            m.SetTexture("_GlowMap",map);
            m.SetFloat("_GlowPower",power);
            m.SetFloat("_GlowContribution",contribution);
            EditorUtility.SetDirty(m);
            SceneView.RepaintAll();
        }

        static Texture2D NewMask(string name,byte value)
        {
            string path = EditorUtility.SaveFilePanelInProject("Create linear mask",name,"png","Choose a new file for painting.");
            if (string.IsNullOrEmpty(path)) return null;
            path = AssetDatabase.GenerateUniqueAssetPath(path);
            var texture = new Texture2D(1024,1024,TextureFormat.RGB24,false,true);
            try
            {
                var pixels = new Color32[1024*1024];
                Array.Fill(pixels,new Color32(value,value,value,255));
                texture.SetPixels32(pixels);
                texture.Apply();
                System.IO.File.WriteAllBytes(path,texture.EncodeToPNG());
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Texture2D MaskField(Texture2D map,string name,byte initial)
        {
            map = (Texture2D)EditorGUILayout.ObjectField("Mask (R)",map,typeof(Texture2D),false);
            if (GUILayout.Button("Create and Assign Linear PNG"))
            {
                var created = NewMask(name,initial);
                if (created) { map = created; GUI.changed = true; }
            }
            if (map && map.isDataSRGB)
                EditorGUILayout.HelpBox("Disable sRGB in the mask import settings for accurate values.",MessageType.Warning);
            return map;
        }

        static void DrawShadowMask(Material m)
        {
            EditorGUI.BeginChangeCheck();
            bool enabled = EditorGUILayout.Toggle("Enable Shadow Mask",m.GetFloat("_PaintEnabled") > 0.5f);
            int mode = Mathf.RoundToInt(m.GetFloat("_PaintMode"));
            bool invert = m.GetFloat("_PaintInvert") > 0.5f;
            float strength = m.GetFloat("_PaintStrength");
            var map = m.GetTexture("_PaintMap") as Texture2D;
            if (enabled)
            {
                mode = EditorGUILayout.Popup("Mode",mode,new[] { "Darken", "Lift", "Both" });
                EditorGUILayout.HelpBox(mode == 2 ? "Paint black for shadow, 50% gray to preserve lighting and white for light." :
                    "White keeps current lighting. Paint black to " + (mode == 0 ? "add shadow." : "lift shadows."),MessageType.Info);
                map = MaskField(map,"ShadowMask",mode == 2 ? (byte)128 : (byte)255);
                invert = EditorGUILayout.Toggle("Invert",invert);
                strength = EditorGUILayout.Slider("Strength",strength,0,1);
                EditorGUILayout.HelpBox("Paint the red channel on the base UVs and save the PNG in Assets. Preview shows darkening in black, no change in gray and lift in white. Contact and bangs shadows remain separate.",MessageType.None);
                if (!map) EditorGUILayout.HelpBox("An empty mask samples white across the material.",MessageType.Warning);
            }
            if (!EditorGUI.EndChangeCheck()) return;
            Undo.RecordObject(m,"Edit Shadow Mask");
            m.SetFloat("_PaintEnabled",enabled ? 1 : 0);
            m.SetFloat("_PaintMode",mode);
            m.SetFloat("_PaintInvert",invert ? 1 : 0);
            m.SetFloat("_PaintStrength",strength);
            m.SetTexture("_PaintMap",map);
            EditorUtility.SetDirty(m);
            SceneView.RepaintAll();
        }

        void DrawNormals(Material m)
        {
            EditorGUI.BeginChangeCheck();
            bool active = EditorGUILayout.Toggle("Enable Normal Editing",m.GetFloat("_EditNormals") > 0.5f);
            int shape = Mathf.RoundToInt(m.GetFloat("_EditShape"));
            Vector3 axis = m.GetVector("_EditAxis"), center = m.GetVector("_EditCenter"), radii = m.GetVector("_EditRadii");
            float weight = m.GetFloat("_EditWeight");
            var mask = m.GetTexture("_EditMask") as Texture2D;
            if (active)
            {
                shape = EditorGUILayout.Popup("Shape",shape,new[] { "Direction", "Ellipsoid", "Cylinder" });
                weight = EditorGUILayout.Slider("Normal Blend",weight,0,1);
                if (shape != 1)
                {
                    axis = EditorGUILayout.Vector3Field(shape == 0 ? "Local Direction" : "Cylinder Axis",axis);
                    if (axis.sqrMagnitude < 1e-8f) EditorGUILayout.HelpBox("Enter a nonzero direction.",MessageType.Warning);
                }
                if (shape != 0)
                {
                    var sources = Renderers().FindAll(r => Array.IndexOf(r.sharedMaterials,m)>=0);
                    if (sources.Count > 0)
                    {
                        int pick = EditorGUILayout.Popup("Fit to Mesh Bounds",0,GetFitLabels(sources));
                        if (pick > 0)
                        {
                            var bounds = sources[pick-1].localBounds;
                            center = bounds.center;
                            radii = bounds.extents;
                            GUI.changed = true;
                        }
                    }
                    center = EditorGUILayout.Vector3Field("Local Center",center);
                    if (shape == 1)
                        radii = EditorGUILayout.Vector3Field("Local Radii",radii);
                    radii = Vector3.Max(radii,Vector3.one*0.0001f);
                    EditorGUILayout.HelpBox("Fit uses the entire renderer. Adjust local center for the desired region. Shapes stay in renderer space and do not follow individual bones.",MessageType.None);
                }
                mask = MaskField(mask,"NormalEditMask",255);
                EditorGUILayout.HelpBox("White or empty applies the edit. Black preserves original normals. Inspect Edited Normals above. Clean Face SDF uses its own shadow boundary. Mesh data and outline normals stay unchanged.",MessageType.Info);
            }
            if (!EditorGUI.EndChangeCheck()) return;
            Undo.RecordObject(m,"Edit shading normals");
            m.SetFloat("_EditNormals",active ? 1 : 0);
            m.SetFloat("_EditShape",shape);
            m.SetFloat("_EditWeight",weight);
            m.SetVector("_EditAxis",axis);
            m.SetVector("_EditCenter",center);
            m.SetVector("_EditRadii",radii);
            m.SetTexture("_EditMask",mask);
            EditorUtility.SetDirty(m);
            SceneView.RepaintAll();
        }

        static string[] GetFitLabels(List<Renderer> sources)
        {
            var names = new string[sources.Count+1];
            names[0] = "Choose a mesh...";
            for (int i=0;i<sources.Count;i++) names[i+1] = (i+1) + ". " + sources[i].name;
            return names;
        }

        void DrawReveal(Material m)
        {
            EditorGUILayout.HelpBox("Enable Rendering > Hair Transparency. Set the fringe material to Bangs, then select a separate eyebrow material and choose Feature. Only overlapping pixels are blended.",MessageType.Info);
            EditorGUI.BeginChangeCheck();
            int role = EditorGUILayout.Popup("Role",Mathf.RoundToInt(m.GetFloat("_BrowRole")),new[]{"Off","Bangs","Feature"});
            string maskSlot = role == 2 ? "_FeatureMask" : "_BrowMask";
            var mask = m.GetTexture(maskSlot) as Texture2D;
            float opacity = m.GetFloat("_BrowOpacity"), gap = m.GetFloat("_BrowDistance"), fade = m.GetFloat("_BrowFade");
            Color tint = m.GetColor("_BrowTint");
            int source = Mathf.RoundToInt(m.GetFloat("_BrowSource"));
            Vector4 a = m.GetVector("_BrowUV0"), b = m.GetVector("_BrowUV1");
            if (role == 1)
            {
                opacity = EditorGUILayout.Slider("Feature Visibility",opacity,0,1);
                EditorGUILayout.HelpBox("Use white on the bangs and black on the rest of the hair. Empty includes the entire material.",MessageType.None);
            }
            if (role == 2)
            {
                source = EditorGUILayout.Popup("Feature Source",source,new[]{"UV Regions","Painted Mask","Dedicated Mesh"});
                if (source == 0)
                {
                    if (GUILayout.Button("Open UV Region Picker")) UVRegionPicker.Open(m,Renderers(),false);
                    a = EditorGUILayout.Vector4Field("Brow A",a);
                    b = EditorGUILayout.Vector4Field("Brow B",b);
                    if ((a.z<=a.x || a.w<=a.y) && (b.z<=b.x || b.w<=b.y))
                        EditorGUILayout.HelpBox("Empty regions reveal nothing. Set the bounds or choose Painted Mask.",MessageType.Warning);
                }
                if (source == 1)
                {
                    mask = MaskField(mask,"BrowMask",0);
                    if (!mask) EditorGUILayout.HelpBox("Assign a mask with white brows on black. Reveal is disabled until a mask is assigned.",MessageType.Warning);
                }
                if (source == 2) EditorGUILayout.HelpBox("Only for a material used exclusively by eyebrow geometry. Never use on a shared face material.",MessageType.Warning);
                tint = EditorGUILayout.ColorField("Feature Tint",tint);
                gap = EditorGUILayout.Slider("Maximum Gap",gap,0.001f,0.5f);
                fade = EditorGUILayout.Slider("Side Fade",fade,0,1);
            }
            if (role == 1) mask = MaskField(mask,"BangsMask",0);
            if (!EditorGUI.EndChangeCheck()) return;
            Undo.RecordObject(m,"Edit Hair Transparency");
            m.SetFloat("_BrowSource",source);
            m.SetVector("_BrowUV0",a);
            m.SetVector("_BrowUV1",b);
            m.SetFloat("_BrowRole",role);
            m.SetFloat("_BrowOpacity",opacity);
            m.SetFloat("_BrowDistance",gap);
            m.SetFloat("_BrowFade",fade);
            m.SetColor("_BrowTint",tint);
            m.SetTexture(maskSlot,mask);
            MarkMaterial(m);
        }

        static void MarkMaterial(Material m)
        {
            EditorUtility.SetDirty(m);
            SceneView.RepaintAll();
        }

        static void DrawSkin(Material m)
        {
            EditorGUI.BeginChangeCheck();
            bool active = EditorGUILayout.Toggle("Enable Skin Shading",m.GetFloat("_SkinEnabled") > 0.5f);
            var mask = m.GetTexture("_SkinMask") as Texture2D;
            var thin = m.GetTexture("_SkinThinMap") as Texture2D;
            float wrap = m.GetFloat("_SkinScatter"), width = m.GetFloat("_SkinWidth"), back = m.GetFloat("_SkinTransmission");
            Color tint = m.GetColor("_SkinWarmth");
            if (active)
            {
                EditorGUILayout.HelpBox("Rotate the key to the side to inspect warm shadow transitions. Move it behind the character for edge transmission. This is a stylized approximation.",MessageType.Info);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Soft Face")) { wrap=0.12f; width=0.35f; back=0.15f; GUI.changed=true; }
                    if (GUILayout.Button("Body")) { wrap=0.22f; width=0.5f; back=0.4f; GUI.changed=true; }
                    if (GUILayout.Button("Ears")) { wrap=0.25f; width=0.6f; back=1.3f; GUI.changed=true; }
                }
                tint = EditorGUILayout.ColorField("Scattering Tint",tint);
                wrap = EditorGUILayout.Slider("Diffuse Wrap",wrap,0,1);
                width = EditorGUILayout.Slider("Wrap Width",width,0.02f,1);
                back = EditorGUILayout.Slider("Backlight Strength",back,0,2);
                thin = (Texture2D)EditorGUILayout.ObjectField("Thin Areas (R)",thin,typeof(Texture2D),false);
                EditorGUILayout.HelpBox("Thin Areas controls backlight only. Paint ears white and thick areas black. Skin Mask below controls both effects. Empty maps are white.",MessageType.None);
                mask = MaskField(mask,"SkinMask",255);
            }
            if (!EditorGUI.EndChangeCheck()) return;
            Undo.RecordObject(m,"Edit Skin Shading");
            m.SetFloat("_SkinEnabled",active ? 1 : 0);
            m.SetColor("_SkinWarmth",tint);
            m.SetFloat("_SkinScatter",wrap);
            m.SetFloat("_SkinWidth",width);
            m.SetFloat("_SkinTransmission",back);
            m.SetTexture("_SkinMask",mask);
            m.SetTexture("_SkinThinMap",thin);
            MarkMaterial(m);
        }

        static void DrawCloth(Material m)
        {
            if (m.GetFloat("_HairEnabled") > 0.5f)
            {
                EditorGUILayout.HelpBox("Hair Shading takes priority. Disable it below to use Cloth Shading.",MessageType.Info);
                return;
            }
            EditorGUI.BeginChangeCheck();
            bool active = EditorGUILayout.Toggle("Enable Cloth Shading",m.GetFloat("_ClothEnabled") > 0.5f);
            Color tint = m.GetColor("_ClothTint");
            float sheen = m.GetFloat("_ClothSheen"), gloss = m.GetFloat("_ClothGloss");
            float rough = m.GetFloat("_ClothRoughness"), stretch = m.GetFloat("_ClothStretch");
            float angle = m.GetFloat("_ClothAngle");
            Texture mask = m.GetTexture("_ClothMask");
            if (active)
            {
                EditorGUILayout.HelpBox("Choose a fabric, then rotate the key light or orbit the camera. Cloth replaces standard and stylized highlights inside the mask. MatCap and rim lights remain independent.",MessageType.Info);
                using (new EditorGUILayout.HorizontalScope())
                {
                    void Fabric(string label,float edge,float shine,float width,float elongation)
                    {
                        if (!GUILayout.Button(label)) return;
                        sheen = edge; gloss = shine; rough = width; stretch = elongation;
                        GUI.changed = true;
                    }
                    Fabric("Cotton",0.22f,0.065f,0.85f,0.05f);
                    Fabric("Silk",0.32f,0.68f,0.36f,0.96f);
                    Fabric("Velvet",0.95f,0.035f,0.95f,0);
                }
                tint = EditorGUILayout.ColorField("Fiber Tint",tint);
                sheen = EditorGUILayout.Slider("Edge Sheen",sheen,0,2);
                gloss = EditorGUILayout.Slider("Surface Reflection",gloss,0,2);
                rough = EditorGUILayout.Slider("Roughness",rough,0,1);
                stretch = EditorGUILayout.Slider("Anisotropy",stretch,0,1);
                if (stretch > 0)
                    angle = EditorGUILayout.Slider("Fiber Angle (degrees)",angle,-90,90);
                mask = (Texture)EditorGUILayout.ObjectField("Cloth Mask (R)",mask,typeof(Texture2D),false);
                EditorGUILayout.HelpBox("Roughness widens reflections. Anisotropy stretches them along the UVs. Try 0 and 90 degrees on Silk. White or empty applies cloth, black keeps the original shading.",MessageType.None);
            }
            if (!EditorGUI.EndChangeCheck()) return;
            Undo.RecordObject(m,"Edit Cloth Shading");
            m.SetFloat("_ClothEnabled",active ? 1 : 0);
            m.SetColor("_ClothTint",tint);
            m.SetFloat("_ClothSheen",sheen);
            m.SetFloat("_ClothGloss",gloss);
            m.SetFloat("_ClothRoughness",rough);
            m.SetFloat("_ClothStretch",stretch);
            m.SetFloat("_ClothAngle",angle);
            m.SetTexture("_ClothMask",mask);
            EditorUtility.SetDirty(m);
            SceneView.RepaintAll();
        }

        static void DrawSpecular(Material m)
        {
            if (m.GetFloat("_HairEnabled") > 0.5f)
            {
                EditorGUILayout.HelpBox("Hair Shading takes priority. Turn it off below to use Stylized Specular.", MessageType.Info);
                return;
            }
            EditorGUI.BeginChangeCheck();
            if (m.GetFloat("_ClothEnabled") > 0.5f)
                EditorGUILayout.HelpBox("Cloth Shading overrides these highlights in white areas of the cloth mask.",MessageType.Info);
            bool active = EditorGUILayout.Toggle("Enable Stylized Specular", m.GetFloat("_StylizedSpecular") > 0.5f);
            Color tint = m.GetColor("_SpecTint");
            float strength = m.GetFloat("_SpecIntensity"), size = m.GetFloat("_SpecSize"), soft = m.GetFloat("_SpecFeather");
            var mask = m.GetTexture("_SpecMask");
            if (active)
            {
                EditorGUILayout.HelpBox("Replaces standard highlights. Try Metal on a curved surface, then rotate the main Directional Light or orbit the camera. Increase Size to widen the spot.", MessageType.Info);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Skin")) { tint = new Color(1,0.88f,0.84f); strength = 0.16f; size = 0.17f; soft = 0.65f; GUI.changed = true; }
                    if (GUILayout.Button("Fabric")) { tint = new Color(0.88f,0.92f,1); strength = 0.1f; size = 0.38f; soft = 0.85f; GUI.changed = true; }
                    if (GUILayout.Button("Metal")) { tint = Color.white; strength = 1.1f; size = 0.24f; soft = 0.08f; GUI.changed = true; }
                }
                tint = EditorGUILayout.ColorField("Highlight Tint", tint);
                strength = EditorGUILayout.Slider("Intensity", strength, 0, 2);
                size = EditorGUILayout.Slider("Size", size, 0.01f, 0.7f);
                soft = EditorGUILayout.Slider("Edge Softness", soft, 0, 1);
                mask = (Texture)EditorGUILayout.ObjectField("Specular Mask (R)", mask, typeof(Texture2D), false);
                EditorGUILayout.HelpBox("Optional mask uses the base UVs. White allows highlights, black hides them. Leave empty for full coverage.", MessageType.None);
            }
            if (!EditorGUI.EndChangeCheck()) return;
            Undo.RecordObject(m, "Edit Stylized Specular");
            m.SetFloat("_StylizedSpecular",active ? 1 : 0);
            m.SetColor("_SpecTint",tint);
            m.SetFloat("_SpecIntensity",strength);
            m.SetFloat("_SpecSize",size);
            m.SetFloat("_SpecFeather",soft);
            m.SetTexture("_SpecMask",mask);
            EditorUtility.SetDirty(m);
            SceneView.RepaintAll();
        }

        void DrawHair(Material m)
        {
            Section(ref hairExpanded, "Hair Shading");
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

        void DrawMaterials(List<Material> materials)
        {
            EditorGUILayout.HelpBox("Changes affect all objects sharing this material. Use Ctrl+Z to undo.", MessageType.None);
            EditorGUI.BeginChangeCheck();
            int preview = EditorGUILayout.Popup("Material Preview",Mathf.RoundToInt(inspected.GetFloat("_ArtPreview")),
                new[] { "Final", "Shadow Mask", "Edited Normals", "Normal Mask" });
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(inspected,"Change material preview");
                inspected.SetFloat("_ArtPreview",preview);
                EditorUtility.SetDirty(inspected);
                SceneView.RepaintAll();
            }
            if (preview != 0)
                EditorGUILayout.HelpBox("Preview is active on this material. Return to Final before saving or switching materials.",MessageType.Warning);
            if (Section(ref basic, "Base Shading"))
            {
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
                EditorGUILayout.LabelField("Lighting", EditorStyles.boldLabel);
                float ambient = EditorGUILayout.Slider("Environment fill", inspected.GetFloat("_AmbientStrength"), 0, 2);
                float specular = inspected.GetFloat("_SpecularStrength");
                float power = inspected.GetFloat("_SpecularPower");
                if (inspected.GetFloat("_StylizedSpecular") < 0.5f && inspected.GetFloat("_HairEnabled") < 0.5f)
                {
                    specular = EditorGUILayout.Slider("Highlight strength", specular, 0, 2);
                    power = EditorGUILayout.Slider("Highlight tightness", power, 4, 128);
                }
                float cel = EditorGUILayout.Slider("Cel shading strength", inspected.GetFloat("_CelStrength"),0,1);
                float simplify = EditorGUILayout.Slider("Texture simplification", inspected.GetFloat("_TextureSimplify"),0,1);
                float steps = EditorGUILayout.IntSlider("Color steps", Mathf.RoundToInt(inspected.GetFloat("_ColorSteps")),2,16);
                float saturation = EditorGUILayout.Slider("Color saturation", inspected.GetFloat("_Saturation"),0,2);
                bool alpha = EditorGUILayout.Toggle("Alpha clipping", inspected.GetFloat("_AlphaClip") > 0.5f);
                float cutoff = inspected.GetFloat("_Cutoff");
                if (alpha) cutoff = EditorGUILayout.Slider("Alpha cutoff", cutoff, 0, 1);
                var cull = (CullMode)EditorGUILayout.EnumPopup("Culling", (CullMode)(int)inspected.GetFloat("_Cull"));
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(inspected, "Edit Toon material");
                    inspected.SetFloat("_CelStrength",cel); inspected.SetFloat("_TextureSimplify",simplify);
                    inspected.SetFloat("_ColorSteps",steps); inspected.SetFloat("_Saturation",saturation);
                    inspected.SetFloat("_Style", style);
                    inspected.SetColor("_CoolColor", cool); inspected.SetColor("_WarmColor", warm);
                    inspected.SetColor("_DarkGrade", darkGrade);
                    inspected.SetColor("_LightGrade", lightGrade);
                    inspected.SetTexture("_BaseMap", texture);
                    inspected.SetColor("_BaseColor", tint);
                    inspected.SetFloat("_AmbientStrength", ambient); inspected.SetFloat("_SpecularStrength", specular);
                    inspected.SetFloat("_SpecularPower", power); inspected.SetFloat("_AlphaClip", alpha ? 1 : 0);
                    inspected.SetFloat("_Cutoff", cutoff); inspected.SetFloat("_Cull", (float)cull);
                    if (alpha) inspected.EnableKeyword("_ALPHATEST_ON"); else inspected.DisableKeyword("_ALPHATEST_ON");
                    inspected.renderQueue = (int)(alpha ? RenderQueue.AlphaTest : RenderQueue.Geometry);
                    inspected.SetOverrideTag("RenderType", alpha ? "TransparentCutout" : "Opaque");
                    EditorUtility.SetDirty(inspected); SceneView.RepaintAll();
                }
            }
            if (Section(ref paintPanel,"Shadow Mask")) DrawShadowMask(inspected);
            if (Section(ref normalsPanel,"Normal Editing")) DrawNormals(inspected);
            if (Section(ref shadows, "Shadows & Boundary"))
            {
                EditorGUI.BeginChangeCheck();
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
                float contact = EditorGUILayout.Slider(new GUIContent("Contact Shadow Receive",
                    "Enable Contact Shadow in Rendering. Zero prevents darkening on this material while preserving its cast shadow."),
                    inspected.GetFloat("_ContactReceive"),0,1);
                float rampEdge = inspected.GetFloat("_TerminatorRamp");
                if (inspected.GetFloat("_Style") < 0.5f && inspected.GetFloat("_RampStrength") > 0)
                    rampEdge = EditorGUILayout.Slider("Ramp boundary", rampEdge, 0, 1);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(inspected, "Edit Toon material");
                    inspected.SetColor("_ShadowTint",shadow);
                    inspected.SetFloat("_Threshold", threshold); inspected.SetFloat("_Softness", softness);
                    inspected.SetFloat("_BodyShading", bodyMode);
                    inspected.SetFloat("_BodySoftness", bodySoftness);
                    inspected.SetFloat("_TerminatorWidth", lineWidth);
                    inspected.SetColor("_TerminatorColor", lineColor);
                    inspected.SetFloat("_TerminatorOpacity", lineOpacity);
                    inspected.SetFloat("_TerminatorFeather", lineFeather);
                    inspected.SetFloat("_TerminatorRamp", rampEdge);
                    inspected.SetFloat("_ContactReceive",contact);
                    EditorUtility.SetDirty(inspected); SceneView.RepaintAll();
                }
            }
            if (shadows && inspected.GetFloat("_Style") < 0.5f) ToonRamp.Draw(inspected);
            if (Section(ref emissionPanel,"Emission")) DrawEmission(inspected);
            if (Section(ref specPanel,"Stylized Specular")) DrawSpecular(inspected);
            if (Section(ref skinPanel,"Skin Shading")) DrawSkin(inspected);
            if (Section(ref revealPanel,"Hair Transparency")) DrawReveal(inspected);
            if (Section(ref clothPanel,"Cloth Shading")) DrawCloth(inspected);
            if (Section(ref capPanel,"MatCap")) ToonMatCap.Draw(inspected);
            DrawHair(inspected);
            if (Section(ref rimPanel, "Rim Light"))
            {
                EditorGUI.BeginChangeCheck();
                float rim = EditorGUILayout.Slider("Rim strength", inspected.GetFloat("_RimStrength"),0,1);
                var rimColor = EditorGUILayout.ColorField("Rim color", inspected.GetColor("_RimColor"));
                float rimPower = EditorGUILayout.Slider("Rim tightness", inspected.GetFloat("_RimPower"),1,8);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(inspected, "Edit Toon material");
                    inspected.SetFloat("_RimStrength",rim); inspected.SetColor("_RimColor",rimColor); inspected.SetFloat("_RimPower",rimPower);
                    EditorUtility.SetDirty(inspected); SceneView.RepaintAll();
                }
            }
            if (Section(ref outlinePanel, "Outline"))
            {
                EditorGUI.BeginChangeCheck();
                float outline = EditorGUILayout.Slider("Outline width (pixels)", inspected.GetFloat("_OutlineWidth"),0,5);
                var outlineColor = EditorGUILayout.ColorField("Outline color", inspected.GetColor("_OutlineColor"));
                float influence = EditorGUILayout.Slider("Deformation influence",inspected.GetFloat("_DeformationInfluence"),0,1);
                float minimumWidth = EditorGUILayout.Slider("Minimum dynamic width",inspected.GetFloat("_OutlineMinWidth"),0,5);
                float maximumWidth = EditorGUILayout.Slider("Maximum dynamic width",inspected.GetFloat("_OutlineMaxWidth"),minimumWidth,5);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(inspected, "Edit Toon material");
                    inspected.SetFloat("_DeformationInfluence",influence);
                    inspected.SetFloat("_OutlineMinWidth",minimumWidth); inspected.SetFloat("_OutlineMaxWidth",maximumWidth);
                    inspected.SetFloat("_OutlineWidth",outline); inspected.SetColor("_OutlineColor",outlineColor);
                    EditorUtility.SetDirty(inspected); SceneView.RepaintAll();
                }
            }
        }
        void DrawMaterialPresets(List<Material> materials)
        {
            if (!Section(ref presets,"Material Presets & Batch Actions")) return;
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
            EnsureGeneratedFolder();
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
            ResetContext(); targetModel = root; Selection.activeGameObject = root; Apply();
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.Frame(new Bounds(Vector3.up, Vector3.one * 5),false);
            message = "Demo created in the current scene. Rotate Demo directional light to inspect bands and shadows. Existing scene lights also contribute.";
        }
        void DrawTarget()
        {
            EditorGUI.BeginChangeCheck();
            var next = (GameObject)EditorGUILayout.ObjectField("Target model",targetModel,typeof(GameObject),true);
            if (EditorGUI.EndChangeCheck()) { targetModel = next; ResetContext(); }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Use selected model")) { targetModel = Selection.activeGameObject; ResetContext(); }
            if (GUILayout.Button("Clear target")) { targetModel = null; ResetContext(); }
            EditorGUILayout.EndHorizontal();
            if (targetModel != null && EditorUtility.IsPersistent(targetModel))
            {
                EditorGUILayout.HelpBox("Model asset selected. Add a scene instance before applying styles. FBX, GLB and converted Blender models use the same workflow.",MessageType.Info);
                if (GUILayout.Button("Add target model to scene")) InstantiateTarget();
            }
            else if (!targetModel) EditorGUILayout.LabelField("Following current selection", EditorStyles.miniLabel);
        }
        void InstantiateTarget()
        {
            if (targetModel == null || !EditorUtility.IsPersistent(targetModel)) return;
            if (!PrefabUtility.IsPartOfPrefabAsset(targetModel))
            { message = "Choose an imported model or prefab asset. Check the Console if model import failed."; return; }
            var instance = PrefabUtility.InstantiatePrefab(targetModel) as GameObject;
            if (instance == null) { message = "Could not instantiate the model asset."; return; }
            Undo.RegisterCreatedObjectUndo(instance,"Add model to scene");
            targetModel = instance; ResetContext(); Selection.activeGameObject = instance;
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
