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
        [Range(0,1)] public float depthSensitivity = 0.5f;
        [Range(0,1)] public float normalSensitivity = 0.5f;
        [Range(1,4)] public int innerWidth = 1;
        public Color innerColor = new Color(0.06f,0.035f,0.08f);
        [Range(0,1)] public float innerOpacity = 0.75f;
        public EdgeView debugView;
        Material material;
        OutlinePass pass;
        public override void Create()
        {
            CoreUtils.Destroy(material);
            if (compositeShader == null) compositeShader = Shader.Find("Hidden/VRL/OutlineComposite");
            if (compositeShader != null) material = CoreUtils.CreateEngineMaterial(compositeShader);
            pass = new OutlinePass(material, this) { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents };
            pass.ConfigureInput(ScriptableRenderPassInput.Depth);
        }
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (material != null && renderingData.cameraData.cameraType != CameraType.Preview)
                renderer.EnqueuePass(pass);
        }
        protected override void Dispose(bool disposing) => CoreUtils.Destroy(material);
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
                bool inner = settings.innerOutline && resources.cameraDepthTexture.IsValid();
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

                void DrawLayer(bool normals)
                {
                    string label = normals ? "VRL inner" : "VRL outline";
                    var desc = graph.GetTextureDesc(resources.activeColorTexture);
                    desc.name = label + " mask";
                    desc.colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat;
                    desc.clearBuffer = true; desc.clearColor = Color.clear;
                    var mask = graph.CreateTexture(desc);
                    using (var builder = graph.AddRasterRenderPass<MaskData>(label + " mask",out var data))
                    {
                        var drawing = RenderingUtils.CreateDrawingSettings(new List<ShaderTagId> { new ShaderTagId(normals ? "VRLInnerNormals" : "VRLOutlineMask") },rendering,camera,lights,camera.defaultOpaqueSortFlags);
                        var filtering = new FilteringSettings(RenderQueueRange.opaque);
                        data.renderers = graph.CreateRendererList(new RendererListParams(rendering.cullResults,drawing,filtering));
                        builder.UseRendererList(data.renderers);
                        builder.SetRenderAttachment(mask,0,AccessFlags.Write);
                        builder.SetRenderAttachmentDepth(resources.activeDepthTexture,AccessFlags.Read);
                        builder.SetRenderFunc((MaskData d,RasterGraphContext ctx) => ctx.cmd.DrawRendererList(d.renderers));
                    }
                    using (var builder = graph.AddRasterRenderPass<CompositeData>(label + " composite",out var data))
                    {
                        data.index = normals ? 1 : 0;
                        data.mask = mask; data.material = material;
                        builder.UseTexture(mask,AccessFlags.Read);
                        if (resources.cameraDepthTexture.IsValid()) builder.UseTexture(resources.cameraDepthTexture,AccessFlags.Read);
                        builder.SetRenderAttachment(resources.activeColorTexture,0,AccessFlags.ReadWrite);
                        builder.SetRenderFunc((CompositeData d,RasterGraphContext ctx) => Blitter.BlitTexture(ctx.cmd,d.mask,new Vector4(1,1,0,0),d.material,d.index));
                    }
                }
            }
        }
    }
}
