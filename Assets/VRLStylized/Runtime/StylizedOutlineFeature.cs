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
        Material material;
        OutlinePass pass;
        public override void Create()
        {
            CoreUtils.Destroy(material);
            if (compositeShader == null) compositeShader = Shader.Find("Hidden/VRL/OutlineComposite");
            if (compositeShader != null) material = CoreUtils.CreateEngineMaterial(compositeShader);
            pass = new OutlinePass(material) { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents };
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
            public OutlinePass(Material material) { this.material = material; }
            sealed class MaskData { public RendererListHandle renderers; }
            sealed class CompositeData { public TextureHandle mask; public Material material; }
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var resources = frame.Get<UniversalResourceData>();
                var camera = frame.Get<UniversalCameraData>();
                var rendering = frame.Get<UniversalRenderingData>();
                var lights = frame.Get<UniversalLightData>();
                var desc = graph.GetTextureDesc(resources.activeColorTexture);
                desc.name = "VRL visible outline mask";
                desc.colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat;
                desc.clearBuffer = true; desc.clearColor = Color.clear;
                var mask = graph.CreateTexture(desc);
                using (var builder = graph.AddRasterRenderPass<MaskData>("VRL outline mask",out var data))
                {
                    var drawing = RenderingUtils.CreateDrawingSettings(new List<ShaderTagId> { new ShaderTagId("VRLOutlineMask") },rendering,camera,lights,camera.defaultOpaqueSortFlags);
                    var filtering = new FilteringSettings(RenderQueueRange.opaque);
                    data.renderers = graph.CreateRendererList(new RendererListParams(rendering.cullResults,drawing,filtering));
                    builder.UseRendererList(data.renderers);
                    builder.SetRenderAttachment(mask,0,AccessFlags.Write);
                    builder.SetRenderAttachmentDepth(resources.activeDepthTexture,AccessFlags.Read);
                    builder.SetRenderFunc((MaskData d,RasterGraphContext ctx) => ctx.cmd.DrawRendererList(d.renderers));
                }
                using (var builder = graph.AddRasterRenderPass<CompositeData>("VRL outline composite",out var data))
                {
                    data.mask = mask; data.material = material;
                    builder.UseTexture(mask,AccessFlags.Read);
                    if (resources.cameraDepthTexture.IsValid()) builder.UseTexture(resources.cameraDepthTexture,AccessFlags.Read);
                    builder.SetRenderAttachment(resources.activeColorTexture,0,AccessFlags.ReadWrite);
                    builder.SetRenderFunc((CompositeData d,RasterGraphContext ctx) => Blitter.BlitTexture(ctx.cmd,d.mask,new Vector4(1,1,0,0),d.material,0));
                }
            }
        }
    }
}
