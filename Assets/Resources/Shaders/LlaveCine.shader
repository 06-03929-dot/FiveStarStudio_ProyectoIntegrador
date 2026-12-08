// Material de la animación de la llave: luz propia fija (no depende de las luces de la escena),
// hueso suave como en el video y piedras con brillo. Escribe alfa 1 para recortarse sobre el escenario.
Shader "Five Star/Llave Cine"
{
    Properties
    {
        _Color ("Color", Color) = (0.89, 0.86, 0.78, 1)
        _Sombra ("Sombra", Color) = (0.55, 0.50, 0.42, 1)
        _Brillo ("Brillo", Color) = (0.1, 0.1, 0.1, 1)
        _Emision ("Emision", Color) = (0, 0, 0, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Entrada { float4 posicion : POSITION; float3 normal : NORMAL; };
            struct Salida { float4 posicion : SV_POSITION; float3 normal : TEXCOORD0; };

            float4 _Color, _Sombra, _Brillo, _Emision;

            Salida vert(Entrada e)
            {
                Salida s;
                s.posicion = TransformObjectToHClip(e.posicion.xyz);
                s.normal = TransformObjectToWorldNormal(e.normal);
                return s;
            }

            float4 frag(Salida s) : SV_Target
            {
                float3 n = normalize(s.normal);
                float3 v = float3(0, 0, -1);                       // la cámara de la animación mira hacia +Z
                if (dot(n, v) < 0) n = -n;
                float3 l = normalize(float3(-0.45, 0.55, -0.7));
                float d = saturate(dot(n, l) * 0.5 + 0.5);
                float3 col = lerp(_Sombra.rgb, _Color.rgb, smoothstep(0.45, 0.9, d));
                col += _Brillo.rgb * pow(saturate(dot(n, normalize(l + v))), 30);
                col += _Emision.rgb;
                return float4(col, 1);
            }
            ENDHLSL
        }
    }
}
