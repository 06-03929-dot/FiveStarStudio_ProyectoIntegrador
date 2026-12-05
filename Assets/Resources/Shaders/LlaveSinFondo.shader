// Muestra el video de la llave sin su fondo negro: lo oscuro se vuelve transparente.
Shader "Five Star/LlaveSinFondo"
{
    Properties
    {
        _MainTex ("Video", 2D) = "black" {}
        _Corte ("Corte de negro", Range(0,0.5)) = 0.2
        _Suave ("Suavizado", Range(0.01,0.5)) = 0.25
        _Opacidad ("Opacidad", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST; float _Corte; float _Suave; float _Opacidad;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; float4 col : COLOR; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float4 col : COLOR; };
            V vert(A a) { V v; v.p = TransformObjectToHClip(a.p.xyz); v.uv = TRANSFORM_TEX(a.uv, _MainTex); v.col = a.col; return v; }
            half4 frag(V v) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, v.uv);
                float luz = max(c.r, max(c.g, c.b));
                float a = smoothstep(_Corte, _Corte + _Suave, luz) * _Opacidad;
                return half4(c.rgb * v.col.rgb, a * v.col.a);
            }
            ENDHLSL
        }
    }
}
