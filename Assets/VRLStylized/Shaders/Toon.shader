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
        _TerminatorWidth("Shadow line width (px)", Range(0,12)) = 0
        _TerminatorColor("Shadow line color", Color) = (0.94,0.57,0.49,1)
        _TerminatorOpacity("Shadow line opacity", Range(0,1)) = 0.65
        _TerminatorFeather("Shadow line softness", Range(0,1)) = 0.35
        [Enum(Final,0,ShadowMask,1,EditedNormals,2,NormalMask,3)] _ArtPreview("Material Preview", Float) = 0
        [ToggleUI] _PaintEnabled("Enable Shadow Mask", Float) = 0
        [NoScaleOffset] _PaintMap("Shadow Mask (R)", 2D) = "white" {}
        [Enum(Darken,0,Lift,1,Both,2)] _PaintMode("Shadow Mask Mode", Float) = 0
        _PaintStrength("Shadow Mask Strength", Range(0,1)) = 1
        [ToggleUI] _PaintInvert("Invert Shadow Mask", Float) = 0
        [ToggleUI] _EditNormals("Enable Normal Editing", Float) = 0
        [Enum(Direction,0,Ellipsoid,1,Cylinder,2)] _EditShape("Normal Shape", Float) = 0
        _EditAxis("Local Direction or Axis", Vector) = (0,1,0,0)
        _EditCenter("Local Center", Vector) = (0,0,0,0)
        _EditRadii("Local Radii", Vector) = (1,1,1,0)
        _EditWeight("Normal Blend", Range(0,1)) = 0.5
        [NoScaleOffset] _EditMask("Normal Edit Mask (R)", 2D) = "white" {}
        _ContactReceive("Contact Shadow Receive", Range(0,1)) = 1
        _TerminatorRamp("Ramp boundary", Range(0,1)) = 0.52
        _SocketFill("Eye socket fill", Range(0,1)) = 0
        [ToggleUI] _FaceEnabled("Enable face SDF", Float) = 0
        [ToggleUI] _FaceClean("Clean face lighting", Float) = 1
        [NoScaleOffset] _FaceSDF("Face SDF (linear red)", 2D) = "gray" {}
        _FaceTint("Face shadow color", Color) = (0.82,0.65,0.63,1)
        [ToggleUI] _FaceMatchShadow("Match material shadows", Float) = 1
        _FaceRampPoint("Shadow ramp position", Range(0,1)) = 0.44
        _FaceStrength("Face shadow strength", Range(0,1)) = 1
        _FaceSoftness("Face shadow softness", Range(0.001,0.25)) = 0.035
        [Enum(Auto,0,Match Face,1,Original,2)] _BodyShading("Body Shading", Float) = 0
        _BodySoftness("Body Shadow Softness", Range(0.001,0.5)) = 0.09
        _FaceOffset("Face shadow offset", Range(-0.5,0.5)) = 0
        _FaceVertical("Vertical Light Influence", Range(0,1)) = 1
        [ToggleUI] _FringeEnabled("Enable Bangs Shadow", Float) = 0
        [NoScaleOffset] _FringeMap("Bangs Mask", 2D) = "black" {}
        [Enum(Multiply,0,Min,1,UnifiedShadow,2,ArtisticBlend,3)] _FringeBlend("Shadow Blending", Float) = 0
        _FringeProtection("Overlap Protection", Range(0,1)) = 0.75
        _FringeTint("Bangs Shadow Tint", Color) = (0.72,0.53,0.68,1)
        _FringeStrength("Bangs Shadow Strength", Range(0,1)) = 0.55
        _FringeDistance("Light Travel", Range(0,0.25)) = 0.095
        _FringeSoftness("Bangs Softness", Range(0,4)) = 1.8
        _FringeDrop("Bangs Drop", Range(-0.1,0.2)) = 0.025
        _FaceForward("Face forward (local)", Vector) = (0,0,1,0)
        _FaceRight("Face right (local)", Vector) = (1,0,0,0)
        _DarkGrade("Final shadow tint", Color) = (1,1,1,1)
        _LightGrade("Final light tint", Color) = (1,1,1,1)
        _SocketColor("Eye socket color", Color) = (1,0.92,0.86,1)
        _SocketShadowColor("Socket shadow color", Color) = (0.75,0.64,0.60,1)
        _SocketShadowStrength("Socket shadow strength", Range(0,1)) = 0.75
        _SocketLineHeight("Shadow line height", Range(0,1)) = 0.5
        _SocketLidFollow("Lid Light Influence", Range(0,1)) = 0.75
        _SocketCastFollow("Pupil Light Influence", Range(0,1)) = 0.65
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
        [ToggleUI] _GlowEnabled("Enable Emission", Float) = 0
        [HDR] _GlowColor("Emission Color", Color) = (1,1,1,1)
        [NoScaleOffset] _GlowMap("Emission Map (RGB)", 2D) = "white" {}
        _GlowPower("Emission Intensity", Range(0,8)) = 2
        _GlowContribution("Bloom Contribution", Range(0,2)) = 1
        [Enum(Off,0,Bangs,1,Feature,2)] _BrowRole("Hair Transparency Role", Float) = 0
        [Enum(UVRegions,0,Mask,1,DedicatedMesh,2)] _BrowSource("Feature Source", Float) = 0
        _BrowUV0("Feature A UV min and max", Vector) = (0,0,0,0)
        _BrowUV1("Feature B UV min and max", Vector) = (0,0,0,0)
        [NoScaleOffset] _FeatureMask("Feature Mask (R)", 2D) = "black" {}
        [NoScaleOffset] _BrowMask("Bangs Mask (R)", 2D) = "white" {}
        _BrowOpacity("Visibility through Bangs", Range(0,1)) = 0.65
        _BrowDistance("Maximum Gap", Range(0.001,0.5)) = 0.08
        _BrowTint("Feature Tint", Color) = (1,1,1,1)
        _BrowFade("Side Fade", Range(0,1)) = 0.5
        [ToggleUI] _SkinEnabled("Enable Skin Shading", Float) = 0
        [NoScaleOffset] _SkinMask("Skin Mask (R)", 2D) = "white" {}
        _SkinWarmth("Scattering Tint", Color) = (1,0.38,0.25,1)
        _SkinScatter("Diffuse Wrap", Range(0,1)) = 0.18
        _SkinWidth("Wrap Width", Range(0.02,1)) = 0.45
        _SkinTransmission("Backlight Strength", Range(0,2)) = 0.4
        [NoScaleOffset] _SkinThinMap("Thin Areas (R)", 2D) = "white" {}
        [ToggleUI] _ClothEnabled("Enable Cloth Shading", Float) = 0
        _ClothTint("Fiber Tint", Color) = (1,0.95,0.9,1)
        _ClothSheen("Edge Sheen", Range(0,2)) = 0.35
        _ClothGloss("Surface Reflection", Range(0,2)) = 0.1
        _ClothRoughness("Roughness", Range(0,1)) = 0.75
        _ClothStretch("Anisotropy", Range(0,1)) = 0.1
        _ClothAngle("Fiber Angle", Range(-90,90)) = 0
        [NoScaleOffset] _ClothMask("Cloth Mask (R)", 2D) = "white" {}
        [ToggleUI] _StylizedSpecular("Enable Stylized Specular", Float) = 0
        _SpecTint("Specular Tint", Color) = (1,1,1,1)
        _SpecIntensity("Specular Intensity", Range(0,2)) = 0.45
        _SpecSize("Specular Size", Range(0.01,0.7)) = 0.22
        _SpecFeather("Specular Softness", Range(0,1)) = 0.25
        [NoScaleOffset] _SpecMask("Specular Mask (R)", 2D) = "white" {}
        [ToggleUI] _HairEnabled("Enable Hair Shading", Float) = 0
        _HairDirection("Strand direction (local)", Vector) = (0,1,0,0)
        _HairColor("Hair highlight color", Color) = (1,0.83,0.72,1)
        _HairStrength("Hair highlight strength", Range(0,2)) = 0.55
        _HairWidth("Hair highlight width", Range(0.01,0.5)) = 0.11
        _HairSoftness("Hair highlight softness", Range(0.001,0.3)) = 0.035
        _HairPosition("Hair highlight position", Range(-1,1)) = 0.08
        _HairBreakup("Highlight breakup", Range(0,0.15)) = 0.018
        _HairSecondary("Secondary strength", Range(0,1)) = 0.18
        _HairSecondaryOffset("Secondary offset", Range(-0.8,0.8)) = -0.28
        _HairSecondaryColor("Secondary color", Color) = (0.74,0.7,1,1)
        [NoScaleOffset] _HairMask("Hair highlight mask (R)", 2D) = "white" {}
        [NoScaleOffset] _HairFlow("Flow Map (linear RG)", 2D) = "gray" {}
        _HairFlowStrength("Flow Influence", Range(0,1)) = 0
        _HairRing("Ring Strength", Range(0,2)) = 0
        _HairRingColor("Ring Color", Color) = (1,0.85,0.76,1)
        _HairRingHeight("Ring Height", Range(-1,1)) = 0.4
        _HairRingWidth("Ring Width", Range(0.01,0.4)) = 0.09
        _HairRingSoftness("Ring Softness", Range(0.001,0.25)) = 0.035
        _HairRingFollow("Ring Light and View Influence", Range(0,1)) = 0.3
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
        TEXTURE2D(_FaceSDF);
        TEXTURE2D(_FringeMap);
        TEXTURE2D(_VRLLiveFringe);
        float _VRLDebugView, _VRLCheckerTiles;
        // Optional per-renderer head frame. Width and height are stored in w.
        float4 _VRLRigFill, _VRLRigRim, _VRLRigFillAxis, _VRLRigRimAxis;
        float4 _VRLHeadCenter, _VRLHeadForward, _VRLHeadRight;
        TEXTURE2D(_MatCapMap); SAMPLER(sampler_MatCapMap);
        TEXTURE2D(_MatCapMask); SAMPLER(sampler_MatCapMask);
        TEXTURE2D(_GlowMap);
        TEXTURE2D(_PaintMap);
        TEXTURE2D(_EditMask);
        TEXTURE2D(_SkinMask);
        TEXTURE2D(_SkinThinMap);
        TEXTURE2D(_FeatureMask);
        TEXTURE2D(_BrowMask);
        TEXTURE2D(_ClothMask);
        TEXTURE2D(_SpecMask);
        TEXTURE2D(_HairMask); SAMPLER(sampler_HairMask);
        TEXTURE2D(_HairFlow); SAMPLER(sampler_HairFlow);
        CBUFFER_START(UnityPerMaterial)
        float4 _GlowColor;
        float _GlowEnabled, _GlowPower, _GlowContribution;
        float _BrowSource;
        float4 _BrowUV0, _BrowUV1;
        float4 _BrowTint, _SkinWarmth;
        float _BrowRole, _BrowOpacity, _BrowDistance, _BrowFade;
        float _SkinEnabled, _SkinScatter, _SkinWidth, _SkinTransmission;
        float4 _ClothTint;
        float _ClothEnabled, _ClothSheen, _ClothGloss, _ClothRoughness, _ClothStretch, _ClothAngle;
        float4 _SpecTint;
        float _StylizedSpecular, _SpecIntensity, _SpecSize, _SpecFeather;
        float4 _HairDirection, _HairColor, _HairSecondaryColor;
        float4 _HairRingColor;
        float _HairFlowStrength, _HairRing, _HairRingHeight, _HairRingWidth, _HairRingSoftness, _HairRingFollow;
        float _HairEnabled, _HairStrength, _HairWidth, _HairSoftness, _HairPosition;
        float _HairBreakup, _HairSecondary, _HairSecondaryOffset;
        float4 _FaceTint, _FaceForward, _FaceRight;
        float _FaceEnabled, _FaceStrength, _FaceSoftness, _FaceOffset;
        float _BodyShading, _BodySoftness;
        float _FaceMatchShadow, _FaceRampPoint;
        float _FaceVertical;
        float4 _FringeTint;
        float _FringeBlend, _FringeProtection;
        float _FringeEnabled, _FringeStrength, _FringeDistance, _FringeSoftness, _FringeDrop;
        float _FaceClean;
        float4 _MatCapTint;
        float _MatCapEnabled, _MatCapBlend, _MatCapIntensity, _MatCapRotation;
        float _RampStrength;
        float4 _TerminatorColor;
        float _ArtPreview;
        float _PaintEnabled, _PaintMode, _PaintStrength, _PaintInvert;
        float4 _EditAxis, _EditCenter, _EditRadii;
        float _EditNormals, _EditShape, _EditWeight;
        float _ContactReceive;
        float _TerminatorWidth, _TerminatorOpacity, _TerminatorFeather, _TerminatorRamp;
        float _SocketFill;
        float4 _SocketColor, _SocketArea, _SocketAreaB;
        float4 _SocketShadowColor, _SocketCastOffset;
        float _SocketShadowStrength, _SocketLineHeight, _SocketShadowSoftness, _SocketCastRadius;
        float _SocketLineSoftness;
        float _SocketLidFollow, _SocketCastFollow;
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
        float3 GlowRadiance(float2 uv)
        {
            UNITY_BRANCH if (_GlowEnabled < 0.5 || _GlowPower <= 0) return 0;
            return SAMPLE_TEXTURE2D(_GlowMap,sampler_LinearRepeat,uv).rgb * _GlowColor.rgb * _GlowPower;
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
        float3 SocketLighting(float2 uv, float3 lightDir)
        {
            bool first = SocketRegion(uv, _SocketArea) > 0;
            float4 area = first ? _SocketArea : _SocketAreaB;
            float2 p = (uv - area.xy) / max(area.zw, 0.00001);
            float3 f = _VRLHeadRight.w > 0 ? _VRLHeadForward.xyz : TransformObjectToWorldDir(_FaceForward.xyz);
            float3 r = _VRLHeadRight.w > 0 ? _VRLHeadRight.xyz : TransformObjectToWorldDir(_FaceRight.xyz);
            // Both socket islands point outward in U. Mirror only the light contribution.
            float2 incoming = float2(dot(lightDir,r) * (first ? -1 : 1),
                                     dot(lightDir,SafeNormalize(cross(f,r))));
            // A high light extends the lid shadow down. Side light shades the far corner.
            float y = p.y * 0.5 + 0.5 + _SocketLidFollow * (0.29 * incoming.y - 0.32 * incoming.x * p.x);
            float halfWidth = 0.5 * _SocketLineSoftness;
            float lid = halfWidth > 0
                ? smoothstep(_SocketLineHeight - halfWidth, _SocketLineHeight + max(halfWidth, 0.00001), y)
                : step(_SocketLineHeight, y);
            float2 projectedCenter = _SocketCastOffset.xy - incoming * (0.55 * _SocketCastFollow);
            float distanceToPupil = length(p - projectedCenter);
            float feather = _SocketCastRadius * _SocketShadowSoftness;
            float pupilShadow = feather > 0
                ? 1 - smoothstep(_SocketCastRadius - feather, _SocketCastRadius + max(feather, 0.00001), distanceToPupil)
                : step(distanceToPupil, _SocketCastRadius);
            // The two shadows share a palette and do not darken twice where they overlap.
            float shadow = max(lid, _SocketCastRadius > 0 ? pupilShadow : 0);
            return lerp(_SocketColor.rgb, _SocketShadowColor.rgb, shadow * _SocketShadowStrength);
        }
        float3 HairHighlight(float3 n, float3 view, Light key, float2 uv, float3 world)
        {
            // Project the artist's strand axis onto the surface, even on meshes without tangents.
            float3 axis = TransformObjectToWorldDir(_HairDirection.xyz, false);
            axis = SafeNormalize(axis);
            float3 strand = axis - n * dot(n,axis);
            if (_HairFlowStrength > 0)
            {
                // Invert the UV Jacobian to follow painted UV vectors on mirrored islands too.
                float2 flow = SAMPLE_TEXTURE2D(_HairFlow,sampler_HairFlow,uv).rg * 2 - 1;
                float2 dx = ddx(uv), dy = ddy(uv);
                float det = dx.x * dy.y - dx.y * dy.x;
                float2 screenDir = float2(dy.y*flow.x - dy.x*flow.y, dx.x*flow.y - dx.y*flow.x);
                screenDir *= sign(det) / max(length(screenDir), 1e-12);
                float3 mapped = ddx(world) * screenDir.x + ddy(world) * screenDir.y;
                mapped -= n * dot(n,mapped);
                float valid = step(1e-5 * length(dx) * length(dy) + 1e-16, abs(det));
                float weight = valid * smoothstep(0.02,0.15,length(flow)) * _HairFlowStrength;
                strand = lerp(strand, mapped / max(length(mapped),1e-10), weight);
            }
            float poleFade = smoothstep(0.001,0.05,dot(strand,strand));
            float3 halfway = SafeNormalize(view + key.direction);
            float phase = uv.x * 370 + uv.y * 13;
            float variation = sin(phase) * 0.65 + sin(phase * 2.31) * 0.35;
            float d = dot(SafeNormalize(strand),halfway) - _HairPosition + _HairBreakup * variation;
            float feather = max(_HairSoftness, min(0.2, 0.5 * fwidth(d)));
            float firstBand = 1 - smoothstep(_HairWidth-feather,_HairWidth+feather,abs(d));
            float w = _HairWidth * 0.55;
            float secondBand = 1 - smoothstep(w-feather,w+feather,abs(d-_HairSecondaryOffset));
            float mask = SAMPLE_TEXTURE2D(_HairMask,sampler_HairMask,uv).r;
            float visibility = mask * smoothstep(0,0.45,dot(n,key.direction)) *
                               saturate(dot(n,view)*4) * key.distanceAttenuation * key.shadowAttenuation;
            float3 highlights = (firstBand * _HairColor.rgb + secondBand * _HairSecondaryColor.rgb * _HairSecondary) *
                                _HairStrength * poleFade;
            if (_HairRing > 0)
            {
                // A latitude band on the normal sphere stays continuous across UV seams.
                float latitude = dot(n,axis) - _HairRingHeight - _HairRingFollow * dot(halfway,axis) * 0.5;
                float edge = max(_HairRingSoftness, min(0.15,0.5*fwidth(latitude)));
                float ringBand = 1 - smoothstep(_HairRingWidth-edge,_HairRingWidth+edge,abs(latitude));
                highlights += _HairRingColor.rgb * (ringBand * _HairRing);
            }
            return highlights * visibility * key.color;
        }
        float FringeShadow(float3 world, float3 lightDir)
        {
            if (_FringeEnabled < 0.5 || _VRLHeadRight.w <= 0) return 0;
            float3 f = _VRLHeadForward.xyz;
            float3 r = _VRLHeadRight.xyz;
            float3 up = cross(f,r);
            float3 d = world - _VRLHeadCenter.xyz;
            float2 size = max(float2(_VRLHeadRight.w,_VRLHeadForward.w),0.00001);
            float2 p = float2(dot(d,r),dot(d,up)) / size;
            // Trace toward the light on the head plane. A high light moves the shadow down.
            float2 ray = float2(dot(lightDir,r),dot(lightDir,up));
            float2 uv = p + 0.5 + ray * _FringeDistance * size.x / size + float2(0,_FringeDrop);
            float coverage = _VRLHeadCenter.w > 0.5
                ? SAMPLE_TEXTURE2D_LOD(_VRLLiveFringe,sampler_LinearClamp,uv,_FringeSoftness).r
                : SAMPLE_TEXTURE2D_LOD(_FringeMap,sampler_LinearClamp,uv,_FringeSoftness).r;
            float bounds = 1 - smoothstep(0.47,0.5,max(abs(uv.x-0.5),abs(uv.y-0.5)));
            float forehead = smoothstep(-0.18,-0.04,p.y) * (1-smoothstep(0.35,0.46,abs(p.x)));
            float front = smoothstep(-0.25,-0.09,dot(d,f)/size.x);
            return coverage * bounds * forehead * front * smoothstep(-0.35,0.1,dot(lightDir,f));
        }
        float4 FaceBand(float3 world, float2 uv, float3 lightDir)
        {
            if (_FaceEnabled < 0.5) return 0;
            float3 f = TransformObjectToWorldDir(_FaceForward.xyz);
            float3 r = TransformObjectToWorldDir(_FaceRight.xyz);
            float mask = 1;
            if (_VRLHeadRight.w > 0)
            {
                f = _VRLHeadForward.xyz;
                r = _VRLHeadRight.xyz;
                float3 delta = world - _VRLHeadCenter.xyz;
                float2 p = float2(dot(delta,r), dot(delta,cross(f,r))) /
                           max(float2(_VRLHeadRight.w, _VRLHeadForward.w), 0.00001);
                uv = p + 0.5;
                mask = (1 - smoothstep(0.43, 0.5, max(abs(p.x),abs(p.y)))) *
                       smoothstep(-0.28, -0.12, dot(delta,f) / _VRLHeadRight.w);
            }
            else if (_SocketArea.z > 0 && _SocketAreaB.z > 0)
            {
                // An atlas with separate eye islands needs a calibrated projection.
                return 0;
            }
            // Blend signed distances in the head plane, keeping the nose curve upright.
            float side = dot(lightDir,r);
            float vertical = dot(lightDir,SafeNormalize(cross(f,r))) * _FaceVertical;
            float forwardLight = dot(lightDir,f);
            float lateral = length(float2(side,vertical));
            float2 weights = float2(abs(side),vertical) / max(lateral, 0.00001);
            if (side < 0) uv.x = 1 - uv.x;
            float sdf = SAMPLE_TEXTURE2D_LOD(_FaceSDF, sampler_LinearClamp, uv, 0).r;
            float field = 0.5 + dot(weights, float2(sdf,uv.y) - 0.5);
            // Estimate the contour normal over several texels. Differentiating an
            // 8-bit distance sample directly can alternate between zero and spikes.
            float pixelSpan = 0;
            if (_TerminatorWidth > 0)
            {
                const float h = 0.012;
                float2 grad = float2(
                    SAMPLE_TEXTURE2D_LOD(_FaceSDF,sampler_LinearClamp,uv+float2(h,0),0).r -
                    SAMPLE_TEXTURE2D_LOD(_FaceSDF,sampler_LinearClamp,uv-float2(h,0),0).r,
                    SAMPLE_TEXTURE2D_LOD(_FaceSDF,sampler_LinearClamp,uv+float2(0,h),0).r -
                    SAMPLE_TEXTURE2D_LOD(_FaceSDF,sampler_LinearClamp,uv-float2(0,h),0).r) / (2*h);
                grad = grad * weights.x + float2(0,weights.y);
                pixelSpan = length(float2(dot(grad,ddx(uv)),dot(grad,ddy(uv))));
            }
            float lightLength = length(float2(lateral,forwardLight));
            float front = forwardLight / max(lightLength, 0.001);
            float threshold = 0.5 - 0.8 * front - _FaceOffset;
            float lit = smoothstep(threshold - _FaceSoftness, threshold + _FaceSoftness, field);
            float fade = smoothstep(0.01,0.1,lightLength);
            return float4(lerp(1, lit, fade), mask, lerp(1,field-threshold,fade), pixelSpan);
        }
        float ShadowLine(float field, float slope)
        {
            float distancePx = abs(field) / max(slope, 0.00001);
            float radius = max(0.5, _TerminatorWidth * 0.5);
            float feather = 0.5 + radius * _TerminatorFeather;
            return step(0.00001, slope) * (1 - smoothstep(radius-feather, radius+feather, distancePx));
        }
        float3 ClothReflection(float3 n, float3 view, float3 albedo, Light key, float3 world, float2 uv)
        {
            float3 h = SafeNormalize(view + key.direction);
            float nh = saturate(dot(n,h));
            float rough = _ClothRoughness;
            float spread = lerp(0.075,0.65,rough*rough);
            float distanceSq = saturate(1 - nh*nh);
            // Recover the U axis from UV derivatives, including on meshes without tangents.
            if (_ClothStretch > 0)
            {
                float2 dx = ddx(uv), dy = ddy(uv);
                float3 u = ddx(world)*dy.y - ddy(world)*dx.y;
                u -= n * dot(n,u);
                float lenSq = dot(u,u);
                float det = dx.x*dy.y - dy.x*dx.y;
                if (lenSq > 1e-20 && abs(det) > 1e-12)
                {
                    u *= rsqrt(lenSq);
                    float sn, cs;
                    sincos(radians(_ClothAngle),sn,cs);
                    float3 fiber = cs*u + sn*cross(n,u);
                    float along = dot(fiber,h);
                    distanceSq = max(0,distanceSq - 0.96*_ClothStretch*along*along);
                }
            }
            float reflection = exp2(-distanceSq / (spread*spread)) * nh * _ClothGloss;
            float grazing = pow(1-saturate(dot(n,view)),lerp(5.0,1.25,rough));
            float velvet = grazing * _ClothSheen;
            float light = smoothstep(-0.12,0.55,dot(n,key.direction));
            float3 fibers = _ClothTint.rgb * lerp(1.0.xxx,albedo,0.35);
            return fibers * (reflection + velvet) * light * key.color * key.distanceAttenuation * key.shadowAttenuation;
        }

        float3 EditedNormal(float3 n, float3 world, float2 uv)
        {
            UNITY_BRANCH if (_EditNormals < 0.5 || _EditWeight <= 0) return n;
            float3 axis = SafeNormalize(_EditAxis.xyz);
            float3 local = TransformWorldToObject(world) - _EditCenter.xyz;
            float3 target = axis;
            if (_EditShape > 1.5)
                target = local - axis * dot(axis,local);
            else if (_EditShape > 0.5)
                target = local / max(_EditRadii.xyz*_EditRadii.xyz,1e-10);
            float amount = _EditWeight * saturate(SAMPLE_TEXTURE2D(_EditMask,sampler_LinearRepeat,uv).r);
            if (dot(target,target) < 1e-12 || amount <= 0) return n;
            float3 mixed = lerp(n,TransformObjectToWorldNormal(target),amount);
            return dot(mixed,mixed) > 1e-8 ? normalize(mixed) : n;
        }

        float PaintedLight(float2 uv)
        {
            UNITY_BRANCH if (_PaintEnabled < 0.5 || _PaintStrength <= 0) return 0;
            float v = saturate(SAMPLE_TEXTURE2D(_PaintMap,sampler_LinearRepeat,uv).r);
            if (_PaintInvert > 0.5) v = 1-v;
            float signedMask = _PaintMode < 0.5 ? v-1 : (_PaintMode < 1.5 ? 1-v : 2*v-1);
            // Accept either central byte of an 8-bit linear mask as neutral.
            if (_PaintMode > 1.5 && abs(signedMask) < 0.004) signedMask = 0;
            return signedMask * _PaintStrength;
        }

        float PaintBand(float value, float paint)
        {
            return lerp(value,step(0,paint),abs(paint));
        }

        float3 ShadeLight(Light light, float3 n, float3 view, float3 albedo, bool primary, float2 face, float3 facePalette, float cloth, float paint)
        {
            float band = smoothstep(_Threshold-_Softness, _Threshold+_Softness, dot(n,light.direction));
            float visibility = light.shadowAttenuation * light.distanceAttenuation;
            band = lerp(PaintBand(band,paint), face.x, face.y);
            float spec = pow(saturate(dot(n, SafeNormalize(light.direction+view))), _SpecularPower);
            spec = smoothstep(0.45,0.55,spec) * band;
            float3 diffuse = albedo * band * light.shadowAttenuation;
            float3 celPalette = lerp(_ShadowTint.rgb, float3(1,1,1), band * light.shadowAttenuation);
            // Only the key light supplies the colored shadow band. Additional lights
            // add illumination without repeatedly adding shadow-colored base energy.
            if (primary && _Style < 0.5)
            {
                float3 palette = lerp(band * light.shadowAttenuation, celPalette, _CelStrength);
                if (_RampStrength > 0)
                {
                    float u = saturate(dot(n, light.direction) * 0.5 + 0.5) * light.shadowAttenuation;
                    float3 ramp = SAMPLE_TEXTURE2D_LOD(_RampMap, sampler_RampMap, float2(PaintBand(u,paint), 0.5), 0).rgb;
                    palette = lerp(palette, ramp, _RampStrength);
                }

                palette = lerp(palette, facePalette, face.y);
                diffuse = albedo * palette;
            }
            else if (_Style > 0.5)
            {
                float3 coolWarm = lerp(_CoolColor.rgb, _WarmColor.rgb, band) * PaintBand(saturate(dot(n,light.direction)*0.5+0.5),paint);
                diffuse = albedo * lerp(coolWarm, facePalette, face.y) * light.shadowAttenuation;
            }
            return (diffuse * light.distanceAttenuation + spec * _SpecularStrength * (1-_HairEnabled) * (1-_StylizedSpecular) * (1-cloth) * visibility) * light.color;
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
                int debugMode = (int)_VRLDebugView;
                if (debugMode == 1) return float4(albedo,1);
                if (debugMode == 7)
                {
                    float2 cell = floor(i.uv * max(1,_VRLCheckerTiles));
                    float checker = frac((cell.x+cell.y)*0.5)*2;
                    return float4(lerp(float3(0.03,0.05,0.09),float3(0.8,0.87,1),checker),1);
                }
                if (debugMode == 8) return float4(GlowRadiance(i.uv),1);
                float socket = SocketWeight(i.uv);
                float luminance = dot(albedo,float3(0.2126,0.7152,0.0722));
                albedo = max(lerp(luminance.xxx,albedo,_Saturation),0);
                float steps = max(2,round(_ColorSteps));
                // Quantize in display-like space to preserve detail in dark textures.
                float3 displayColor = pow(saturate(albedo),1.0/2.2);
                float3 flatColor = pow(round(displayColor*(steps-1))/(steps-1),2.2);
                albedo = lerp(albedo,flatColor,_TextureSimplify);
                float3 n = EditedNormal(normalize(i.normalWS),i.positionWS,i.uv);
                if (debugMode == 2) return float4(n*0.5+0.5,1);
                float paint = PaintedLight(i.uv);
                if (debugMode == 10) return float4((paint*0.5+0.5).xxx,1);
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float3 ambientTint = _Style > 0.5 ? _CoolColor.rgb : _ShadowTint.rgb;
                float3 color = albedo * ambientTint * max(SampleSH(n),0) * _AmbientStrength;
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                float4 shadowCoord = ComputeScreenPos(TransformWorldToHClip(i.positionWS));
                #else
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                #endif
                Light main = GetMainLight(shadowCoord);
                float4 face = FaceBand(i.positionWS,i.uv,main.direction);
                if (debugMode == 4) return float4((face.x*face.y).xxx,1);
                // Preserve the calibrated mask before shared body shading expands face.y.
                float faceCoverage = face.y;
                float faceArea = saturate(faceCoverage * _FaceStrength);
                float sdfDark = (1 - PaintBand(face.x,paint)) * faceArea;
                float fringeWeight = FringeShadow(i.positionWS,main.direction) * _FringeStrength * saturate(main.distanceAttenuation);
                if (debugMode == 9) return float4(fringeWeight.xxx,1);
                if (debugMode == 11) return float4(sdfDark, fringeWeight, 0, 1);
                float cleanMask = face.y * _FaceClean;
                // Lift received key shadows only. Keep the true light for separate highlights.
                Light diffuseKey = main;
                diffuseKey.shadowAttenuation = lerp(main.shadowAttenuation,1,saturate(paint));
                float2 layeredFace = float2(face.x, (face.y - cleanMask) * _FaceStrength);
                float attenuation = lerp(diffuseKey.shadowAttenuation, 1.0, _FaceClean);
                // Shared skin uses the face palette, but follows the body's own normals.
                // Keep shadow-map noise out of both the transition and its width estimate.
                bool sharedSkin = _FaceClean > 0.5 &&
                                  _SocketArea.z > 0 && _SocketAreaB.z > 0;
                bool matchBody = _BodyShading < 0.5 ? sharedSkin : _BodyShading < 1.5;
                float bodyField = (dot(n,main.direction) - _Threshold) * 0.5;
                float bodySpan = length(float2(ddx(bodyField),ddy(bodyField)));
                if (matchBody)
                {
                    float feather = max(_BodySoftness, bodySpan * 0.75);
                    float bodyLight = smoothstep(-feather, feather, bodyField);
                    face.x = lerp(bodyLight, face.x, face.y);
                    face.zw = lerp(float2(bodyField,bodySpan), face.zw, face.y);
                    cleanMask = 1 - face.y * (1 - _FaceClean);
                    attenuation = lerp(1,attenuation,face.y);
                    face.y = 1;
                }
                face.x = PaintBand(face.x,paint);
                layeredFace.x = PaintBand(layeredFace.x,paint);
                // A union of shadow masks is the minimum of their light bands.
                // Apply the face palette and ramp once. Keep the original tint outside the face.
                float unified = (_FringeBlend > 1.5 && _FringeBlend < 2.5) ? faceArea : 0;
                if (unified > 0 && fringeWeight > 0)
                {
                    float fringeLight = 1 - fringeWeight;
                    face.x = lerp(face.x,min(face.x,fringeLight),matchBody ? faceCoverage : 1);
                    layeredFace.x = min(layeredFace.x,fringeLight);
                }
                float3 faceDark = _Style > 0.5 ? _CoolColor.rgb : _ShadowTint.rgb * _CelStrength;
                float3 faceBright = _Style > 0.5 ? _WarmColor.rgb : float3(1,1,1);
                float3 shadowSwatch = lerp(_FaceTint.rgb, faceDark, _FaceMatchShadow);
                float3 facePalette = lerp(shadowSwatch,
                                          faceBright, face.x * (_Style > 0.5 ? 1 : attenuation));
                // The SDF locates the boundary; the same ramp as the body supplies
                // both sides, including any warm intermediate stops.

                float matchRamp = _Style < 0.5 ? _FaceMatchShadow * _RampStrength : 0;
                if (face.y > 0 && matchRamp > 0)
                {
                    float t = face.x * 2 - 1;
                    float pivot = _TerminatorRamp;
                    float u = pivot + t * (t < 0 ? max(0,pivot-_FaceRampPoint) : 1-pivot);
                    float3 ramp = SAMPLE_TEXTURE2D_LOD(_RampMap,sampler_LinearClamp,float2(u * attenuation,0.5),0).rgb;
                    facePalette = lerp(facePalette, ramp, matchRamp);
                }
                float cloth = 0;
                UNITY_BRANCH if (_ClothEnabled > 0.5 && _HairEnabled < 0.5)
                    cloth = saturate(SAMPLE_TEXTURE2D(_ClothMask,sampler_LinearRepeat,i.uv).r);
                color += ShadeLight(diffuseKey,n,view,albedo,true,layeredFace,facePalette,cloth,paint);
                float rim = pow(1-saturate(dot(n,view)),_RimPower);
                rim = smoothstep(0.25,0.65,rim) * saturate(dot(n,main.direction)*0.5+0.5);
                float3 rimLight = _RimColor.rgb * _RimStrength * rim * main.color * main.shadowAttenuation;
                color += rimLight;
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                #if defined(_ADDITIONAL_LIGHTS)
                #if USE_CLUSTER_LIGHT_LOOP
                UNITY_LOOP for (uint lightIndex=0; lightIndex<min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,MAX_VISIBLE_LIGHTS); ++lightIndex)
                    color += ShadeLight(GetAdditionalLight(lightIndex,i.positionWS,half4(1,1,1,1)),n,view,albedo,false,0,0,cloth,0);
                #endif
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    color += ShadeLight(GetAdditionalLight(lightIndex,i.positionWS,half4(1,1,1,1)),n,view,albedo,false,0,0,cloth,0);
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
                float keyBand = lerp(PaintBand(lit,paint),face.x,layeredFace.y) * diffuseKey.shadowAttenuation;
                if (debugMode == 3)
                {
                    float cleanBand = lerp(1,face.x * (_Style > 0.5 ? 1 : attenuation),_FaceStrength);
                    return float4(lerp(keyBand,cleanBand,cleanMask).xxx,1);
                }
                color *= lerp(_DarkGrade.rgb, _LightGrade.rgb, keyBand);
                // Composite a single SDF boundary over the face, before independent socket lighting.
                float3 grade = lerp(_DarkGrade.rgb, _LightGrade.rgb, face.x);
                float3 palette = lerp(faceBright * _LightGrade.rgb, facePalette * grade, _FaceStrength);
                float3 fill = max(float3(unity_SHAr.w,unity_SHAg.w,unity_SHAb.w),0) * _AmbientStrength * ambientTint;
                float3 clean = albedo * (palette * main.color * main.distanceAttenuation + fill);
                color = lerp(color, clean, cleanMask);
                UNITY_BRANCH if (_SkinEnabled > 0.5)
                {
                    // Follow the authored face boundary instead of restoring facial mesh shadows.
                    float field = lerp(bodyField,face.z,face.y);
                    float wrap = 1 - smoothstep(0,_SkinWidth,abs(field)*2);
                    float area = SAMPLE_TEXTURE2D(_SkinMask,sampler_LinearRepeat,i.uv).r;
                    float thin = SAMPLE_TEXTURE2D(_SkinThinMap,sampler_LinearRepeat,i.uv).r;
                    float back = saturate(-dot(n,main.direction));
                    float edge = 1 - saturate(dot(n,view));
                    float transmission = thin * _SkinTransmission * back * edge * edge;
                    float scatter = _SkinScatter * wrap * lerp(main.shadowAttenuation,1,cleanMask);
                    color += area * albedo * _SkinWarmth.rgb * main.color * main.distanceAttenuation *
                             (scatter + transmission) * (1-saturate(-paint));
                }
                if (_TerminatorWidth > 0)
                {
                    // Follow the light field, independent of painted texture or mesh outlines.
                    float ndl = dot(n, main.direction);
                    float bandField = min((ndl - _Threshold) * 0.5, main.shadowAttenuation - 0.5);
                    float rampField = saturate(ndl * 0.5 + 0.5) * main.shadowAttenuation - _TerminatorRamp;
                    float field = lerp(bandField, rampField, _Style < 0.5 ? _RampStrength : 0);
                    float bodySlope = length(float2(ddx(field), ddy(field)));
                    float edgeWeight = lerp(ShadowLine(field, bodySlope), ShadowLine(face.z, face.w) * _FaceStrength, face.y);
                    edgeWeight *= 1 - unified * fringeWeight;
                    color = lerp(color, _TerminatorColor.rgb, edgeWeight * (1-abs(paint)) * _TerminatorOpacity * saturate(_TerminatorWidth));
                }
                float3 highlight = 0;
                UNITY_BRANCH if (_HairEnabled > 0.5)
                    highlight = HairHighlight(n, view, main, i.uv, i.positionWS);
                else if (_StylizedSpecular > 0.5)
                {
                    // Distance between unit directions gives a linear size control near the peak.
                    float d = length(n - SafeNormalize(main.direction + view));
                    float feather = max(_SpecSize * _SpecFeather, max(0.0001, 0.5 * fwidth(d)));
                    float spot = 1 - smoothstep(_SpecSize-feather, _SpecSize+feather, d);
                    float mask = SAMPLE_TEXTURE2D(_SpecMask, sampler_LinearRepeat, i.uv).r;
                    float visible = smoothstep(0, 0.12, dot(n,main.direction)) * main.shadowAttenuation;
                    highlight = _SpecTint.rgb * main.color * (spot * mask * visible * main.distanceAttenuation * _SpecIntensity * (1-cloth));
                }
                UNITY_BRANCH if (_ClothEnabled > 0.5 && _HairEnabled < 0.5)
                    highlight += cloth * ClothReflection(n,view,albedo,main,i.positionWS,i.uv);
                if (debugMode == 5) return float4(highlight,1);
                color += highlight;
                // Apply art-directed lights after clean face shading, before bangs and socket compositing.
                if (_VRLRigFill.w > 0)
                {
                    float wrap = saturate((dot(n,_VRLRigFillAxis.xyz) + 0.35) / 1.35);
                    float shadowWeight = 1 - 0.75 * saturate(dot(n,main.direction)) * main.shadowAttenuation;
                    color += albedo * _VRLRigFill.rgb * wrap * shadowWeight;
                }
                float3 rigRim = 0;
                if (_VRLRigRim.w > 0)
                {
                    float facing = saturate(dot(n,view));
                    float width = _VRLRigRimAxis.w;
                    float feather = max(0.001,max(0.5*fwidth(facing),width * _VRLRigFillAxis.w));
                    float edge = 1 - smoothstep(width-feather,width+feather,facing);
                    rigRim = _VRLRigRim.rgb * edge * smoothstep(-0.1,0.65,dot(n,_VRLRigRimAxis.xyz));
                }
                if (debugMode == 6) return float4(rimLight*(1-cleanMask)+rigRim,1);
                color += rigRim;
                float3 fringeFactor = lerp(float3(1,1,1), _FringeTint.rgb, fringeWeight * (1-unified));
                if (_FringeBlend > 0.5 && unified == 0 && sdfDark > 0 && fringeWeight > 0)
                {
                    // The face is already shaded. Apply only the extra attenuation
                    // required to reach the darker of the two per-channel factors.
                    float3 faceFactor = lerp(float3(1,1,1), saturate(shadowSwatch / max(faceBright,0.0001)), sdfDark);
                    float3 darkest = min(1.0, fringeFactor / max(faceFactor,0.0001));
                    fringeFactor = lerp(fringeFactor, darkest, _FringeBlend > 2.5 ? _FringeProtection : 1);
                }
                color *= fringeFactor;
                if (socket > 0) color = lerp(color, SocketLighting(frac(i.uv), main.direction), socket);
                UNITY_BRANCH if (_ArtPreview > 0.5)
                {
                    if (_ArtPreview < 1.5) return float4((paint*0.5+0.5).xxx,1);
                    if (_ArtPreview < 2.5) return float4(n*0.5+0.5,1);
                    return float4(SAMPLE_TEXTURE2D(_EditMask,sampler_LinearRepeat,i.uv).rrr,1);
                }
                return float4(color + GlowRadiance(i.uv),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "EmissionMask"
            Tags { "LightMode"="VRLEmission" }
            Cull [_Cull] ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment EmissionMask
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            half4 EmissionMask(Varyings i):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                Base(i);
                return half4(GlowRadiance(i.uv) * _GlowContribution, 1);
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
        Pass
        {
            Name "ContactMask"
            Tags { "LightMode"="VRLContact" }
            Cull [_Cull] ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment ContactMask
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            float4 ContactMask(Varyings i):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                Base(i);
                float depth = -TransformWorldToView(i.positionWS).z;
                float protect = max(SocketWeight(i.uv), FaceBand(i.positionWS,i.uv,_MainLightPosition.xyz).y);
                // Keep depth even when this material only casts onto its neighbors.
                float facing = saturate(dot(normalize(i.normalWS),_MainLightPosition.xyz));
                return float4(depth, _ContactReceive, protect, facing);
            }
            ENDHLSL
        }
        Pass
        {
            Name "BangsCover"
            Tags { "LightMode"="VRLBangsCover" }
            Cull [_Cull] ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Cover
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            float4 Cover(Varyings i):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                clip(0.25-abs(_BrowRole-1));
                Base(i);
                float mask = SAMPLE_TEXTURE2D(_BrowMask,sampler_LinearRepeat,i.uv).r;
                return float4(-TransformWorldToView(i.positionWS).z,mask*_BrowOpacity,0,1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "BrowReveal"
            Tags { "LightMode"="VRLBrowReveal" }
            Cull [_Cull] ZWrite Off ZTest Greater
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Reveal
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            TEXTURE2D_X(_VRLBangsCover);
            bool InsideFeature(float2 p, float4 rect)
            {
                return all(p >= rect.xy) && all(p < rect.zw);
            }
            half4 Reveal(Varyings i):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                clip(_BrowRole-1.5);
                float2 cover = LOAD_TEXTURE2D_X(_VRLBangsCover,uint2(i.positionCS.xy)).rg;
                clip(cover.y-0.0001);
                float gap = -TransformWorldToView(i.positionWS).z - cover.x;
                clip(_BrowDistance-gap);
                float4 base = Base(i);
                float2 uv = frac(i.uv);
                if (_BrowSource < 0.5 && !InsideFeature(uv,_BrowUV0) && !InsideFeature(uv,_BrowUV1)) discard;
                float mask = abs(_BrowSource-1) < 0.5 ? SAMPLE_TEXTURE2D(_FeatureMask,sampler_LinearRepeat,i.uv).r : 1;
                float3 facing = _VRLHeadRight.w > 0 ? _VRLHeadForward.xyz : normalize(i.normalWS);
                float front = dot(facing,GetWorldSpaceNormalizeViewDir(i.positionWS));
                float fade = smoothstep(0,max(0.001,_BrowFade),front);
                float a = cover.y * mask * fade * (1-smoothstep(_BrowDistance*0.75,_BrowDistance,gap));
                return half4(base.rgb*_BrowTint.rgb,saturate(a));
            }
            ENDHLSL
        }
    }
}
