Shader "FluxLab/CosmeticosMagnus"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Glow ("Brillo", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            half _Glow;

            struct Interpoladores
            {
                float4 posicion : SV_POSITION;
                half3 normal : TEXCOORD0;
            };

            Interpoladores vert(appdata_base v)
            {
                Interpoladores o;
                o.posicion = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            fixed4 frag(Interpoladores i, fixed cara : VFACE) : SV_Target
            {
                half3 normal = normalize(i.normal) * (cara > 0 ? 1 : -1);
                half luz = 0.53 + 0.47 * saturate(dot(normal, half3(-0.36, 0.8, -0.48)));
                return fixed4(_Color.rgb * lerp(luz, 1.2, _Glow), 1);
            }
            ENDCG
        }
    }
}
