// Wet blood painted over another surface, lit by every light that reaches that surface.
// Red channel: thickness. Green: variation. Blue: rim. Alpha: coverage.
Shader "Raidou/Blood Decal"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Blood patterns", 2D) = "black" {}
        _FreshColor ("Fresh color", Color) = (0.47, 0.013, 0.012, 1)
        _DryColor ("Dry color", Color) = (0.21, 0.018, 0.012, 1)
        _Smoothness ("Smoothness when fresh", Range(0, 1)) = 0.88
        _Relief ("Relief", Range(0, 4)) = 1.6
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    fixed4 _FreshColor, _DryColor;
    half _Smoothness, _Relief;

    struct appdata
    {
        float4 vertex : POSITION;
        float3 normal : NORMAL;
        float4 tangent : TANGENT;
        float2 uv : TEXCOORD0;
        fixed4 color : COLOR;
    };

    struct v2f
    {
        float4 position : SV_POSITION;
        float2 uv : TEXCOORD0;
        float3 normal : TEXCOORD1;
        float3 right : TEXCOORD2;
        float3 up : TEXCOORD3;
        half dryness : TEXCOORD4;
    };

    v2f vert (appdata v)
    {
        v2f o;
        o.position = UnityObjectToClipPos(v.vertex);
        o.uv = v.uv;
        o.normal = UnityObjectToWorldNormal(v.normal);
        o.right = UnityObjectToWorldDir(v.tangent.xyz);
        o.up = cross(o.normal, o.right) * v.tangent.w;
        o.dryness = v.color.r;
        return o;
    }

    half3 bloodColor (half4 blood, half dryness)
    {
        half dry = saturate(dryness + (blood.g - 0.5) * 0.7);
        half3 color = lerp(_FreshColor.rgb, _DryColor.rgb, dry);
        return color * lerp(1, 0.62, blood.r) * lerp(1, 0.6, blood.b * dry);
    }

    float3 bloodNormal (v2f i, half thickness)
    {
        float2 step = _MainTex_TexelSize.xy * 2;
        half2 slope = half2(tex2D(_MainTex, i.uv + float2(step.x, 0)).r, tex2D(_MainTex, i.uv + float2(0, step.y)).r) - thickness;
        return normalize(normalize(i.normal) - (i.right * slope.x + i.up * slope.y) * _Relief);
    }
    ENDCG

    SubShader
    {
        Tags { "Queue" = "Geometry+1" "RenderType" = "Opaque" "IgnoreProjector" = "True" "ForceNoShadowCasting" = "True" }
        ZWrite Off
        Offset -1, -1

        Pass
        {
            Tags { "LightMode" = "Deferred" }
            // Replace color, normal and ambient by coverage. Keep the surface's own specular color and only raise its smoothness.
            Blend 0 SrcAlpha OneMinusSrcAlpha, Zero One
            Blend 1 Zero One, One OneMinusSrcAlpha
            Blend 2 SrcAlpha OneMinusSrcAlpha, Zero One
            Blend 3 SrcAlpha OneMinusSrcAlpha, Zero One

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile _ UNITY_HDR_ON

            void frag (v2f i, out half4 diffuse : SV_Target0, out half4 specular : SV_Target1, out half4 normal : SV_Target2, out half4 emission : SV_Target3)
            {
                half4 blood = tex2D(_MainTex, i.uv);
                half3 albedo = bloodColor(blood, i.dryness);
                float3 n = bloodNormal(i, blood.r);
                half3 ambient = albedo * max(0, ShadeSH9(half4(n, 1)));

                #ifndef UNITY_HDR_ON
                ambient = exp2(-ambient);
                #endif

                diffuse = half4(albedo, blood.a);
                specular = half4(0, 0, 0, _Smoothness * lerp(1, 0.45, i.dryness) * blood.a);
                normal = half4(n * 0.5 + 0.5, blood.a);
                emission = half4(ambient, blood.a);
            }
            ENDCG
        }

        // Used by cameras without deferred rendering, such as an isometric Scene view.
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityLightingCommon.cginc"

            half4 frag (v2f i) : SV_Target
            {
                half4 blood = tex2D(_MainTex, i.uv);
                float3 n = bloodNormal(i, blood.r);
                half3 light = ShadeSH9(half4(n, 1)) + _LightColor0.rgb * saturate(dot(n, _WorldSpaceLightPos0.xyz));
                return half4(bloodColor(blood, i.dryness) * light, blood.a);
            }
            ENDCG
        }
    }
}
