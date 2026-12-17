using UnityEditor;
using UnityEngine;

namespace VRL.Stylized
{
    internal static class ToonMatCap
    {
        internal enum Sample { Pearl, Steel, Satin }
        enum Blend { Add, Multiply, Replace }

        internal static Texture2D Generate(Sample sample)
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            {
                name = "MatCap " + sample,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            var light = new Vector3(-0.38f, 0.52f, 0.76f).normalized;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) * 2 / size - 1;
                float v = (y + 0.5f) * 2 / size - 1;
                var n = new Vector3(u, v, Mathf.Sqrt(Mathf.Max(0, 1-u*u-v*v))).normalized;
                float key = Mathf.Clamp01(Vector3.Dot(n, light));
                float edge = Mathf.Pow(1 - n.z, 3);
                Color color;
                if (sample == Sample.Steel)
                {
                    float horizon = 2 * n.y * n.z;
                    float sky = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-0.08f, 0.04f, horizon));
                    color = Color.Lerp(new Color(0.045f,0.035f,0.04f), new Color(0.55f,0.72f,0.95f), sky)
                        * (1 - 0.86f * Mathf.Abs(horizon)) + Color.white * (Mathf.Pow(key, 65) + edge * 0.5f);
                }
                else if (sample == Sample.Satin)
                {
                    float stripe = n.y - 0.32f + n.x * n.x * 0.28f;
                    color = new Color(1,0.72f,0.49f) * Mathf.Exp(-85 * stripe * stripe) * n.z
                        + new Color(0.41f,0.19f,0.18f) * Mathf.Pow(key, 6);
                }
                else
                {
                    color = Color.Lerp(new Color(0.13f,0.09f,0.21f), new Color(0.92f,0.71f,0.62f), key)
                        + new Color(0.35f,0.72f,0.86f) * edge + Color.white * Mathf.Pow(key, 32);
                }
                color.a = 1;
                pixels[y * size + x] = color;
            }
            texture.SetPixels32(pixels);
            texture.Apply(true);
            return texture;
        }

        static Texture2D GetSample(Sample sample)
        {
            const string folder = "Assets/VRLStylized/Generated";
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets/VRLStylized", "Generated");
            string path = folder + "/MatCap" + sample + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing) return existing;
            var texture = Generate(sample);
            AssetDatabase.CreateAsset(texture, AssetDatabase.GenerateUniqueAssetPath(path));
            return texture;
        }

        internal static void Draw(Material material)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("MatCap", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            bool enabled = EditorGUILayout.Toggle("Enable MatCap", material.GetFloat("_MatCapEnabled") > 0.5f);
            var old = material.GetTexture("_MatCapMap");
            var map = (Texture2D)EditorGUILayout.ObjectField("MatCap texture", old, typeof(Texture2D), false);
            bool picked = false;
            using (new EditorGUILayout.HorizontalScope())
            {
                foreach (Sample sample in System.Enum.GetValues(typeof(Sample)))
                    if (GUILayout.Button(sample.ToString()))
                    {
                        map = GetSample(sample);
                        picked = true;
                    }
            }
            if (picked || map != old) enabled = map != null;
            if (!map) EditorGUILayout.HelpBox("Choose a sample above or assign a texture to enable MatCap.", MessageType.Info);
            var blend = (Blend)EditorGUILayout.EnumPopup("Blend mode", (Blend)Mathf.RoundToInt(material.GetFloat("_MatCapBlend")));
            float intensity = EditorGUILayout.Slider("Intensity", material.GetFloat("_MatCapIntensity"), 0, 1);
            var tint = EditorGUILayout.ColorField("Tint", material.GetColor("_MatCapTint"));
            float rotation = EditorGUILayout.Slider("Rotation (degrees)", material.GetFloat("_MatCapRotation"), -180, 180);
            var mask = (Texture2D)EditorGUILayout.ObjectField("Mask (red channel)", material.GetTexture("_MatCapMask"), typeof(Texture2D), false);
            if (!EditorGUI.EndChangeCheck() && !picked) return;
            Undo.RecordObject(material, "Edit MatCap");
            material.SetFloat("_MatCapEnabled", enabled && map ? 1 : 0);
            material.SetTexture("_MatCapMap", map);
            material.SetTexture("_MatCapMask", mask);
            material.SetFloat("_MatCapBlend", (int)blend);
            material.SetFloat("_MatCapIntensity", intensity);
            material.SetColor("_MatCapTint", tint);
            material.SetFloat("_MatCapRotation", rotation);
            EditorUtility.SetDirty(material);
            SceneView.RepaintAll();
        }
    }
}
