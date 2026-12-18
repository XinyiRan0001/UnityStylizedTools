using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace VRL.Stylized
{
    public static class OutlineSetup
    {
        [InitializeOnLoadMethod]
        static void MigrateLegacy()
        {
            EditorApplication.delayCall += () =>
            {
                var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                if (pipeline == null || EditorApplication.isPlayingOrWillChangePlaymode) return;
                var list = new SerializedObject(pipeline).FindProperty("m_RendererDataList");
                if (list == null) return;
                for (int i=0; i<list.arraySize; ++i)
                {
                    var renderer = list.GetArrayElementAtIndex(i).objectReferenceValue as UniversalRendererData;
                    if (renderer != null && renderer.rendererFeatures.Exists(f => f is RenderObjects && f.name == "VRL Outline" && f.isActive))
                    { Debug.Log(Install()); break; }
                }
            };
        }
        public static void DrawInnerSettings(int filter=0)
        {
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (!pipeline) return;
            using var settings = new SerializedObject(pipeline);
            var list = settings.FindProperty("m_RendererDataList");
            if (list == null) return;
            for (int i = 0; i < list.arraySize; i++)
            {
                var renderer = list.GetArrayElementAtIndex(i).objectReferenceValue as UniversalRendererData;
                if (!renderer) continue;
                var feature = renderer.rendererFeatures.Find(f => f is StylizedOutlineFeature && f.isActive);
                if (!feature) continue;
                using var data = new SerializedObject(feature);
                if (filter==0 || filter==1)
                {
                    var reveal = data.FindProperty("hairTransparency");
                    EditorGUILayout.PropertyField(reveal,new GUIContent("Hair Transparency · " + renderer.name));
                    if (reveal.boolValue)
                        EditorGUILayout.HelpBox("In Material > Hair Transparency assign Bangs to the hair and Feature to the brow. Use Final for Inner Outline debug view.",MessageType.Info);
                }
                if (filter==0 || filter==2)
                {
                    var contact = data.FindProperty("contactShadows");
                    EditorGUILayout.PropertyField(contact,new GUIContent("Contact Shadow · " + renderer.name));
                    if (contact.boolValue)
                    {
                        using (new EditorGUI.IndentLevelScope())
                        {
                            EditorGUILayout.HelpBox("Rotate the main Directional Light to a side angle. Look under a collar or between overlapping Toon meshes. Only visible Toon surfaces participate.",MessageType.Info);
                            EditorGUILayout.PropertyField(data.FindProperty("contactTint"),new GUIContent("Shadow Tint","White leaves the original color unchanged."));
                            EditorGUILayout.PropertyField(data.FindProperty("contactStrength"),new GUIContent("Strength"));
                            EditorGUILayout.PropertyField(data.FindProperty("contactLength"),new GUIContent("Ray Length","Maximum distance toward the light in world units."));
                            EditorGUILayout.PropertyField(data.FindProperty("contactThickness"),new GUIContent("Depth Range","Maximum separation in world units. Lower to reject distant surfaces."));
                            EditorGUILayout.PropertyField(data.FindProperty("contactBias"),new GUIContent("Depth Bias","Increase to remove self-shadowing on smooth surfaces."));
                            EditorGUILayout.PropertyField(data.FindProperty("contactSoftness"),new GUIContent("Softness","Fades the shadow toward the end of the ray."));
                            EditorGUILayout.PropertyField(data.FindProperty("protectFace"),new GUIContent("Protect Face & Sockets","Excludes the active Face SDF and filled eye socket regions from receiving shadows."));
                            EditorGUILayout.HelpBox("Scale Ray Length and Depth Range with the model. Reduce Material > Shadows & Boundary > Contact Shadow Receive for individual materials.",MessageType.None);
                            if (data.FindProperty("contactBias").floatValue >= data.FindProperty("contactThickness").floatValue)
                                EditorGUILayout.HelpBox("Depth Bias must be smaller than Depth Range.",MessageType.Warning);
                            if (data.FindProperty("innerOutline").boolValue && data.FindProperty("debugView").enumValueIndex != 0)
                                EditorGUILayout.HelpBox("Set Inner Outline > Debug View to Final.",MessageType.Warning);
                        }
                    }
                }
                if (filter==0 || filter==3)
                {
                    DrawGrading(data,renderer.name);
                }
                if (filter==0 || filter==4)
                {
                    var bloom = data.FindProperty("stylizedBloom");
                    EditorGUILayout.PropertyField(bloom,new GUIContent("Stylized Bloom · " + renderer.name));
                    if (bloom.boolValue)
                    {
                        using (new EditorGUI.IndentLevelScope())
                        {
                            var only = data.FindProperty("emissionOnly");
                            EditorGUILayout.PropertyField(only,new GUIContent("Emission Only"));
                            EditorGUILayout.HelpBox(only.boolValue
                                ? "Enable Emission on a Toon material first. Only visible emission feeds the glow. Set Threshold to 0 to test dim colors."
                                : "All bright pixels before transparents can glow, including white clothes, sky and highlights. Bloom Contribution only affects Emission Only mode.",MessageType.Info);
                            EditorGUILayout.PropertyField(data.FindProperty("bloomThreshold"),new GUIContent("Threshold"));
                            EditorGUILayout.PropertyField(data.FindProperty("bloomIntensity"),new GUIContent("Intensity"));
                            EditorGUILayout.PropertyField(data.FindProperty("bloomRadius"),new GUIContent("Radius (render px)"));
                            EditorGUILayout.PropertyField(data.FindProperty("bloomSoftness"),new GUIContent("Softness","Softens the brightness threshold."));
                            EditorGUILayout.PropertyField(data.FindProperty("bloomTint"),new GUIContent("Bloom Tint"));
                            if (data.FindProperty("innerOutline").boolValue && data.FindProperty("debugView").enumValueIndex != 0)
                                EditorGUILayout.HelpBox("Set Inner Outline > Debug View to Final to see bloom.",MessageType.Warning);
                        }
                    }
                }
                if (filter==0 || filter==5)
                {
                    var rim = data.FindProperty("screenRim");
                    EditorGUILayout.PropertyField(rim, new GUIContent("Screen Space Rim Light · " + renderer.name));
                    if (rim.boolValue)
                    {
                        using (new EditorGUI.IndentLevelScope())
                        {
                            EditorGUILayout.HelpBox("Applies to visible Toon surfaces on this renderer. Start at 3 px. Set material Rim strength to zero to preview this effect alone.",MessageType.Info);
                            var direction = data.FindProperty("rimDirection");
                            EditorGUILayout.PropertyField(direction, new GUIContent("Direction"));
                            if (direction.enumValueIndex == (int)StylizedOutlineFeature.RimDirection.Manual)
                                EditorGUILayout.Slider(data.FindProperty("rimAngle"),-180,180,new GUIContent("Angle (degrees)","0 lights the right edge. 90 lights the top."));
                            else if (direction.enumValueIndex == (int)StylizedOutlineFeature.RimDirection.MainLight)
                                EditorGUILayout.HelpBox("Rotate the main directional light. Front or back lighting spreads the rim around the silhouette. Use Manual for a fixed screen angle.",MessageType.None);
                            EditorGUILayout.PropertyField(data.FindProperty("screenRimColor"),new GUIContent("Rim Color (HDR)"));
                            EditorGUILayout.PropertyField(data.FindProperty("screenRimIntensity"),new GUIContent("Intensity"));
                            EditorGUILayout.PropertyField(data.FindProperty("screenRimWidth"),new GUIContent("Width (render px)"));
                            EditorGUILayout.PropertyField(data.FindProperty("screenRimSoftness"),new GUIContent("Softness"));
                            EditorGUILayout.PropertyField(data.FindProperty("rimDepthThreshold"),new GUIContent("Depth Threshold","Minimum relative depth gap. Raise this to suppress shallow edges."));
                            EditorGUILayout.PropertyField(data.FindProperty("silhouetteOnly"),new GUIContent("Silhouette Only","Turn off to include depth breaks between overlapping Toon surfaces."));
                            if (data.FindProperty("innerOutline").boolValue && data.FindProperty("debugView").enumValueIndex != 0)
                                EditorGUILayout.HelpBox("Set Inner Outline > Debug View to Final to see the rim.",MessageType.Warning);
                        }
                    }
                }
                if (filter==0 || filter==6)
                {
                    var enabled = data.FindProperty("innerOutline");
                    EditorGUILayout.PropertyField(enabled, new GUIContent("Inner outline · " + renderer.name));
                    if (enabled.boolValue)
                    {
                        using (new EditorGUI.IndentLevelScope())
                        {
                            EditorGUILayout.PropertyField(data.FindProperty("depthSensitivity"));
                            EditorGUILayout.PropertyField(data.FindProperty("normalSensitivity"));
                            EditorGUILayout.PropertyField(data.FindProperty("innerWidth"), new GUIContent("Radius (pixels)"));
                            var smooth = data.FindProperty("smoothNormalOutline");
                            EditorGUILayout.PropertyField(smooth,new GUIContent("Smooth Normal Outline"));
                            if (smooth.boolValue)
                            {
                                using (new EditorGUI.IndentLevelScope())
                                {
                                    EditorGUILayout.HelpBox("Softens false lines at split normals. Compare in Debug View > Normal Edges, then return to Final. Outer silhouettes and shading stay unchanged.",MessageType.Info);
                                    EditorGUILayout.PropertyField(data.FindProperty("normalSmoothing"),new GUIContent("Strength"));
                                    EditorGUILayout.PropertyField(data.FindProperty("smoothingRadius"),new GUIContent("Smooth Radius (px)","Start with 3. Use a larger radius for wider inner lines."));
                                    EditorGUILayout.PropertyField(data.FindProperty("smoothingAngle"),new GUIContent("Max Angle (degrees)","Lower to preserve sharp folds. Raise to smooth larger normal splits."));
                                    EditorGUILayout.PropertyField(data.FindProperty("smoothingDepth"),new GUIContent("Depth Limit","Relative to camera distance. Lower to separate overlapping surfaces."));
                                    if (data.FindProperty("normalSensitivity").floatValue <= 0)
                                        EditorGUILayout.HelpBox("Raise Normal Sensitivity to see normal edges.", MessageType.Warning);
                                    if (data.FindProperty("debugView").enumValueIndex == (int)StylizedOutlineFeature.EdgeView.DepthEdges)
                                        EditorGUILayout.HelpBox("Depth Edges bypasses smoothing. Choose Normal Edges or Final.",MessageType.Warning);
                                }
                            }
                            EditorGUILayout.PropertyField(data.FindProperty("innerColor"));
                            EditorGUILayout.PropertyField(data.FindProperty("innerOpacity"));
                            EditorGUILayout.PropertyField(data.FindProperty("debugView"));
                        }
                    }
                }
                if (data.ApplyModifiedProperties()) SceneView.RepaintAll();
            }
        }

        static void DrawGrading(SerializedObject data, string renderer)
        {
            var enabled = data.FindProperty("colorGrading");
            EditorGUILayout.PropertyField(enabled,new GUIContent("Stylized Color Grading · " + renderer));
            if (!enabled.boolValue) return;
            using (new EditorGUI.IndentLevelScope())
            {
                var only = data.FindProperty("characterOnly");
                EditorGUILayout.PropertyField(only,new GUIContent("Character Only"));
                if (only.boolValue)
                {
                    EditorGUILayout.PropertyField(data.FindProperty("characterLayers"),new GUIContent("Character Layers"));
                    EditorGUILayout.HelpBox("Grades visible VRL Toon surfaces on these layers. Assign a separate layer to your character and its children to isolate it. The model picker does not limit this effect.",MessageType.Info);
                    if (data.FindProperty("characterLayers").intValue == 0)
                        EditorGUILayout.HelpBox("Select at least one character layer.",MessageType.Warning);
                }
                else EditorGUILayout.HelpBox("Grades the opaque scene, sky and bloom before transparent objects and UI.",MessageType.Info);
                if (data.FindProperty("innerOutline").boolValue && data.FindProperty("debugView").enumValueIndex != 0)
                    EditorGUILayout.HelpBox("Set Inner Outline > Debug View to Final to see grading.",MessageType.Warning);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Neutral")) Grade(data,0,0,0,0,0,0,0xffffff,0xffffff,0xffffff);
                    if (GUILayout.Button("Anime")) Grade(data,0.16f,0.12f,0.24f,0.02f,0.04f,0,0xdadfff,0xfff7f5,0xfffdf4);
                    if (GUILayout.Button("Pastel")) Grade(data,0.32f,-0.3f,-0.18f,0.05f,0.08f,0.1f,0xede3ff,0xffeff3,0xfffaf5);
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Sunset")) Grade(data,0.25f,0.08f,0.15f,0.5f,0.15f,0.15f,0xa08add,0xffbe99,0xffda99);
                    if (GUILayout.Button("Night")) Grade(data,-0.85f,-0.06f,-0.1f,-0.55f,0.12f,0,0x697acc,0x9cafff,0xc3e7ff);
                    if (GUILayout.Button("Cinematic")) Grade(data,0.12f,0.22f,-0.16f,0.03f,0,0.08f,0x80bdcc,0xffeee0,0xffd39c);
                }
                EditorGUILayout.PropertyField(data.FindProperty("gradeStrength"),new GUIContent("Strength"));
                EditorGUILayout.PropertyField(data.FindProperty("exposure"),new GUIContent("Exposure (EV)"));
                EditorGUILayout.PropertyField(data.FindProperty("contrast"));
                EditorGUILayout.PropertyField(data.FindProperty("saturation"));
                EditorGUILayout.PropertyField(data.FindProperty("temperature"),new GUIContent("Temperature","Blue to warm amber"));
                EditorGUILayout.PropertyField(data.FindProperty("tint"),new GUIContent("Tint","Green to magenta"));
                EditorGUILayout.PropertyField(data.FindProperty("shadowColor"));
                EditorGUILayout.PropertyField(data.FindProperty("midtoneColor"));
                EditorGUILayout.PropertyField(data.FindProperty("highlightColor"));
                EditorGUILayout.PropertyField(data.FindProperty("colorBalance"),new GUIContent("Color Balance","Positive values extend shadow colors into brighter tones."));
                EditorGUILayout.HelpBox("Try Night to check the mask. Reduce Strength to blend with the original. Neutral resets the look and keeps the layer selection.",MessageType.None);
            }
        }

        static void Grade(SerializedObject data,float ev,float contrast,float saturation,float warmth,float tint,
            float balance,int shadows,int mids,int highlights)
        {
            Color Swatch(int rgb)
            {
                Color c = new Color32((byte)(rgb >> 16),(byte)(rgb >> 8),(byte)rgb,255);
                return QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;
            }
            data.FindProperty("gradeStrength").floatValue = 1;
            data.FindProperty("exposure").floatValue = ev;
            data.FindProperty("contrast").floatValue = contrast;
            data.FindProperty("saturation").floatValue = saturation;
            data.FindProperty("temperature").floatValue = warmth;
            data.FindProperty("tint").floatValue = tint;
            data.FindProperty("colorBalance").floatValue = balance;
            data.FindProperty("shadowColor").colorValue = Swatch(shadows);
            data.FindProperty("midtoneColor").colorValue = Swatch(mids);
            data.FindProperty("highlightColor").colorValue = Swatch(highlights);
        }

        public static string Install()
        {
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline == null) return "Select a URP pipeline in Graphics/Quality settings first.";
            var settings = new SerializedObject(pipeline);
            var list = settings.FindProperty("m_RendererDataList");
            if (list == null) return "URP renderer list was not found.";
            int count = 0;
            for (int i=0; i<list.arraySize; ++i)
            {
                var renderer = list.GetArrayElementAtIndex(i).objectReferenceValue as UniversalRendererData;
                if (renderer == null) continue;
                foreach (var old in renderer.rendererFeatures)
                    if (old is RenderObjects && old.name == "VRL Outline")
                    { Undo.RecordObject(old,"Migrate VRL outline"); old.SetActive(false); EditorUtility.SetDirty(old); }
                var existing = renderer.rendererFeatures.Find(f => f is StylizedOutlineFeature);
                if (existing != null)
                { existing.SetActive(true); EditorUtility.SetDirty(existing); renderer.SetDirty(); continue; }
                var feature = ScriptableObject.CreateInstance<StylizedOutlineFeature>();
                feature.name = "VRL Screen Outline";
                feature.compositeShader = Shader.Find("Hidden/VRL/OutlineComposite");
                Undo.RegisterCreatedObjectUndo(feature,"Enable VRL outline");
                Undo.RecordObject(renderer,"Enable VRL outline");
                AssetDatabase.AddObjectToAsset(feature,renderer);
                renderer.rendererFeatures.Add(feature);
                feature.Create(); renderer.SetDirty(); EditorUtility.SetDirty(renderer);
                ++count;
            }
            AssetDatabase.SaveAssets(); SceneView.RepaintAll();
            return $"VRL rendering enabled on the active pipeline. Added {count} new renderer features.";
        }
    }
}
