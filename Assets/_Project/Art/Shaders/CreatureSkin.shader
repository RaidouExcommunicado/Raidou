// Wet, blotchy skin for creatures. The colours are painted on the vertices, and the pattern sticks to the skin as it bends
// because every vertex remembers where it was before the creature moved.
//   Vertex colour: skin colour.  UV1: x = blood, y = glow.  UV2: resting position.  UV3: resting normal.
Shader "Raidou/Creature Skin"
{
    Properties
    {
        [NoScaleOffset] _GrimeTex ("Pattern (stains, scratches, drips, veins)", 2D) = "black" {}
        [NoScaleOffset] _SlopeTex ("Pattern relief", 2D) = "gray" {}
        [NoScaleOffset] _BrushTex ("Brush strokes (tone, bristles, slope)", 2D) = "gray" {}
        _Painted ("Painted look", Range(0, 1)) = 1
        _Size ("Pattern size in units", Float) = 5
        _Relief ("Relief", Range(0, 2)) = 0.9
        _Blotches ("Blotches", Range(0, 1)) = 0.7
        _Veins ("Veins", Range(0, 1)) = 0.6
        _Glossiness ("Smoothness", Range(0, 1)) = 0.42
        _BloodColor ("Blood color", Color) = (0.24, 0.01, 0.009, 1)
        [HDR] _GlowColor ("Glow color", Color) = (2, 0.9, 0.25, 1)
        _RimColor ("Outline light, to lift it from a dark background", Color) = (0.05, 0.06, 0.065, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert finalgbuffer:addRelief
        #pragma target 4.0

        sampler2D _GrimeTex, _SlopeTex, _BrushTex;
        float _Size;
        half _Relief, _Blotches, _Veins, _Glossiness, _Painted;
        fixed4 _BloodColor, _RimColor;
        half4 _GlowColor;

        struct Input
        {
            fixed4 color : COLOR;
            float3 viewDir;
            float2 paint;
            float3 restPos;
            float3 restNormal;
        };

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.paint = v.texcoord.xy;
            o.restPos = v.texcoord1.xyz;
            o.restNormal = v.texcoord2.xyz;
        }

        half3 sideWeights (float3 normal)
        {
            half3 w = pow(abs(normalize(normal)), 5);
            return w / (w.x + w.y + w.z);
        }

        half4 pattern (float3 p, half3 w)
        {
            return tex2D(_GrimeTex, p.zy) * w.x + tex2D(_GrimeTex, p.xz) * w.y + tex2D(_GrimeTex, p.xy) * w.z;
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            half3 w = sideWeights(IN.restNormal);
            float3 p = IN.restPos / _Size;
            half4 near = pattern(p, w);
            half4 wide = pattern(p * 0.41 + 0.3, w);

            half3 albedo = IN.color.rgb;
            albedo *= 1 - (near.r * 0.45 + wide.r * 0.4) * _Blotches;
            albedo *= lerp(1, half3(0.45, 0.28, 0.3), near.a * _Veins);
            albedo *= 0.88 + near.g * 0.35;

            // Broad strokes: warm where light, cool where dark.
            float3 b = IN.restPos / (_Size * 0.8);
            half4 brush = tex2D(_BrushTex, b.zy) * w.x + tex2D(_BrushTex, b.xz) * w.y + tex2D(_BrushTex, b.xy) * w.z;
            half tone = brush.r * 0.75 + brush.g * 0.25 - 0.5;
            albedo *= 1 + tone * 0.8 * _Painted;
            albedo *= lerp(1, lerp(half3(0.84, 0.95, 1.14), half3(1.14, 1.02, 0.86), saturate(0.5 + tone * 1.6)), _Painted);

            half wetness = IN.paint.x * 1.35 + (wide.r - 0.45) * 0.7 + (near.b - 0.3) * 0.45;
            half blood = smoothstep(0.52, 0.68, wetness) * step(0.02, IN.paint.x);
            albedo = lerp(albedo, _BloodColor.rgb * (0.6 + 0.7 * near.g), blood * 0.95);

            half rim = pow(1 - saturate(dot(normalize(IN.viewDir), o.Normal)), 3) * lerp(1, 0.6 + brush.g, _Painted);

            o.Albedo = albedo;
            o.Smoothness = lerp(_Glossiness * (0.6 + near.g), 0.86, blood);
            o.Emission = _GlowColor.rgb * IN.paint.y * (0.8 + 0.2 * sin(_Time.y * 5)) * (1 - near.a * 0.6) + _RimColor.rgb * rim;
            o.Alpha = 1;
        }

        half2 slopeAt (float2 uv)
        {
            half4 slope = tex2D(_SlopeTex, uv) * 2 - 1;
            return slope.rg + slope.ba * _Veins;
        }

        void addRelief (Input IN, SurfaceOutputStandard o, inout half4 diffuse, inout half4 specular, inout half4 normal, inout half4 emission)
        {
            half3 w = sideWeights(IN.restNormal);
            float3 p = IN.restPos / _Size;
            half2 x = slopeAt(p.zy);
            half2 y = slopeAt(p.xz);
            half2 z = slopeAt(p.xy);
            float3 slope = float3(0, x.y, x.x) * w.x + float3(y.x, 0, y.y) * w.y + float3(z.x, z.y, 0) * w.z;
            slope = normalize(mul((float3x3)unity_ObjectToWorld, slope) + 1e-5) * length(slope) * _Relief;

            float3 n = normalize(normal.xyz * 2 - 1 - slope);
            normal.xyz = n * 0.5 + 0.5;
        }
        ENDCG
    }
    FallBack "Standard"
}
