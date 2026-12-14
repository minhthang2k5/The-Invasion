// Bóng tối của hang: phủ đen theo ảnh vùng tối, khoét sáng quanh các đèn (thạch anh, người chơi, rương).
Shader "Invasion/Darkness"
{
    Properties { [PerRendererData] _MainTex ("Vùng tối (alpha)", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define MAX_LIGHTS 32
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float4 _Lights[MAX_LIGHTS];       // xy: vị trí, z: bán kính, w: độ mạnh
            float4 _LightColors[MAX_LIGHTS];
            int _LightCount;

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 world : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(world);
                o.world = world.xy;
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float zone = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a;
                float dark = zone;
                float3 tint = 0;
                for (int k = 0; k < _LightCount; k++)
                {
                    float2 d = i.world - _Lights[k].xy;
                    float r = _Lights[k].z * 0.82;
                    float fall = exp(-dot(d, d) / (r * r));
                    dark *= 1 - _Lights[k].w * fall;
                    tint += _LightColors[k].rgb * fall * 0.035;
                }
                // Màu nền tối gần đen, cộng thêm ánh màu của đèn.
                float alpha = dark;
                #ifndef UNITY_COLORSPACE_GAMMA
                    alpha = 1 - pow(saturate(1 - dark), 2.2); // dự án trộn màu tuyến tính, quy đổi để tối đúng như mắt thấy
                #endif
                return half4(float3(0.001, 0.0015, 0.006) * alpha + tint * zone, alpha);
            }
            ENDHLSL
        }
    }
}
