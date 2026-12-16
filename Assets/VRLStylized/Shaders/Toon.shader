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
        CBUFFER_START(UnityPerMaterial)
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
                return (albedo * lerp(band * light.shadowAttenuation, celPalette, _CelStrength)
                    + spec * _SpecularStrength * light.shadowAttenuation) * light.color * light.distanceAttenuation;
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
                return float4(color,1);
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
