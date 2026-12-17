using UnityEditor;
using UnityEngine;

namespace VRL.Stylized
{
    public sealed class ToonRamp : ScriptableObject
    {
        [SerializeField, HideInInspector] Gradient gradient = new Gradient();
        [SerializeField, HideInInspector] Texture2D texture;

        void Bake()
        {
            var pixels = new Color32[texture.width];
            for (int i = 0; i < pixels.Length; ++i)
                pixels[i] = gradient.Evaluate(i / (pixels.Length - 1f));
            texture.SetPixels32(pixels);
            texture.filterMode = gradient.mode == GradientMode.Fixed ? FilterMode.Point : FilterMode.Bilinear;
            texture.Apply(false);
            EditorUtility.SetDirty(texture);
            EditorUtility.SetDirty(this);
            SceneView.RepaintAll();
        }

        static Texture2D CreateRamp(string path)
        {
            var ramp = CreateInstance<ToonRamp>();
            ramp.gradient.SetKeys(new[] {
                new GradientColorKey(new Color(0.36f, 0.31f, 0.56f), 0),
                new GradientColorKey(new Color(0.58f, 0.45f, 0.63f), 0.52f),
                new GradientColorKey(new Color(1, 0.88f, 0.72f), 0.56f),
                new GradientColorKey(Color.white, 1)
            }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            ramp.texture = new Texture2D(256, 1, TextureFormat.RGBA32, false, false)
            {
                name = System.IO.Path.GetFileNameWithoutExtension(path) + " LUT",
                wrapMode = TextureWrapMode.Clamp
            };
            AssetDatabase.CreateAsset(ramp, path);
            AssetDatabase.AddObjectToAsset(ramp.texture, ramp);
            ramp.Bake();
            AssetDatabase.SaveAssetIfDirty(ramp);
            return ramp.texture;
        }

        internal static void Draw(Material material)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Toon light ramp", EditorStyles.boldLabel);
            var current = material.GetTexture("_RampMap") as Texture2D;
            var map = (Texture2D)EditorGUILayout.ObjectField("Ramp texture", current, typeof(Texture2D), false);
            if (GUILayout.Button("Create and assign new ramp"))
            {
                string path = EditorUtility.SaveFilePanelInProject("Create light ramp", "ToonRamp", "asset", "Save an editable gradient");
                if (!string.IsNullOrEmpty(path))
                    map = CreateRamp(AssetDatabase.GenerateUniqueAssetPath(path));
            }

            float previous = material.GetFloat("_RampStrength");
            float strength = map == current ? previous : (map ? 1f : 0f);
            if (map) strength = EditorGUILayout.Slider("Ramp strength", strength, 0, 1);
            if (map != current || strength != previous)
            {
                Undo.RecordObject(material, "Assign Toon ramp");
                material.SetTexture("_RampMap", map);
                material.SetFloat("_RampStrength", strength);
                EditorUtility.SetDirty(material);
                SceneView.RepaintAll();
            }
            if (!map) return;
            var ramp = AssetDatabase.LoadAssetAtPath<ToonRamp>(AssetDatabase.GetAssetPath(map));
            if (!ramp || ramp.texture != map)
            {
                if (map.wrapModeU != TextureWrapMode.Clamp)
                    EditorGUILayout.HelpBox("Use Clamp on the horizontal axis to avoid a seam.", MessageType.Warning);
                return;
            }

            EditorGUILayout.HelpBox("Shadow on the left, light on the right. Editing updates every material sharing this ramp.", MessageType.Info);
            using (var data = new SerializedObject(ramp))
            {
                var property = data.FindProperty("gradient");
                EditorGUILayout.PropertyField(property, new GUIContent("Gradient"));
                if (data.ApplyModifiedProperties())
                {
                    Undo.RegisterCompleteObjectUndo(map, "Bake Toon ramp");
                    ramp.Bake();
                }
            }
        }
    }
}
