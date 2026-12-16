using System;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace VRL.Stylized
{
    public static class StylizedValidation
    {
        [MenuItem("Tools/VRL/Validate Toon shader")]
        public static void Run()
        {
            var shader = Shader.Find("VRL/Stylized Toon");
            if (shader == null) throw new Exception("Toon shader missing");
            var source = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            Material converted = null;
            try
            {
                source.SetColor("_BaseColor", new Color(0.2f,0.4f,0.6f,1));
                source.SetTexture("_BaseMap", Texture2D.whiteTexture);
                source.SetTextureScale("_BaseMap", new Vector2(2,3));
                source.SetTextureOffset("_BaseMap", new Vector2(0.1f,0.2f));
                source.EnableKeyword("_ALPHATEST_ON"); source.SetFloat("_Cutoff",0.35f);
                converted = StylizedModelWindow.Convert(source, shader);
                var preset = ScriptableObject.CreateInstance<StylizedPreset>();
                var target = new Material(shader);
                try
                {
                    converted.SetFloat("_Style",1);
                    converted.SetColor("_CoolColor",Color.blue);
                    preset.Capture(converted);
                    target.SetTexture("_BaseMap",Texture2D.blackTexture);
                    target.SetColor("_BaseColor",Color.red);
                    target.SetFloat("_Cutoff",0.73f);
                    preset.ApplyTo(target);
                    if (target.GetFloat("_Style") != 1 || target.GetColor("_CoolColor") != Color.blue ||
                        target.GetTexture("_BaseMap") != Texture2D.blackTexture || target.GetColor("_BaseColor") != Color.red ||
                        Mathf.Abs(target.GetFloat("_Cutoff")-0.73f)>0.0001f)
                        throw new Exception("Preset lost style or overwrote model-specific properties");
                }
                finally { UnityEngine.Object.DestroyImmediate(preset); UnityEngine.Object.DestroyImmediate(target); }
                if (converted.GetColor("_BaseColor") != source.GetColor("_BaseColor") ||
                    converted.GetTexture("_BaseMap") != Texture2D.whiteTexture ||
                    converted.GetTextureScale("_BaseMap") != new Vector2(2,3) ||
                    converted.GetTextureOffset("_BaseMap") != new Vector2(0.1f,0.2f) ||
                    !converted.IsKeywordEnabled("_ALPHATEST_ON") ||
                    Mathf.Abs(converted.GetFloat("_Cutoff")-0.35f)>0.0001f)
                    throw new Exception("Material conversion lost source properties");
                foreach (var keywords in new[] {
                    new string[0],
                    new[] { "_ALPHATEST_ON", "_MAIN_LIGHT_SHADOWS_CASCADE", "_SHADOWS_SOFT", "_ADDITIONAL_LIGHTS", "_ADDITIONAL_LIGHT_SHADOWS" },
                    new[] { "_CLUSTER_LIGHT_LOOP", "_ADDITIONAL_LIGHTS", "_MAIN_LIGHT_SHADOWS" }
                })
                {
                    converted.shaderKeywords = keywords;
                    for (int pass=0; pass<converted.passCount; ++pass) ShaderUtil.CompilePass(converted,pass,true);
                }
                foreach (var diagnostic in ShaderUtil.GetShaderMessages(shader))
                    if (diagnostic.severity == ShaderCompilerMessageSeverity.Error) throw new Exception(diagnostic.message);
                Debug.Log("VRL_TOON_VALIDATION_PASSED: base texture/color/UV/alpha conversion and forward, shadow, depth shader variants");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(converted);
                UnityEngine.Object.DestroyImmediate(source);
            }
        }
    }
}
