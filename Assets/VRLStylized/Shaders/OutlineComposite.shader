Shader "Hidden/VRL/OutlineComposite"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        float4 _VRLBloom, _VRLBloomTint;
        float3 ReadGlow(float2 uv)
        {
            return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_LinearClamp,uv,0).rgb;
        }
        half4 BlurGlow(float2 uv, float2 axis)
        {
            float2 delta = axis * _BlitTexture_TexelSize.xy * (_VRLBloom.z / 16.0);
            float3 sum = ReadGlow(uv);
            float total = 1;
            [unroll] for (int tap=1; tap<=8; ++tap)
            {
                float w = exp2(-0.076 * tap * tap);
                sum += w * (ReadGlow(uv+delta*tap) + ReadGlow(uv-delta*tap));
                total += 2*w;
            }
            return half4(sum/total,0);
        }
        ENDHLSL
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
        Pass
        {
            Name "ScreenSpaceRim"
            ZTest Always ZWrite Off Cull Off
            Blend One OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment ScreenRim
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float4 _ScreenRimColor, _ScreenRimParams, _ScreenRimDirection;

            float RimDepth(float2 uv)
            {
                float raw = LoadSceneDepth((uint2)(saturate(uv) * (_ScaledScreenParams.xy - 0.001)));
                return unity_OrthoParams.w > 0.5 ? LinearDepthToEyeDepth(raw) : LinearEyeDepth(raw, _ZBufferParams);
            }

            half4 ScreenRim(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.texcoord;
                float coverage = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_PointClamp,uv,0).a;
                if (coverage <= 0.5) return 0;
                float z = RimDepth(uv);
                float gap = max(0.0001,z * _ScreenRimParams.w);
                float2 lightXY = _ScreenRimDirection.xy;
                float directional = 1;
                if (_ScreenRimDirection.z < 0.5)
                {
                    float2 projected = TransformWorldToViewDir(_MainLightPosition.xyz,false).xy;
                    float magnitude = length(projected);
                    lightXY = projected / max(magnitude,0.0001);
                    directional = smoothstep(0.02,0.4,magnitude);
                }
                if (_ScreenRimDirection.z > 1.5) directional = 0;
                #if UNITY_UV_STARTS_AT_TOP
                    lightXY.y = -lightXY.y;
                #endif
                float strength = 0;
                float2 outward = 0;
                // A farther neighbor exposes the inside edge. Reject nearer occluders.
                [unroll] for (int k=0; k<8; ++k)
                {
                    float2 dir = float2(cos(k*0.785398163),sin(k*0.785398163));
                    float hit = 0;
                    [loop] for (int j=0; j<4; ++j)
                    {
                        float t = j / 3.0;
                        float radius = lerp(1.0,_ScreenRimParams.x,t);
                        float2 tap = uv + dir * radius * _BlitTexture_TexelSize.xy;
                        float dz = RimDepth(tap) - z;
                        if (dz < -gap) break;
                        // A mask boundary is sufficient even when depth is flat or unavailable.
                        // Only internal Toon edges require a positive depth discontinuity.
                        bool outside = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_PointClamp,tap,0).a <= 0.5;
                        float edge = outside ? 1 : (_ScreenRimDirection.w > 0.5 ? 0 : smoothstep(gap,2*gap,dz));
                        float weight = 1 - _ScreenRimParams.z * smoothstep(0,1,t);
                        hit = max(hit, edge * weight);
                        if (hit >= 0.999) break;
                    }
                    outward += dir * hit;
                    strength = max(strength,hit);
                }
                float alignment = dot(outward,lightXY) / max(length(outward),0.0001);
                float facing = lerp(1,smoothstep(-0.15,0.95,alignment),directional);
                // Retain the selected hue even over very bright hair and clothing.
                float amount = _ScreenRimParams.y * strength * facing;
                return half4(_ScreenRimColor.rgb * amount, saturate(amount * 0.65));
            }
            ENDHLSL
        }
        Pass
        {
            Name "BloomExtract"
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment GlowFragment
            half4 GlowFragment(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 c = max(0, ReadGlow(i.texcoord));
                float peak = max(c.r,max(c.g,c.b));
                float k = max(0.0001,_VRLBloom.x * _VRLBloom.w);
                float knee = clamp(peak - _VRLBloom.x + k,0,2*k);
                float excess = max(peak - _VRLBloom.x,knee*knee/(4*k));
                return half4(c * saturate(excess/max(peak,0.0001)),0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "BloomHorizontal"
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment GlowFragment
            half4 GlowFragment(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return BlurGlow(i.texcoord,float2(1,0));
            }
            ENDHLSL
        }
        Pass
        {
            Name "BloomVertical"
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment GlowFragment
            half4 GlowFragment(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return BlurGlow(i.texcoord,float2(0,1));
            }
            ENDHLSL
        }
        Pass
        {
            Name "BloomAdd"
            ZTest Always ZWrite Off Cull Off
            Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment GlowFragment
            half4 GlowFragment(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return half4(ReadGlow(i.texcoord) * _VRLBloomTint.rgb * _VRLBloom.y,0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "GradeCopy"
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment CopyScene
            float4 CopyScene(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_PointClamp,i.texcoord,0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "StylizedGrade"
            ZTest Always ZWrite Off Cull Off
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment GradeScene
            TEXTURE2D_X(_VRLGradeMask);
            float4 _GradeTone, _GradeBalance;
            float4 _GradeShadows, _GradeMidtones, _GradeHighlights;
            float4 GradeScene(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (_GradeBalance.w > 0.5)
                    clip(SAMPLE_TEXTURE2D_X_LOD(_VRLGradeMask,sampler_PointClamp,i.texcoord,0).a - 0.5);
                float3 src = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_PointClamp,i.texcoord,0).rgb;
                float3 rgb = src;
                #if defined(UNITY_COLORSPACE_GAMMA)
                    rgb = SRGBToLinear(rgb);
                #endif
                float warm = _GradeBalance.x * 0.55;
                float magenta = _GradeBalance.y * 0.25;
                rgb *= exp2(_GradeTone.x + float3(warm+magenta,-magenta*2,-warm+magenta));
                const float3 weights = float3(0.2126,0.7152,0.0722);
                float luma = dot(rgb,weights);
                rgb = lerp(luma.xxx,rgb,1 + _GradeTone.z);
                // Pivot contrast around middle gray without clipping HDR highlights.
                rgb = max(0,(rgb - 0.18) * (1 + _GradeTone.y) + 0.18);
                float value = dot(rgb,weights) * exp2(-2 * _GradeBalance.z);
                float dark = 1 - smoothstep(0.02,0.25,value);
                float bright = smoothstep(0.25,0.85,value);
                rgb *= dark * _GradeShadows.rgb + (1-dark-bright) * _GradeMidtones.rgb + bright * _GradeHighlights.rgb;
                #if defined(UNITY_COLORSPACE_GAMMA)
                    rgb = LinearToSRGB(rgb);
                #endif
                return float4(lerp(src,rgb,_GradeTone.w),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ContactShadow"
            ZTest Always ZWrite Off Cull Off
            Blend DstColor Zero
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment ContactShadow
            float4 _ContactSettings; // reach, thickness, bias, softness
            float4 _ContactTint;     // RGB multiplier, strength
            float _ProtectFace;

            half4 ContactShadow(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.texcoord;
                float4 center = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_PointClamp,uv,0);
                float receive = center.g * (1 - _ProtectFace * center.b) * smoothstep(0,0.15,center.a);
                if (center.r <= 0 || receive <= 0 || !any(_MainLightColor.rgb > 0)) discard;

                // Project a short world-space ray towards the main light. Use the
                // camera projection sign so the same ray works on flipped targets.
                float3 lightVS = TransformWorldToViewDir(_MainLightPosition.xyz,false);
                float4 delta = mul(UNITY_MATRIX_P,float4(lightVS * _ContactSettings.x,0));
                float w = lerp(center.r,1.0,unity_OrthoParams.w);
                float2 offset = delta.xy * float2(0.5,0.5 * _ProjectionParams.x) - (uv-0.5) * delta.w;
                float thickness = _ContactSettings.y;
                float bias = max(_ContactSettings.z,center.r*0.0006);
                float softness = _ContactSettings.w;
                float hit = 0;
                [loop] for (int k=1; k<=16; ++k)
                {
                    float t = k / 16.0;
                    float rayZ = center.r - lightVS.z * _ContactSettings.x * t;
                    if (rayZ <= _ProjectionParams.y) break;
                    float2 tap = uv + offset * t / max(w + delta.w*t,0.0001);
                    if (any(tap < 0) || any(tap > 1)) break;
                    float blocker = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_PointClamp,tap,0).r;
                    if (blocker <= 0) continue;
                    // Only nearby surfaces in front of both the ray and the receiver cast.
                    float gap = min(rayZ,center.r) - blocker;
                    float occ = smoothstep(bias,bias*2,gap) *
                        (1 - smoothstep(thickness*0.7,thickness,max(rayZ,center.r)-blocker));
                    float fade = 1 - smoothstep(1-max(0.001,softness),1.0625,t);
                    hit = max(hit,occ*fade);
                }
                return half4(lerp(1.0.xxx,_ContactTint.rgb,saturate(hit*receive*_ContactTint.a)),1);
            }
            ENDHLSL
        }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        float4 _NormalFilter; // strength, radius in pixels, crease cosine, relative depth limit

        float NormalEyeDepth(float2 uv)
        {
            float raw = LoadSceneDepth((uint2)(saturate(uv)*(_ScaledScreenParams.xy-0.001)));
            return unity_OrthoParams.w > 0.5 ? LinearDepthToEyeDepth(raw) : LinearEyeDepth(raw,_ZBufferParams);
        }

        float4 FilterOutlineNormals(float2 uv, float2 axis)
        {
            float4 center = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_PointClamp,uv,0);
            if (center.a < 0.5 || center.a >= 1.99) return center;
            float3 n = SafeNormalize(center.xyz);
            float3 sum = n;
            float z = NormalEyeDepth(uv);
            float maxGap = max(0.00001,z*_NormalFilter.w);
            float radius = _NormalFilter.y;
            float2 delta = axis*_BlitTexture_TexelSize.xy;
            [unroll] for (int side=-1; side<=1; side+=2)
            {
                // Stop at the first discontinuity instead of sampling across thin gaps.
                [loop] for (int k=1; k<=6; ++k)
                {
                    if (k > radius) break;
                    float2 tap = uv+delta*(side*k);
                    if (any(tap < 0) || any(tap > 1)) break;
                    float4 sampleN = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_PointClamp,tap,0);
                    if (sampleN.a < 0.5 || abs(sampleN.a-center.a)>0.25) break;
                    float3 neighbor = SafeNormalize(sampleN.xyz);
                    if (dot(n,neighbor) < _NormalFilter.z) break;
                    float gap = abs(NormalEyeDepth(tap)-z);
                    if (gap >= maxGap) break;
                    float t = k / radius;
                    sum += neighbor * exp2(-1.5*t*t) * (1-smoothstep(0.5,1.0,gap/maxGap));
                }
            }
            // Preserve coverage and the existing eye socket suppression channel.
            return float4(SafeNormalize(lerp(n,SafeNormalize(sum),_NormalFilter.x)),center.a);
        }

        float4 _VRLFocus, _VRLFocusOptions;

        float FocusAmount(float2 uv)
        {
            float raw = SampleSceneDepth(uv,sampler_PointClamp);
            float depth = unity_OrthoParams.w > 0.5 ? LinearDepthToEyeDepth(raw) : LinearEyeDepth(raw,_ZBufferParams);
            float d = depth - _VRLFocus.x;
            float ramp = d < 0 ? _VRLFocus.z : _VRLFocus.w;
            float fade = smoothstep(0,max(0.001,ramp),abs(d)-_VRLFocus.y);
            return d < 0 ? -fade*_VRLFocusOptions.y : fade;
        }

        float4 FocusBlur(float2 uv, float2 axis)
        {
            float4 src = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_PointClamp,uv,0);
            float coc = FocusAmount(uv);
            if (_VRLFocusOptions.z > 0.5)
            {
                if (axis.x > 0) return src;
                float3 zone = lerp(float3(0.15,1,0.3),coc < 0 ? float3(1,0.25,0.05) : float3(0.1,0.4,1),saturate(abs(coc)*4));
                return float4(lerp(src.rgb,zone,0.72),src.a);
            }
            float radius = abs(coc)*_VRLFocusOptions.x;
            if (radius < 0.25) return src;
            float3 sum = src.rgb;
            float total = 1;
            // Weight taps by their own blur to keep focused silhouettes out of the background.
            float2 stepUV = axis * _BlitTexture_TexelSize.xy * (radius/8.0);
            [unroll] for (int k=-8; k<=8; ++k)
            {
                if (k == 0) continue;
                float2 tap = saturate(uv+stepUV*k);
                float other = FocusAmount(tap);
                // A defocused foreground edge must also gather the scene behind it.
                float weight = exp2(-0.034*k*k) * (coc < 0 ? 1 : saturate(other/coc));
                sum += weight*SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_LinearClamp,tap,0).rgb;
                total += weight;
            }
            return float4(sum/total,src.a);
        }
        ENDHLSL
        Pass
        {
            Name "FocusHorizontal"
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment FocusFrag
            float4 FocusFrag(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return FocusBlur(i.texcoord,float2(1,0));
            }
            ENDHLSL
        }
        Pass
        {
            Name "FocusVertical"
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment FocusFrag
            float4 FocusFrag(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return FocusBlur(i.texcoord,float2(0,1));
            }
            ENDHLSL
        }
        Pass
        {
            Name "SmoothNormalsHorizontal"
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment SmoothFrag
            float4 SmoothFrag(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return FilterOutlineNormals(i.texcoord,float2(1,0));
            }
            ENDHLSL
        }
        Pass
        {
            Name "SmoothNormalsVertical"
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment SmoothFrag
            float4 SmoothFrag(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return FilterOutlineNormals(i.texcoord,float2(0,1));
            }
            ENDHLSL
        }
    }
}
