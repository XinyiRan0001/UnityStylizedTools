Shader "VRL/Stylized Toon"
{
    Properties
    {
        [MainTexture] _BaseMap("Base texture", 2D) = "white" {}
        [MainColor] _BaseColor("Base color", Color) = (1,1,1,1)
        _CelStrength("Cel shading strength", Range(0,1)) = 0.8
        _TextureSimplify("Texture simplification", Range(0,1)) = 0
        _ColorSteps("Color steps", Range(2,16)) = 6
        _Saturation("Color saturation", Range(0,2)) = 1
        [HideInInspector] _VRLStrainMap("Vertex strain", 2D) = "black" {}
        [HideInInspector] _VRLStrainSize("Vertex strain dimensions", Vector) = (0,0,0,0)
        _DeformationInfluence("Deformation influence", Range(0,1)) = 0
        _OutlineMinWidth("Minimum dynamic width", Range(0,5)) = 0.5
        _OutlineMaxWidth("Maximum dynamic width", Range(0,5)) = 4
        _OutlineWidth("Outline width (pixels)", Range(0,5)) = 0
        _OutlineColor("Outline color", Color) = (0.06,0.035,0.08,1)
        _RimStrength("Rim strength", Range(0,1)) = 0
        _RimColor("Rim color", Color) = (0.65,0.8,1,1)
        _RimPower("Rim tightness", Range(1,8)) = 3
        _ShadowTint("Shadow tint", Color) = (0.45,0.40,0.60,1)
        [Enum(Toon,0,CoolWarm,1)] _Style("Style", Float) = 0
        _CoolColor("Cool color", Color) = (0.18,0.32,0.65,1)
        _WarmColor("Warm color", Color) = (1,0.75,0.38,1)
        _Threshold("Light threshold", Range(-1,1)) = 0.25
        _Softness("Band softness", Range(0.005,0.5)) = 0.05
        [NoScaleOffset] _RampMap("Toon light ramp", 2D) = "white" {}
        _RampStrength("Ramp strength", Range(0,1)) = 0
        _SocketFill("Eye socket fill", Range(0,1)) = 0
        _DarkGrade("Final shadow tint", Color) = (1,1,1,1)
        _LightGrade("Final light tint", Color) = (1,1,1,1)
        _SocketColor("Eye socket color", Color) = (1,0.92,0.86,1)
        _SocketShadowColor("Socket shadow color", Color) = (0.75,0.64,0.60,1)
        _SocketShadowStrength("Socket shadow strength", Range(0,1)) = 0.75
        _SocketLineHeight("Shadow line height", Range(0,1)) = 0.5
        _SocketLineSoftness("Shadow line softness", Range(0,1)) = 0
        _SocketShadowSoftness("Pupil shadow softness", Range(0,0.5)) = 0.12
        _SocketCastRadius("Pupil shadow size", Range(0,1.5)) = 0.52
        _SocketCastOffset("Pupil shadow offset XY", Vector) = (0,0.06,0,0)
        _SocketArea("Socket A UV center and half size", Vector) = (0,0,0,0)
        _SocketAreaB("Socket B UV center and half size", Vector) = (0,0,0,0)
        [ToggleUI] _MatCapEnabled("Enable MatCap", Float) = 0
        [NoScaleOffset] _MatCapMap("MatCap", 2D) = "black" {}
        [NoScaleOffset] _MatCapMask("MatCap mask (R)", 2D) = "white" {}
        [Enum(Add,0,Multiply,1,Replace,2)] _MatCapBlend("MatCap blend", Float) = 0
        _MatCapTint("MatCap tint", Color) = (1,1,1,1)
        _MatCapIntensity("MatCap intensity", Range(0,1)) = 0.5
        _MatCapRotation("MatCap rotation", Range(-180,180)) = 0
        _AmbientStrength("Environment strength", Range(0,2)) = 0.5
        _SpecularStrength("Highlight strength", Range(0,2)) = 0.2
        _SpecularPower("Highlight tightness", Range(4,128)) = 48
        [Toggle(_ALPHATEST_ON)] _AlphaClip("Alpha clipping", Float) = 0
        _Cutoff("Alpha cutoff", Range(0,1)) = 0.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_VRLStrainMap); SAMPLER(sampler_VRLStrainMap);
        float4 _VRLStrainSize;
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_RampMap); SAMPLER(sampler_RampMap);
        TEXTURE2D(_MatCapMap); SAMPLER(sampler_MatCapMap);
        TEXTURE2D(_MatCapMask); SAMPLER(sampler_MatCapMask);
        CBUFFER_START(UnityPerMaterial)
        float4 _MatCapTint;
        float _MatCapEnabled, _MatCapBlend, _MatCapIntensity, _MatCapRotation;
        float _RampStrength;
        float _SocketFill;
        float4 _SocketColor, _SocketArea, _SocketAreaB;
        float4 _SocketShadowColor, _SocketCastOffset;
        float _SocketShadowStrength, _SocketLineHeight, _SocketShadowSoftness, _SocketCastRadius;
        float _SocketLineSoftness;
        float4 _DarkGrade, _LightGrade;
        float4 _BaseMap_ST, _BaseColor, _ShadowTint, _CoolColor, _WarmColor;
        float _Style, _CelStrength, _TextureSimplify, _ColorSteps, _Saturation, _RimStrength, _RimPower;
        float4 _RimColor, _OutlineColor;
        float _OutlineWidth, _DeformationInfluence, _OutlineMinWidth, _OutlineMaxWidth;
        float _Threshold, _Softness, _AmbientStrength, _SpecularStrength, _SpecularPower;
        float _AlphaClip, _Cutoff, _Cull;
        CBUFFER_END
        struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; uint vertexID:SV_VertexID; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; float3 normalWS:TEXCOORD1; float2 uv:TEXCOORD2; float strain:TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
        Varyings Vert(Attributes v)
        {
            Varyings o = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            o.strain = 0;
            if (_VRLStrainSize.w > 0 && v.vertexID < (uint)_VRLStrainSize.z)
            {
                float2 texel = float2(v.vertexID % (uint)_VRLStrainSize.x, v.vertexID / (uint)_VRLStrainSize.x);
                o.strain = SAMPLE_TEXTURE2D_LOD(_VRLStrainMap,sampler_VRLStrainMap,(texel+0.5)/_VRLStrainSize.xy,0).r;
            }
            o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
            return o;
        }
        float4 Base(Varyings i)
        {
            float4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
            #if defined(_ALPHATEST_ON)
            clip(c.a - _Cutoff);
            #endif
            return c;
        }
        float SocketRegion(float2 uv, float4 area)
        {
            float2 d = abs(uv - area.xy);
            // Clip corners so adjacent face triangles stay outside the fill.
            return all(d < area.zw) && dot(d, area.wz) < 1.54 * area.z * area.w ? 1 : 0;
        }
        float SocketWeight(float2 uv)
        {
            // Separate atlas islands include dark inner walls as well as the socket floor.
            return _SocketFill * max(SocketRegion(frac(uv), _SocketArea), SocketRegion(frac(uv), _SocketAreaB));
        }
        float3 SocketLighting(float2 uv)
        {
            float4 area = SocketRegion(uv, _SocketArea) > 0 ? _SocketArea : _SocketAreaB;
            float2 p = (uv - area.xy) / max(area.zw, 0.00001);
            float y = p.y * 0.5 + 0.5;
            float halfWidth = 0.5 * _SocketLineSoftness;
            float lid = halfWidth > 0
                ? smoothstep(_SocketLineHeight - halfWidth, _SocketLineHeight + max(halfWidth, 0.00001), y)
                : step(_SocketLineHeight, y);
            float distanceToPupil = length(p - _SocketCastOffset.xy);
            float feather = _SocketCastRadius * _SocketShadowSoftness;
            float pupilShadow = feather > 0
                ? 1 - smoothstep(_SocketCastRadius - feather, _SocketCastRadius + max(feather, 0.00001), distanceToPupil)
                : step(distanceToPupil, _SocketCastRadius);
            // The two shadows share a palette and do not darken twice where they overlap.
            float shadow = max(lid, _SocketCastRadius > 0 ? pupilShadow : 0);
            return lerp(_SocketColor.rgb, _SocketShadowColor.rgb, shadow * _SocketShadowStrength);
        }
        float3 ShadeLight(Light light, float3 n, float3 view, float3 albedo, bool primary)
        {
            float band = smoothstep(_Threshold-_Softness, _Threshold+_Softness, dot(n,light.direction));
            float visibility = light.shadowAttenuation * light.distanceAttenuation;
            float spec = pow(saturate(dot(n, SafeNormalize(light.direction+view))), _SpecularPower);
            spec = smoothstep(0.45,0.55,spec) * band;
            float3 diffuse = albedo * band;
            float3 celPalette = lerp(_ShadowTint.rgb, float3(1,1,1), band * light.shadowAttenuation);
            // Only the key light supplies the colored shadow band. Additional lights
            // add illumination without repeatedly adding shadow-colored base energy.
            if (primary && _Style < 0.5)
            {
                float3 palette = lerp(band * light.shadowAttenuation, celPalette, _CelStrength);
                if (_RampStrength > 0)
                {
                    float u = saturate(dot(n, light.direction) * 0.5 + 0.5) * light.shadowAttenuation;
                    float3 ramp = SAMPLE_TEXTURE2D_LOD(_RampMap, sampler_RampMap, float2(u, 0.5), 0).rgb;
                    palette = lerp(palette, ramp, _RampStrength);
                }
                return (albedo * palette
                    + spec * _SpecularStrength * light.shadowAttenuation) * light.color * light.distanceAttenuation;
            }
            if (_Style > 0.5)
                diffuse = albedo * lerp(_CoolColor.rgb, _WarmColor.rgb, band) * saturate(dot(n,light.direction)*0.5+0.5);
            return (diffuse + spec * _SpecularStrength) * light.color * visibility;
        }
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            float4 Frag(Varyings i):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 albedo = Base(i).rgb;
                float socket = SocketWeight(i.uv);
                float luminance = dot(albedo,float3(0.2126,0.7152,0.0722));
                albedo = max(lerp(luminance.xxx,albedo,_Saturation),0);
                float steps = max(2,round(_ColorSteps));
                // Quantize in display-like space to preserve detail in dark textures.
                float3 displayColor = pow(saturate(albedo),1.0/2.2);
                float3 flatColor = pow(round(displayColor*(steps-1))/(steps-1),2.2);
                albedo = lerp(albedo,flatColor,_TextureSimplify);
                float3 n = normalize(i.normalWS);
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float3 ambientTint = _Style > 0.5 ? _CoolColor.rgb : _ShadowTint.rgb;
                float3 color = albedo * ambientTint * max(SampleSH(n),0) * _AmbientStrength;
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                float4 shadowCoord = ComputeScreenPos(TransformWorldToHClip(i.positionWS));
                #else
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                #endif
                Light main = GetMainLight(shadowCoord);
                color += ShadeLight(main,n,view,albedo,true);
                float rim = pow(1-saturate(dot(n,view)),_RimPower);
                rim = smoothstep(0.25,0.65,rim) * saturate(dot(n,main.direction)*0.5+0.5);
                color += _RimColor.rgb * _RimStrength * rim * main.color * main.shadowAttenuation;
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                #if defined(_ADDITIONAL_LIGHTS)
                #if USE_CLUSTER_LIGHT_LOOP
                UNITY_LOOP for (uint lightIndex=0; lightIndex<min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,MAX_VISIBLE_LIGHTS); ++lightIndex)
                    color += ShadeLight(GetAdditionalLight(lightIndex,i.positionWS,half4(1,1,1,1)),n,view,albedo,false);
                #endif
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    color += ShadeLight(GetAdditionalLight(lightIndex,i.positionWS,half4(1,1,1,1)),n,view,albedo,false);
                LIGHT_LOOP_END
                #endif
                UNITY_BRANCH if (_MatCapEnabled > 0.5 && _MatCapIntensity > 0)
                {
                    float2 p = TransformWorldToViewDir(n).xy;
                    float s, c;
                    sincos(radians(_MatCapRotation), s, c);
                    float2 uv = float2(c*p.x+s*p.y, c*p.y-s*p.x)*0.5+0.5;
                    float3 cap = SAMPLE_TEXTURE2D(_MatCapMap, sampler_LinearClamp, uv).rgb * _MatCapTint.rgb;
                    float mask = SAMPLE_TEXTURE2D(_MatCapMask, sampler_MatCapMask, i.uv).r;
                    float3 result = _MatCapBlend < 0.5 ? color + cap :
                                    (_MatCapBlend < 1.5 ? color * cap : cap);
                    color = lerp(color, result, saturate(mask * _MatCapIntensity));
                }
                float lit = smoothstep(_Threshold-_Softness, _Threshold+_Softness, dot(n, main.direction));
                color *= lerp(_DarkGrade.rgb, _LightGrade.rgb, lit * main.shadowAttenuation);
                if (socket > 0) color = lerp(color, SocketLighting(frac(i.uv)), socket);
                return float4(color,1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "InnerNormals"
            Tags { "LightMode"="VRLInnerNormals" }
            Cull [_Cull] ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment InnerNormals
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            half4 InnerNormals(Varyings i):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                Base(i);
                float socket = SocketWeight(i.uv);
                // Signed float target: keep coverage at one and encode local ink suppression above it.
                return half4(normalize(i.normalWS), 1 + socket);
            }
            ENDHLSL
        }
        Pass
        {
            Name "OutlineMask"
            Tags { "LightMode"="VRLOutlineMask" }
            Cull [_Cull] ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment MaskFrag
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            half4 MaskFrag(Varyings i):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                Base(i);
                // Alpha marks coverage even when width is zero, preventing
                // adjacent outlined materials from painting inside the model.
                float width = _OutlineWidth;
                if (width > 0 && _VRLStrainSize.w > 0)
                {
                    float dynamicWidth = clamp(width * (1 + i.strain), min(_OutlineMinWidth,_OutlineMaxWidth), max(_OutlineMinWidth,_OutlineMaxWidth));
                    width = lerp(width,dynamicWidth,_DeformationInfluence);
                }
                return half4(_OutlineColor.rgb,1+clamp(width,0,5));
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection, _LightPosition;
            Varyings ShadowVert(Attributes v)
            {
                Varyings o = Vert(v);
                float3 direction = _LightDirection;
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                direction = normalize(_LightPosition-o.positionWS);
                #endif
                o.positionCS = TransformWorldToHClip(ApplyShadowBias(o.positionWS,normalize(o.normalWS),direction));
                o.positionCS = ApplyShadowClamping(o.positionCS);
                return o;
            }
            half4 DepthFrag(Varyings i):SV_Target { Base(i); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            half4 DepthFrag(Varyings i):SV_Target { Base(i); return 0; }
            ENDHLSL
        }
    }
}
