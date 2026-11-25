// Full-screen UI picture: opaque outside a circle, clear inside it. Driven by LoseCircle.
Shader "RatGame/UI/CircleWipe"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Center ("Center (0-1 on screen)", Vector) = (0.5, 0.5, 0, 0)
        _Radius ("Radius (fraction of height)", Float) = 1
        _Softness ("Edge softness", Float) = 0.02
        _Aspect ("Screen aspect", Float) = 1.777
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            fixed4 _Color;
            float4 _Center;
            float _Radius, _Softness, _Aspect;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 d = (i.uv - _Center.xy) * float2(_Aspect, 1);
                fixed4 c = i.color;
                c.a *= smoothstep(_Radius, _Radius + _Softness, length(d));
                return c;
            }
            ENDCG
        }
    }
}
