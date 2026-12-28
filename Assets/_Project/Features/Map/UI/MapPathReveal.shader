Shader "UrbanColorist/UI/MapPathReveal"
{
    Properties
    {
        [PerRendererData] _MainTex ("Arrow Sprite", 2D) = "white" {}
        _RevealMask ("Progress Mask (Black->White)", 2D) = "white" {}
        _Progress ("Progress", Range(0, 1)) = 0
        _Softness ("Edge Softness", Range(0.001, 0.2)) = 0.05
        _Color ("Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            sampler2D _MainTex;
            sampler2D _RevealMask;
            float _Progress;
            float _Softness;
            fixed4 _Color;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv) * i.color;
                float maskValue = tex2D(_RevealMask, i.uv).r;

                // Révèle les pixels dont la valeur de masque est <= _Progress
                float alphaMask = 1.0 - smoothstep(_Progress - _Softness, _Progress + _Softness, maskValue);
                col.a *= step(0.001, _Progress) * alphaMask;

                return col;
            }
            ENDCG
        }
    }
}