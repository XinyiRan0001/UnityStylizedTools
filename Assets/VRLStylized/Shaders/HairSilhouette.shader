Shader "Hidden/VRL/Hair Silhouette"
{
    Properties { _HairTex("Hair",2D)="white"{} }
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_HairTex); SAMPLER(sampler_HairTex);
            float4 _HairTex_ST, _Origin, _AxisX, _AxisZ;
            float _Threshold, _TintAlpha;
            struct Output { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float depth : TEXCOORD1; };
            Output Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Output o;
                float3 d = TransformObjectToWorld(position) - _Origin.xyz;
                float3 up = cross(_AxisZ.xyz,_AxisX.xyz);
                float2 p = float2(dot(d,_AxisX.xyz),dot(d,up)) / max(float2(_AxisX.w,_AxisZ.w),1e-6);
                #if UNITY_UV_STARTS_AT_TOP
                    p.y = -p.y;
                #endif
                o.position = float4(2*p,0.5,1);
                o.depth = dot(d,_AxisZ.xyz);
                o.uv = TRANSFORM_TEX(uv,_HairTex);
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                clip(i.depth);
                clip(SAMPLE_TEXTURE2D(_HairTex,sampler_HairTex,i.uv).a*_TintAlpha-_Threshold);
                return 1;
            }
            ENDHLSL
        }
    }
}
