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
        public static void DrawInnerSettings()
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
                var enabled = data.FindProperty("innerOutline");
                EditorGUILayout.PropertyField(enabled, new GUIContent("Inner outline · " + renderer.name));
                if (enabled.boolValue)
                {
                    using (new EditorGUI.IndentLevelScope())
                    {
                        EditorGUILayout.PropertyField(data.FindProperty("depthSensitivity"));
                        EditorGUILayout.PropertyField(data.FindProperty("normalSensitivity"));
                        EditorGUILayout.PropertyField(data.FindProperty("innerWidth"), new GUIContent("Radius (pixels)"));
                        EditorGUILayout.PropertyField(data.FindProperty("innerColor"));
                        EditorGUILayout.PropertyField(data.FindProperty("innerOpacity"));
                        EditorGUILayout.PropertyField(data.FindProperty("debugView"));
                    }
                }
                if (data.ApplyModifiedProperties()) SceneView.RepaintAll();
            }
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
            return $"Screen outline enabled; added to {count} renderer assets. Legacy hull disabled. Set Outline width above zero.";
        }
    }
}
