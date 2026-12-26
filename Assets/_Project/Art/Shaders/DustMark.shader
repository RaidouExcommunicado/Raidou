// Draws footprints and smudges into the map that DustTrail keeps. The strongest mark wins, so prints can overlap.
Shader "Hidden/Raidou/Dust Mark"
{
    Properties
    {
        _MainTex ("Marks (sole, smudge)", 2D) = "white" {}
    }
    SubShader
    {
        BlendOp Max
        Blend One One
        ZTest Always
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;

            struct v2f
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            v2f vert (float4 vertex : POSITION, half4 color : COLOR, float2 uv : TEXCOORD0)
            {
                v2f o;
                o.position = UnityObjectToClipPos(vertex);
                o.color = color;
                o.uv = uv;
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                return tex2D(_MainTex, i.uv).r * i.color.r;
            }
            ENDCG
        }
    }
}
