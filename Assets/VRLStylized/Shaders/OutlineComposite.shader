Shader "Hidden/VRL/OutlineComposite"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            half4 Frag(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.texcoord;
                float4 center = SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_PointClamp,uv);
                if (center.a > 0.5) return 0;
                float centerDepth = LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);
                float bestDistance = 100;
                float3 color = 0;
                // Five rings, eight directions: bounded cost independent of mesh complexity.
                [unroll] for (int ring=1; ring<=5; ++ring)
                [unroll] for (int direction=0; direction<8; ++direction)
                {
                    float angle = direction * 0.785398163;
                    float2 offset = float2(cos(angle),sin(angle))*ring;
                    float2 sampleUV = uv + offset * _BlitTexture_TexelSize.xy;
                    float4 source = SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_PointClamp,sampleUV);
                    float width = source.a-1;
                    float sourceDepth = LinearEyeDepth(SampleSceneDepth(sampleUV),_ZBufferParams);
                    // Do not draw onto nearer foreground opaque objects.
                    if (width >= ring-0.25 && ring < bestDistance && sourceDepth <= centerDepth + max(0.002,sourceDepth*0.0001))
                    { bestDistance = ring; color = source.rgb; }
                }
                return half4(color,bestDistance<99 ? 1 : 0);
            }
            ENDHLSL
        }
    }
}
