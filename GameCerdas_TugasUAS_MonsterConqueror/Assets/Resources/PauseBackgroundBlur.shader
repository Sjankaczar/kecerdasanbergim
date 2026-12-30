Shader "MonsterConqueror/Pause Background Blur"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _BlurRadius ("Blur Radius", Range(1,12)) = 7
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            float _BlurRadius;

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
                float2 d = _MainTex_TexelSize.xy * _BlurRadius;
                fixed4 c = tex2D(_MainTex, i.uv) * 0.20;
                c += tex2D(_MainTex, i.uv + float2( d.x, 0)) * 0.12;
                c += tex2D(_MainTex, i.uv + float2(-d.x, 0)) * 0.12;
                c += tex2D(_MainTex, i.uv + float2(0,  d.y)) * 0.12;
                c += tex2D(_MainTex, i.uv + float2(0, -d.y)) * 0.12;
                c += tex2D(_MainTex, i.uv + float2( d.x,  d.y)) * 0.08;
                c += tex2D(_MainTex, i.uv + float2(-d.x,  d.y)) * 0.08;
                c += tex2D(_MainTex, i.uv + float2( d.x, -d.y)) * 0.08;
                c += tex2D(_MainTex, i.uv + float2(-d.x, -d.y)) * 0.08;
                return c * i.color;
            }
            ENDCG
        }
    }
}
