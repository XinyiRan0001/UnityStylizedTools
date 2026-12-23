using System;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace VRL.Stylized
{
    public static class StylizedValidation
    {
        static void ValidateRegions()
        {
            var mesh = new Mesh();
            try
            {
                mesh.vertices = new[]{Vector3.zero,Vector3.right,Vector3.up,Vector3.right,Vector3.up,Vector3.one};
                mesh.uv = new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.right,Vector2.up,Vector2.one};
                mesh.triangles = new[]{0,1,2,3,4,5};
                var g = new UVRegionGeometry();
                var slots = new System.Collections.Generic.List<int>{0};
                g.Add(mesh,slots,new Vector2(-.5f,.5f),new Vector2(1.5f,0));
                var r = new Rect(.125f,.125f,.25f,.25f);
                if (g.islands.Count!=1 || g.Count(r,out int faces)!=1 || faces!=2 ||
                    g.Hits(Vector2.one*.2f).Count!=1 || g.Hits(Vector2.one*.75f).Count!=0)
                    throw new Exception("UV island or repeat mismatch");
                g.Add(mesh,slots,Vector2.one,Vector2.zero);
                if (g.Hits(Vector2.one*.2f).Count!=2) throw new Exception("UV overlap missed");
                foreach (bool eye in new[]{false,true})
                    if (UVRegionPicker.Decode(UVRegionPicker.Encode(r,eye),eye)!=r)
                        throw new Exception("Region round trip failed");
            }
            finally { UnityEngine.Object.DestroyImmediate(mesh); }
        }

        [MenuItem("Tools/VRL/Validate Toon shader")]
        public static void Run()
        {
            ValidateRegions();
            var shader = Shader.Find("VRL/Stylized Toon");
            if (shader == null) throw new Exception("Toon shader missing");
            var character = new GameObject("Bangs source test", typeof(Animator));
            try
            {
                var face = new GameObject("Face", typeof(SkinnedMeshRenderer));
                face.transform.SetParent(character.transform);
                var frame = face.AddComponent<FaceFrame>();
                frame.head = face.transform;
                var marker = new GameObject("Joint_42");
                marker.transform.SetParent(character.transform);
                var rigid = new GameObject("Rigid",typeof(MeshFilter),typeof(MeshRenderer));
                rigid.transform.SetParent(character.transform);
                var other = new GameObject("Other",typeof(MeshRenderer));
                var testMaterial = new Material(shader);
                try
                {
                    var sources = BangsShadowEditor.CharacterMeshes(frame);
                    if (!sources.Contains(rigid.GetComponent<Renderer>()) || sources.Contains(other.GetComponent<Renderer>()))
                        throw new Exception("Static bangs source scope failed");
                    var renderer = face.GetComponent<Renderer>();
                    renderer.sharedMaterial = testMaterial;
                    FaceSdfEditor.SetFrame(renderer,testMaterial,marker.transform,Vector3.left,Vector3.right,Vector3.up);
                    if (frame.head != marker.transform || frame.forward != Vector3.forward ||
                        !Mathf.Approximately(frame.width,5.3f) || frame.center != Vector3.zero)
                        throw new Exception("Nonstandard head anchor calibration failed");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(other);
                    UnityEngine.Object.DestroyImmediate(testMaterial);
                }
                var fringe = new GameObject("Fringe", typeof(SkinnedMeshRenderer));
                fringe.transform.SetParent(character.transform);
                if (!BangsShadowEditor.CharacterMeshes(frame).Contains(fringe.GetComponent<Renderer>()))
                    throw new Exception("Selecting the face missed the sibling bangs mesh");
            }
            finally { UnityEngine.Object.DestroyImmediate(character); }
            var bangs = new byte[512*512];
            BangsShadowEditor.Raster(bangs,new Vector3(0,0,1),new Vector3(10,0,1),new Vector3(0,10,-1));
            if (bangs[513] != 255 || bangs[7*512+1] != 0 || bangs[9*512+9] != 0)
                throw new Exception("Bangs mask failed front-plane clipping");
            var sdf = FaceSdfEditor.Generate(AnimationCurve.Linear(0,0.5f,1,0.5f));
            try
            {
                if (sdf.isDataSRGB || sdf.GetPixel(0,128).r > 0.01f ||
                    Mathf.Abs(sdf.GetPixel(128,128).r - 0.5f) > 0.01f || sdf.GetPixel(255,128).r < 0.99f)
                    throw new Exception("Face SDF encoding mismatch");
            }
            finally { UnityEngine.Object.DestroyImmediate(sdf); }
            var composite = Shader.Find("Hidden/VRL/OutlineComposite");
            if (!composite) throw new Exception("Outline composite missing");
            var outline = new Material(composite);
            try
            {
                if (outline.FindPass("SmoothNormalsHorizontal") != 12 || outline.FindPass("SmoothNormalsVertical") != 13)
                    throw new Exception("Smooth normal pass order mismatch");
                if (outline.FindPass("FocusHorizontal") != 10 || outline.FindPass("FocusVertical") != 11)
                    throw new Exception("Depth of field pass order mismatch");
                if (outline.FindPass("ContactShadow") != 9)
                    throw new Exception("Contact shadow pass order mismatch");
                if (outline.FindPass("GradeCopy") != 7 || outline.FindPass("StylizedGrade") != 8)
                    throw new Exception("Color grading pass order mismatch");
                if (outline.FindPass("BloomExtract") != 3 || outline.FindPass("BloomHorizontal") != 4 ||
                    outline.FindPass("BloomVertical") != 5 || outline.FindPass("BloomAdd") != 6)
                    throw new Exception("Bloom pass order mismatch");
                if (outline.FindPass("InnerEdges") != 1) throw new Exception("Inner edge pass missing");
                if (outline.FindPass("ScreenSpaceRim") != 2) throw new Exception("Screen rim pass missing");
                for (int pass = 0; pass < outline.passCount; pass++) ShaderUtil.CompilePass(outline, pass, true);
                foreach (var diagnostic in ShaderUtil.GetShaderMessages(composite))
                    if (diagnostic.severity == ShaderCompilerMessageSeverity.Error) throw new Exception(diagnostic.message);
            }
            finally { UnityEngine.Object.DestroyImmediate(outline); }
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
                    if (converted.GetFloat("_FaceEnabled") != 0) throw new Exception("Face SDF should default to off");
                    if (converted.GetFloat("_FringeEnabled") != 0) throw new Exception("Bangs shadow should default to off");
                    if (converted.GetFloat("_RampStrength") != 0) throw new Exception("Ramp should default to off");
                    converted.SetTexture("_RampMap", Texture2D.grayTexture);
                    converted.SetFloat("_RampStrength", 0.75f);
                    converted.SetFloat("_Style",1);
                    converted.SetColor("_CoolColor",Color.blue);
                    if (converted.GetFloat("_MatCapEnabled") != 0) throw new Exception("MatCap should default to off");
                    foreach (ToonMatCap.Sample sample in Enum.GetValues(typeof(ToonMatCap.Sample)))
                    {
                        var cap = ToonMatCap.Generate(sample);
                        try
                        {
                            if (cap.GetPixel(128,128) == cap.GetPixel(128,32))
                                throw new Exception("Flat MatCap sample: " + sample);
                        }
                        finally { UnityEngine.Object.DestroyImmediate(cap); }
                    }
                    converted.SetTexture("_MatCapMap", Texture2D.whiteTexture);
                    converted.SetFloat("_MatCapEnabled", 1);
                    converted.SetFloat("_MatCapBlend", 2);
                    converted.SetFloat("_MatCapRotation", 45);
                    converted.SetFloat("_MatCapIntensity", 0.25f);
                    converted.SetColor("_MatCapTint", Color.green);
                    target.SetTexture("_MatCapMask", Texture2D.blackTexture);
                    if (converted.GetFloat("_TerminatorWidth") != 0) throw new Exception("Boundary should default to off");
                    converted.SetFloat("_TerminatorWidth", 2.5f);
                    converted.SetColor("_TerminatorColor", Color.red);
                    if (converted.GetFloat("_HairEnabled") != 0) throw new Exception("Hair should default to off");
                    if (converted.GetFloat("_HairRing") != 0 || converted.GetFloat("_HairFlowStrength") != 0)
                        throw new Exception("Existing hair materials must retain their original highlights");
                    var flow = StylizedModelWindow.CreateFlowSample();
                    try
                    {
                        if (flow.isDataSRGB || flow.GetPixel(16,0).r < 0.75f || flow.GetPixel(48,0).r > 0.25f)
                            throw new Exception("Unexpected hair flow encoding");
                    }
                    finally { UnityEngine.Object.DestroyImmediate(flow); }
                    if (converted.GetFloat("_StylizedSpecular") != 0) throw new Exception("Specular must default to off");
                    converted.SetFloat("_StylizedSpecular",1);
                    if (converted.FindPass("ContactMask") < 0 || converted.GetFloat("_ContactReceive") != 1)
                        throw new Exception("Contact receiver defaults missing");
                    if (converted.FindPass("EmissionMask") < 0 || converted.GetFloat("_GlowEnabled") != 0)
                        throw new Exception("Emission must be available and default to off");
                    converted.SetFloat("_GlowEnabled",1);
                    converted.SetFloat("_GlowPower",3);
                    converted.SetFloat("_GlowContribution",0.4f);
                    target.SetTexture("_GlowMap",Texture2D.blackTexture);
                    if (converted.GetFloat("_ClothEnabled") != 0) throw new Exception("Cloth must default to off");
                    if (converted.GetFloat("_SkinEnabled") != 0 || converted.GetFloat("_BrowRole") != 0 ||
                        converted.FindPass("BangsCover") < 0 || converted.FindPass("BrowReveal") < 0)
                        throw new Exception("Unexpected skin or brow defaults");
                    converted.SetFloat("_SkinEnabled",1);
                    target.SetFloat("_BrowRole",2);
                    target.SetTexture("_SkinMask",Texture2D.blackTexture);
                    converted.SetFloat("_ClothEnabled",1);
                    if (converted.GetFloat("_PaintEnabled") != 0 || converted.GetFloat("_EditNormals") != 0)
                        throw new Exception("Mask and normal editing must default to off");
                    target.SetTexture("_PaintMap",Texture2D.blackTexture);
                    target.SetTexture("_EditMask",Texture2D.grayTexture);
                    converted.SetFloat("_ClothAngle",42);
                    target.SetTexture("_ClothMask",Texture2D.blackTexture);
                    converted.SetFloat("_SpecSize",0.42f);
                    target.SetTexture("_SpecMask",Texture2D.blackTexture);
                    if (converted.GetFloat("_FringeBlend") != 0) throw new Exception("Expected Multiply by default");
                    converted.SetFloat("_FringeBlend",3);
                    converted.SetFloat("_FringeProtection",0.625f);
                    preset.Capture(converted);
                    preset.ApplyTo(target);
                    if (target.GetFloat("_FringeBlend")!=3 || target.GetFloat("_FringeProtection")!=0.625f)
                        throw new Exception("Shadow blending preset mismatch");
                    if (target.GetTexture("_PaintMap") != Texture2D.blackTexture ||
                        target.GetTexture("_EditMask") != Texture2D.grayTexture)
                        throw new Exception("Material-local masks overwritten by preset");
                    if (target.GetFloat("_SkinEnabled") != 1 || target.GetFloat("_BrowRole") != 2 ||
                        target.GetTexture("_SkinMask") != Texture2D.blackTexture)
                        throw new Exception("Skin preset or feature role preservation failed");
                    if (target.GetFloat("_ClothEnabled") != 1 || target.GetFloat("_ClothAngle") != 42 ||
                        target.GetTexture("_ClothMask") != Texture2D.blackTexture)
                        throw new Exception("Cloth preset or mask preservation failed");
                    if (target.GetFloat("_GlowEnabled") != 1 || target.GetFloat("_GlowPower") != 3 ||
                        target.GetFloat("_GlowContribution") != 0.4f || target.GetTexture("_GlowMap") != Texture2D.blackTexture)
                        throw new Exception("Emission preset or map preservation failed");
                    if (target.GetFloat("_StylizedSpecular") != 1 || target.GetFloat("_SpecSize") != 0.42f ||
                        target.GetTexture("_SpecMask") != Texture2D.blackTexture)
                        throw new Exception("Specular preset or mask preservation failed");
                    converted.SetFloat("_StylizedSpecular",0);
                    converted.SetFloat("_HairRing",0.5f);
                    converted.SetColor("_HairRingColor",Color.blue);
                    converted.SetFloat("_HairEnabled",1);
                    converted.SetFloat("_HairWidth",0.25f);
                    converted.SetColor("_HairSecondaryColor",Color.green);
                    preset.Capture(converted);
                    preset.ApplyTo(target);
                    if (target.GetFloat("_HairEnabled") != 0 || target.GetFloat("_HairWidth") == 0.25f)
                        throw new Exception("Hair settings leaked onto a non-hair material");
                    target.SetFloat("_HairEnabled",1);
                    target.SetVector("_HairDirection",new Vector4(1,0,0,0));
                    target.SetTexture("_HairMask",Texture2D.blackTexture);
                    target.SetTexture("_HairFlow",Texture2D.grayTexture);
                    target.SetFloat("_HairFlowStrength",0.75f);
                    target.SetTexture("_BaseMap",Texture2D.blackTexture);
                    target.SetColor("_BaseColor",Color.red);
                    target.SetFloat("_Cutoff",0.73f);
                    preset.ApplyTo(target);
                    if (target.GetFloat("_TerminatorWidth") != 2.5f || target.GetColor("_TerminatorColor") != Color.red)
                        throw new Exception("Shadow boundary preset mismatch");
                    if (target.GetFloat("_HairWidth") != 0.25f || target.GetColor("_HairSecondaryColor") != Color.green ||
                        target.GetFloat("_HairRing") != 0.5f || target.GetColor("_HairRingColor") != Color.blue ||
                        target.GetTexture("_HairFlow") != Texture2D.grayTexture || target.GetFloat("_HairFlowStrength") != 0.75f ||
                        target.GetVector("_HairDirection").x != 1 || target.GetTexture("_HairMask") != Texture2D.blackTexture)
                        throw new Exception("Hair preset mismatch or overwritten mask/direction");
                    if (target.GetTexture("_MatCapMap") != Texture2D.whiteTexture ||
                        target.GetTexture("_MatCapMask") != Texture2D.blackTexture ||
                        target.GetFloat("_MatCapEnabled") != 1 || target.GetFloat("_MatCapBlend") != 2 ||
                        target.GetFloat("_MatCapRotation") != 45 || target.GetFloat("_MatCapIntensity") != 0.25f ||
                        target.GetColor("_MatCapTint") != Color.green)
                        throw new Exception("MatCap preset mismatch or overwritten mask");
                    if (target.GetTexture("_RampMap") != Texture2D.grayTexture || target.GetFloat("_RampStrength") != 0.75f)
                        throw new Exception("Preset lost ramp");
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
