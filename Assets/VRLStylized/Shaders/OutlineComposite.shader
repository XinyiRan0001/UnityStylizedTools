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
        Pass
        {
            Name "InnerEdges"
            ZTest Always ZWrite Off Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment InnerEdges
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float4 _EdgeSettings, _InnerInk;

            float EyeAt(float2 uv)
            {
                float raw = SampleSceneDepth(uv);
                return unity_OrthoParams.w > 0.5 ? LinearDepthToEyeDepth(raw) : LinearEyeDepth(raw, _ZBufferParams);
            }

            half4 InnerEdges(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.texcoord;
                float4 center = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv);
                if (center.a < 0.5) return 0;
                float3 n = SafeNormalize(center.xyz);
                float z = EyeAt(uv);
                float2 delta = _BlitTexture_TexelSize.xy * _EdgeSettings.z;
                float2 response = 0;
                // Opposite taps cancel smooth depth slopes. Ignore uncovered pixels.
                [unroll] for (int axis = 0; axis < 2; ++axis)
                {
                    float2 d = axis == 0 ? float2(delta.x,0) : float2(0,delta.y);
                    float4 a = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv-d);
                    float4 b = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv+d);
                    float za = a.a >= 0.5 ? EyeAt(uv-d) - z : 0;
                    float zb = b.a >= 0.5 ? EyeAt(uv+d) - z : 0;
                    // Draw depth breaks on the nearer surface only.
                    response.x = max(response.x, (za + zb) / max(z, 0.001));
                    if (a.a >= 0.5) response.y = max(response.y, 1-dot(n, SafeNormalize(a.xyz)));
                    if (b.a >= 0.5) response.y = max(response.y, 1-dot(n, SafeNormalize(b.xyz)));
                }
                float2 threshold = float2(0.12, 0.8) * exp2(-6 * _EdgeSettings.xy);
                float2 edges = smoothstep(threshold, threshold * 1.6, response) * step(0.0001, _EdgeSettings.xy);
                float combined = max(edges.x, edges.y);
                if (_EdgeSettings.w > 0.5)
                {
                    float value = _EdgeSettings.w < 1.5 ? edges.x : (_EdgeSettings.w < 2.5 ? edges.y : combined);
                    return half4(value.xxx, 1);
                }
                return half4(_InnerInk.rgb, combined * _InnerInk.a * saturate(2 - center.a));
            }
            ENDHLSL
        }
    }
}
