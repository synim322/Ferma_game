Shader "Island/WeatherSpeck"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Particle { float4 vertex : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Data { float4 pos : SV_POSITION; float2 xy : TEXCOORD0; half4 color : COLOR; };
            Data vert(Particle v) {
                Data o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.xy=v.uv*2-1;
                o.color=v.color;
                return o;
            }
            half4 frag(Data v) : SV_Target {
                half mask=1-smoothstep(.35,1,dot(v.xy,v.xy));
                return half4(v.color.rgb,v.color.a*mask);
            }
            ENDHLSL
        }
    }
}
