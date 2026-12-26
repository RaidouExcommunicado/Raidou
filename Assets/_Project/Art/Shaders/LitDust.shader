// Specks, puffs and haze that are only as bright as the lamps around them. DustLights tells the shader where the lamps are.
Shader "Raidou/Lit Dust"
{
    Properties
    {
        _MainTex ("Shape", 2D) = "white" {}
        _Color ("Color", Color) = (0.8, 0.75, 0.66, 1)
        _Ambient ("Brightness away from lamps", Range(0, 1)) = 0.3
        _Lamps ("Brightness near lamps", Range(0, 4)) = 1
        _Cover ("Hides what is behind it", Range(0, 1)) = 0
        _Softness ("Fades this close to surfaces, in units", Range(0.01, 12)) = 0.5
        _CloseFade ("Fades this close to the camera, in units", Range(0.01, 60)) = 12
        _Twinkle ("Twinkle", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            #define MAX_LAMPS 24

            sampler2D _MainTex;
            float4 _MainTex_ST;
            half4 _Color;
            half _Ambient, _Lamps, _Cover, _Twinkle;
            float _Softness, _CloseFade;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            // Set by FloatingDust: the box of air the dust lives in. It fades out toward the sides, so nothing pops into view.
            float3 _AreaCenter, _AreaHalfSize;

            // Set by DustLights.
            int _DustLampCount;
            float4 _DustLampPosition[MAX_LAMPS]; // xyz, 1 / range squared
            float4 _DustLampColor[MAX_LAMPS];    // rgb, cone offset
            float4 _DustLampDirection[MAX_LAMPS]; // xyz, cone scale

            struct appdata
            {
                float4 vertex : POSITION;
                half4 color : COLOR;
                float3 uv : TEXCOORD0; // z is random for every speck
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 screen : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };

            half3 lampLight (float3 position)
            {
                half3 sum = 0;
                for (int i = 0; i < _DustLampCount; i++)
                {
                    float3 toLamp = _DustLampPosition[i].xyz - position;
                    float share = dot(toLamp, toLamp) * _DustLampPosition[i].w; // 0 at the lamp, 1 where its light ends
                    half falloff = saturate((1 - share) * 2) / (1 + 14 * share);
                    half cone = saturate(dot(-normalize(toLamp), _DustLampDirection[i].xyz) * _DustLampDirection[i].w + _DustLampColor[i].w);
                    sum += _DustLampColor[i].rgb * (falloff * cone * cone);
                }

                return sum / (1 + max(sum.r, max(sum.g, sum.b)) * 0.35); // keeps specks right under a lamp from glaring
            }

            v2f vert (appdata v)
            {
                v2f o;
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz; // particles are already in world space
                o.position = UnityWorldToClipPos(world);
                o.uv = TRANSFORM_TEX(v.uv.xy, _MainTex);
                o.screen = ComputeScreenPos(o.position);
                o.screen.z = -UnityWorldToViewPos(world).z;

                half fade = saturate(o.screen.z / _CloseFade - 0.4);
                if (_AreaHalfSize.x > 0)
                {
                    float3 side = abs(world - _AreaCenter) / _AreaHalfSize;
                    fade *= saturate((1 - max(side.x, max(side.y, side.z))) * 5);
                }

                half twinkle = 1 - _Twinkle * (0.5 + 0.5 * sin(_Time.y * (0.7 + v.uv.z * 1.6) + v.uv.z * 40));
                o.color.a = v.color.a * _Color.a * fade * twinkle;
                o.color.rgb = v.color.rgb * _Color.rgb * (unity_AmbientSky.rgb * _Ambient + lampLight(world) * _Lamps);
                UNITY_TRANSFER_FOG(o, o.position);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                half4 shape = tex2D(_MainTex, i.uv);
                float behind = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.screen)));
                half alpha = shape.a * i.color.a * saturate((behind - i.screen.z) / _Softness);

                half4 color = half4(shape.rgb * i.color.rgb * alpha, alpha * _Cover);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, color, unity_FogColor * color.a);
                return color;
            }
            ENDCG
        }
    }
}
