// El cristal del monitor de KILOS: pinta la imagen con la curva del tubo, líneas suaves, esquinas oscuras, un reflejo y un latido muy leve.
// La curva es la misma que usa Kilos.Curva para el ratón: si cambia una, cambia la otra.
Shader "DF/Tubo"
{
    Properties { _MainTex ("Imagen", 2D) = "black" {} _Curva ("Curva", Float) = 0.035 _Alto ("Líneas", Float) = 768 _Latido ("Latido", Float) = 1 _Reflejo ("Reflejo", Float) = 0.035 }
    SubShader
    {
        Tags { "Queue" = "Overlay" } ZTest Always ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float _Curva, _Alto, _Latido, _Reflejo;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
            float4 frag(v2f i) : SV_Target
            {
                float2 c = i.uv * 2 - 1; c *= 1 + _Curva * c.yx * c.yx; float2 uv = c * 0.5 + 0.5;
                float2 d = 1 - abs(c); float borde = smoothstep(0, 0.006, d.x) * smoothstep(0, 0.008, d.y);
                // un pelo de separación de colores hacia las esquinas
                float s = 0.0006 * dot(c, c); float3 col; col.r = tex2D(_MainTex, uv + float2(s, 0)).r; col.g = tex2D(_MainTex, uv).g; col.b = tex2D(_MainTex, uv - float2(s, 0)).b;
                col *= 0.95 + 0.05 * sin(uv.y * _Alto * 3.14159);
                col *= 1 - 0.30 * pow(saturate(dot(c, c) * 0.5), 2.2);
                col *= _Latido;
                float2 r = i.uv - float2(0.17, 0.86); col += _Reflejo * float3(0.8, 0.9, 1) * exp(-dot(r * float2(3.2, 7.5), r * float2(3.2, 7.5)));
                return float4(col * borde, 1);
            }
            ENDCG
        }
    }
}
