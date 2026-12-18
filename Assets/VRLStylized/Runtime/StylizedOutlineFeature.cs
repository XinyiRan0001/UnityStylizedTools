using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace VRL.Stylized
{
    public sealed class StylizedOutlineFeature : ScriptableRendererFeature
    {
        public Shader compositeShader;
        public enum EdgeView { Final, DepthEdges, NormalEdges, CombinedEdges }
        public bool innerOutline;
        public bool smoothNormalOutline;
        [Range(0,1)] public float normalSmoothing = 1;
        [Range(1,6)] public int smoothingRadius = 3;
        [Range(1,150)] public float smoothingAngle = 65;
        [Range(0.001f,0.1f)] public float smoothingDepth = 0.015f;
        [Range(0,1)] public float depthSensitivity = 0.5f;
        [Range(0,1)] public float normalSensitivity = 0.5f;
        [Range(1,4)] public int innerWidth = 1;
        public Color innerColor = new Color(0.06f,0.035f,0.08f);
        [Range(0,1)] public float innerOpacity = 0.75f;
        public EdgeView debugView;
        public enum RimDirection { MainLight, Manual, AllSides }
        public bool screenRim;
        public RimDirection rimDirection;
        [Range(-180,180)] public float rimAngle = 45;
        [ColorUsage(false,true)] public Color screenRimColor = new Color(1,0.84f,0.72f,1);
        [Range(0,3)] public float screenRimIntensity = 0.65f;
        [Range(1,12)] public float screenRimWidth = 3;
        [Range(0,1)] public float screenRimSoftness = 0.6f;
        [Range(0.001f,0.15f)] public float rimDepthThreshold = 0.015f;
        public bool silhouetteOnly = true;
        public bool hairTransparency;
        public bool contactShadows;
        public bool protectFace = true;
        [Range(0,1)] public float contactStrength = 0.42f;
        [Range(0.001f,0.5f)] public float contactLength = 0.045f;
        [Range(0.002f,0.5f)] public float contactThickness = 0.065f;
        [Range(0.0001f,0.02f)] public float contactBias = 0.0015f;
        [Range(0,1)] public float contactSoftness = 0.8f;
        [ColorUsage(false)] public Color contactTint = new Color(0.62f,0.48f,0.75f);
        public bool stylizedBloom;
        public bool emissionOnly = true;
        [Range(0,5)] public float bloomThreshold = 0.5f;
        [Range(0,3)] public float bloomIntensity = 0.8f;
        [Range(2,32)] public float bloomRadius = 16;
        [Range(0,1)] public float bloomSoftness = 0.5f;
        public Color bloomTint = Color.white;
        public bool colorGrading;
        public bool characterOnly = true;
        public LayerMask characterLayers = ~0;
        [Range(0,1)] public float gradeStrength = 1;
        [Range(-3,3)] public float exposure;
        [Range(-1,1)] public float contrast, saturation, temperature, tint, colorBalance;
        [ColorUsage(false,true)] public Color shadowColor = Color.white, midtoneColor = Color.white, highlightColor = Color.white;
        Material material;
        OutlinePass pass;
        FocusPass focusPass;
        public override void Create()
        {
            CoreUtils.Destroy(material);
            if (compositeShader == null) compositeShader = Shader.Find("Hidden/VRL/OutlineComposite");
            if (compositeShader != null) material = CoreUtils.CreateEngineMaterial(compositeShader);
            pass = new OutlinePass(material, this) { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents };
            pass.ConfigureInput(ScriptableRenderPassInput.Depth);
            focusPass = new FocusPass(material);
        }
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
#if UNITY_EDITOR
            if (Shader.GetGlobalFloat("_VRLDebugView") > 0) return;
#endif
            if (material != null && renderingData.cameraData.cameraType != CameraType.Preview)
            {
                pass.requiresIntermediateTexture = (stylizedBloom && !emissionOnly && bloomIntensity > 0)
                    || (colorGrading && gradeStrength > 0);
                renderer.EnqueuePass(pass);
                if (renderingData.cameraData.camera.TryGetComponent<StylizedDepthOfField>(out var focus)
                    && focus.isActiveAndEnabled && (focus.radius > 0 || focus.previewFocus))
                    renderer.EnqueuePass(focusPass);
            }
        }
        protected override void Dispose(bool disposing) => CoreUtils.Destroy(material);
        sealed class FocusPass : ScriptableRenderPass
        {
            readonly Material mat;
            public FocusPass(Material material)
            {
                mat = material;
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
                requiresIntermediateTexture = true;
                ConfigureInput(ScriptableRenderPassInput.Depth);
            }

            sealed class Data
            {
                public Material material;
                public TextureHandle source;
                public Vector4 distances, options;
                public int index;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var resources = frame.Get<UniversalResourceData>();
                var cam = frame.Get<UniversalCameraData>().camera;
                if (!cam.TryGetComponent<StylizedDepthOfField>(out var focus) || !focus.isActiveAndEnabled ||
                    resources.isActiveTargetBackBuffer || !resources.cameraDepthTexture.IsValid()) return;
                var color = resources.activeColorTexture;
                var desc = graph.GetTextureDesc(color);
                desc.name = "VRL focus intermediate";
                desc.msaaSamples = MSAASamples.None;
                desc.bindTextureMS = false;
                desc.clearBuffer = false;
                var temp = graph.CreateTexture(desc);
                for (int axis=0; axis<2; axis++)
                {
                    using var builder = graph.AddRasterRenderPass<Data>(axis == 0 ? "VRL focus horizontal" : "VRL focus vertical",out var data);
                    data.source = axis == 0 ? color : temp;
                    data.material = mat;
                    data.index = 10+axis;
                    data.distances = new Vector4(focus.Distance,focus.focusRange*0.5f,focus.nearTransition,focus.farTransition);
                    data.options = new Vector4(focus.radius,focus.foreground,focus.previewFocus ? 1 : 0,0);
                    builder.UseTexture(data.source,AccessFlags.Read);
                    builder.UseTexture(resources.cameraDepthTexture,AccessFlags.Read);
                    builder.SetRenderAttachment(axis == 0 ? temp : color,0,AccessFlags.Write);
                    builder.SetRenderFunc((Data d,RasterGraphContext ctx) =>
                    {
                        d.material.SetVector("_VRLFocus",d.distances);
                        d.material.SetVector("_VRLFocusOptions",d.options);
                        Blitter.BlitTexture(ctx.cmd,d.source,new Vector4(1,1,0,0),d.material,d.index);
                    });
                }
            }
        }

        sealed class OutlinePass : ScriptableRenderPass
        {
            readonly Material material;
            readonly StylizedOutlineFeature settings;
            public OutlinePass(Material material, StylizedOutlineFeature settings)
            {
                this.material = material;
                this.settings = settings;
            }
            sealed class MaskData { public RendererListHandle renderers; }
            sealed class CompositeData { public TextureHandle mask; public Material material; public int index; }
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var resources = frame.Get<UniversalResourceData>();
                var camera = frame.Get<UniversalCameraData>();
                var rendering = frame.Get<UniversalRenderingData>();
                var lights = frame.Get<UniversalLightData>();
                bool grade = settings.colorGrading && settings.gradeStrength > 0;
                TextureHandle gradeMask = default;
                bool inner = settings.innerOutline && resources.cameraDepthTexture.IsValid();
                if (settings.contactShadows && settings.contactStrength > 0 &&
                    lights.mainLightIndex >= 0 && (!inner || settings.debugView == EdgeView.Final))
                {
                    material.SetVector("_ContactSettings",new Vector4(settings.contactLength,
                        settings.contactThickness,settings.contactBias,settings.contactSoftness));
                    Color contact = settings.contactTint;
                    contact.a = settings.contactStrength;
                    material.SetColor("_ContactTint",contact);
                    material.SetFloat("_ProtectFace",settings.protectFace ? 1 : 0);
                    Composite(DrawMask("VRL contact","VRLContact"),9,"VRL contact shadows");
                }
                if (!inner || settings.debugView == EdgeView.Final) DrawLayer(false);
                if (inner)
                {
                    material.SetVector("_EdgeSettings", new Vector4(settings.depthSensitivity,
                        settings.normalSensitivity, settings.innerWidth, (int)settings.debugView));
                    Color ink = settings.innerColor;
                    ink.a = settings.innerOpacity;
                    material.SetColor("_InnerInk", ink);
                    DrawLayer(true);
                }

                if (settings.hairTransparency && (!inner || settings.debugView == EdgeView.Final))
                {
                    var cover = DrawMask("VRL visible bangs","VRLBangsCover");
                    using var builder = graph.AddRasterRenderPass<MaskData>("VRL brow reveal",out var data);
                    var drawing = RenderingUtils.CreateDrawingSettings(new ShaderTagId("VRLBrowReveal"),
                        rendering,camera,lights,camera.defaultOpaqueSortFlags);
                    data.renderers = graph.CreateRendererList(new RendererListParams(rendering.cullResults,drawing,
                        new FilteringSettings(RenderQueueRange.opaque)));
                    builder.UseRendererList(data.renderers);
                    builder.UseTexture(cover,AccessFlags.Read);
                    builder.SetRenderAttachment(resources.activeColorTexture,0,AccessFlags.ReadWrite);
                    builder.SetRenderAttachmentDepth(resources.activeDepthTexture,AccessFlags.Read);
                    builder.SetRenderFunc((MaskData d,RasterGraphContext ctx) => ctx.cmd.DrawRendererList(d.renderers));
                }

                if (settings.stylizedBloom && settings.bloomIntensity > 0 && (!inner || settings.debugView == EdgeView.Final))
                {
                    material.SetVector("_VRLBloom",new Vector4(settings.bloomThreshold,settings.bloomIntensity,
                        settings.bloomRadius,settings.bloomSoftness));
                    material.SetColor("_VRLBloomTint",settings.bloomTint);
                    var source = settings.emissionOnly ? DrawMask("VRL emission","VRLEmission") : resources.activeColorTexture;
                    var desc = graph.GetTextureDesc(source);
                    desc.width = Mathf.Max(1,(desc.width+1)/2);
                    desc.height = Mathf.Max(1,(desc.height+1)/2);
                    desc.msaaSamples = MSAASamples.None;
                    desc.bindTextureMS = false;
                    desc.clearBuffer = false;
                    desc.colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat;
                    for (int stage=3; stage<=5; stage++)
                    {
                        desc.name = stage == 3 ? "VRL bloom threshold" : stage == 4 ? "VRL bloom horizontal" : "VRL bloom vertical";
                        var next = graph.CreateTexture(desc);
                        Composite(source,stage,desc.name,next);
                        source = next;
                    }
                    Composite(source,6,"VRL bloom add");
                }

                // Grade the composited opaque scene, including the screen rim and bloom.
                if (grade && (!inner || settings.debugView == EdgeView.Final))
                {
                    if (settings.characterOnly && settings.characterLayers.value != -1)
                        gradeMask = DrawMask("VRL character layers","VRLOutlineMask",true);
                    material.SetVector("_GradeTone",new Vector4(settings.exposure,settings.contrast,
                        settings.saturation,settings.gradeStrength));
                    material.SetVector("_GradeBalance",new Vector4(settings.temperature,settings.tint,
                        settings.colorBalance,settings.characterOnly ? 1 : 0));
                    material.SetColor("_GradeShadows",settings.shadowColor);
                    material.SetColor("_GradeMidtones",settings.midtoneColor);
                    material.SetColor("_GradeHighlights",settings.highlightColor);
                    var desc = graph.GetTextureDesc(resources.activeColorTexture);
                    desc.name = "VRL grading source";
                    desc.msaaSamples = MSAASamples.None;
                    desc.bindTextureMS = false;
                    desc.clearBuffer = false;
                    var source = graph.CreateTexture(desc);
                    Composite(resources.activeColorTexture,7,desc.name,source);
                    Composite(source,8,"VRL stylized color grading");
                }

                TextureHandle DrawMask(string label, string tag, bool forGrade = false)
                {
                    var desc = graph.GetTextureDesc(resources.activeColorTexture);
                    desc.name = label + " mask";
                    desc.colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat;
                    desc.clearBuffer = true; desc.clearColor = Color.clear;
                    var mask = graph.CreateTexture(desc);
                    using (var builder = graph.AddRasterRenderPass<MaskData>(label + " mask",out var data))
                    {
                        var drawing = RenderingUtils.CreateDrawingSettings(new List<ShaderTagId> { new ShaderTagId(tag) },rendering,camera,lights,camera.defaultOpaqueSortFlags);
                        var filtering = new FilteringSettings(RenderQueueRange.opaque,forGrade ? settings.characterLayers.value : -1);
                        data.renderers = graph.CreateRendererList(new RendererListParams(rendering.cullResults,drawing,filtering));
                        builder.UseRendererList(data.renderers);
                        builder.SetRenderAttachment(mask,0,AccessFlags.Write);
                        if (tag == "VRLBangsCover") builder.SetGlobalTextureAfterPass(mask,Shader.PropertyToID("_VRLBangsCover"));
                        if (forGrade) builder.SetGlobalTextureAfterPass(mask,Shader.PropertyToID("_VRLGradeMask"));
                        builder.SetRenderAttachmentDepth(resources.activeDepthTexture,AccessFlags.Read);
                        builder.SetRenderFunc((MaskData d,RasterGraphContext ctx) => ctx.cmd.DrawRendererList(d.renderers));
                    }
                    return mask;
                }

                void DrawLayer(bool normals)
                {
                    string label = normals ? "VRL inner" : "VRL outline";
                    bool reuse = !normals && grade && settings.characterOnly && settings.characterLayers.value == -1;
                    var mask = DrawMask(label,normals ? "VRLInnerNormals" : "VRLOutlineMask",reuse);
                    if (reuse) gradeMask = mask;
                    if (normals && settings.smoothNormalOutline && settings.normalSmoothing > 0 &&
                        settings.normalSensitivity > 0 && settings.debugView != EdgeView.DepthEdges)
                    {
                        material.SetVector("_NormalFilter",new Vector4(settings.normalSmoothing,
                            settings.smoothingRadius,Mathf.Cos(settings.smoothingAngle*Mathf.Deg2Rad),settings.smoothingDepth));
                        var desc = graph.GetTextureDesc(mask);
                        desc.msaaSamples = MSAASamples.None;
                        desc.bindTextureMS = false;
                        desc.clearBuffer = false;
                        for (int axis=0; axis<2; ++axis)
                        {
                            desc.name = axis == 0 ? "VRL smooth normals horizontal" : "VRL smooth normals vertical";
                            var filtered = graph.CreateTexture(desc);
                            Composite(mask,12+axis,desc.name,filtered);
                            mask = filtered;
                        }
                    }
                    Composite(mask, normals ? 1 : 0, label + " composite");
                    if (!normals && settings.screenRim && settings.screenRimIntensity > 0 && resources.cameraDepthTexture.IsValid())
                    {
                        material.SetColor("_ScreenRimColor", settings.screenRimColor);
                        material.SetVector("_ScreenRimParams", new Vector4(settings.screenRimWidth,
                            settings.screenRimIntensity, settings.screenRimSoftness, settings.rimDepthThreshold));
                        float angle = settings.rimAngle * Mathf.Deg2Rad;
                        material.SetVector("_ScreenRimDirection", new Vector4(Mathf.Cos(angle), Mathf.Sin(angle),
                            (float)settings.rimDirection, settings.silhouetteOnly ? 1 : 0));
                        Composite(mask, 2, "VRL screen space rim light");
                    }
                }

                void Composite(TextureHandle mask, int index, string label, TextureHandle output = default)
                {
                    using (var builder = graph.AddRasterRenderPass<CompositeData>(label,out var data))
                    {
                        data.index = index;
                        data.mask = mask; data.material = material;
                        builder.UseTexture(mask,AccessFlags.Read);
                        if (index == 8 && gradeMask.IsValid()) builder.UseTexture(gradeMask,AccessFlags.Read);
                        if ((index < 3 || index == 12 || index == 13) && resources.cameraDepthTexture.IsValid()) builder.UseTexture(resources.cameraDepthTexture,AccessFlags.Read);
                        if (output.IsValid()) builder.SetRenderAttachment(output,0,AccessFlags.Write);
                        else builder.SetRenderAttachment(resources.activeColorTexture,0,AccessFlags.ReadWrite);
                        builder.SetRenderFunc((CompositeData d,RasterGraphContext ctx) => Blitter.BlitTexture(ctx.cmd,d.mask,new Vector4(1,1,0,0),d.material,d.index));
                    }
                }
            }
        }
    }
}
