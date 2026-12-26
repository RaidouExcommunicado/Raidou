// A soft, see-through cone that makes a light beam visible in the air.
Shader "Raidou/Light Beam"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.93, 0.78, 1)
        _Strength ("Strength", Range(0, 1)) = 0.2
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            half _Strength;

            struct v2f
            {
                float4 position : SV_POSITION;
                float distanceAlongBeam : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 toCamera : TEXCOORD2;
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.distanceAlongBeam = v.texcoord.y;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.toCamera = WorldSpaceViewDir(v.vertex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Fade toward the far end and toward the outline, so no hard edge shows.
                half along = 1 - saturate(i.distanceAlongBeam);
                half facing = abs(dot(normalize(i.normal), normalize(i.toCamera)));
                return _Color * (_Strength * along * along * facing * facing);
            }
            ENDCG
        }
    }
}
