// Soft, hand-painted shading for characters: light wraps around the form, skin glows warm where light fades,
// brush strokes vary the colour, and a rim light lifts the character from a dark background.
//   Vertex colour: colour, alpha = baked shade.  UV1: x = smoothness, y = how much light passes through (skin).
//   UV2: resting position.  UV3: resting normal. They keep the brush strokes in place while the body moves.
Shader "Raidou/Painted Character"
{
    Properties
    {
        [NoScaleOffset] _BrushTex ("Brush strokes (tone, bristles)", 2D) = "gray" {}
        _BrushSize ("Stroke pattern size in units", Float) = 1.8
        _Brush ("Brush strength", Range(0, 1)) = 0.5
        _Wrap ("Light wrap", Range(0, 1)) = 0.45
        _SkinLight ("Light through skin", Color) = (0.6, 0.25, 0.14, 1)
        _ShadeColor ("Baked shade", Color) = (0.32, 0.25, 0.36, 1)
        _RimColor ("Rim light", Color) = (0.3, 0.38, 0.46, 1)
        _RimPower ("Rim sharpness", Range(1, 8)) = 3
        _Fill ("Least light, so the character never vanishes", Range(0, 0.3)) = 0.05
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }

        CGPROGRAM
        #pragma surface surf Painted fullforwardshadows vertex:vert
        #pragma target 4.0

        sampler2D _BrushTex;
        float _BrushSize;
        half _Brush, _Wrap, _RimPower, _Fill;
        fixed4 _SkinLight, _ShadeColor, _RimColor;

        struct Input
        {
            fixed4 color : COLOR;
            float3 viewDir;
            float2 paint;
            float3 restPos;
            float3 restNormal;
        };

        struct SurfaceOutputPainted
        {
            fixed3 Albedo;
            fixed3 Normal;
            half3 Emission;
            half Smoothness;
            half Thin;
            half Shade;
            fixed Alpha;
        };

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.paint = v.texcoord.xy;
            o.restPos = v.texcoord1.xyz;
            o.restNormal = v.texcoord2.xyz;
        }

        half4 LightingPainted (SurfaceOutputPainted s, half3 lightDir, half3 viewDir, half atten)
        {
            half facing = dot(s.Normal, lightDir);
            half wrap = _Wrap * (0.6 + 0.6 * s.Thin);
            half soft = saturate((facing + wrap) / (1 + wrap));
            soft *= soft;

            // The band between light and dark picks up the colour of what is under the skin.
            half band = saturate(1 - abs(facing - 0.05) * 2.4) * s.Thin;
            half3 light = soft + band * _SkinLight.rgb * 0.45;

            half3 halfway = normalize(lightDir + viewDir);
            half gloss = exp2(s.Smoothness * 9 + 1.5);
            half shine = pow(saturate(dot(s.Normal, halfway)), gloss) * (gloss + 6) * 0.02 * s.Smoothness * saturate(facing * 4);
            half edge = pow(1 - saturate(dot(viewDir, s.Normal)), _RimPower) * saturate(facing + 0.5) * 0.45;

            half4 c;
            c.rgb = (s.Albedo * light + (shine + edge * (0.35 + s.Albedo)) * s.Shade) * _LightColor0.rgb * atten;
            c.a = 1;
            return c;
        }

        void surf (Input IN, inout SurfaceOutputPainted o)
        {
            half3 w = pow(abs(normalize(IN.restNormal)), 5);
            w /= w.x + w.y + w.z;
            float3 p = IN.restPos / _BrushSize;
            half4 stroke = tex2D(_BrushTex, p.zy) * w.x + tex2D(_BrushTex, p.xz) * w.y + tex2D(_BrushTex, p.xy) * w.z;
            half tone = (stroke.r - 0.5) * 2 * _Brush;

            half3 albedo = IN.color.rgb;
            // Lighter strokes lean warm and darker ones lean cool, as in a painting.
            albedo *= 1 + tone * half3(0.42, 0.34, 0.24) * (1 - IN.paint.y * 0.6);
            albedo *= lerp(_ShadeColor.rgb, 1, IN.color.a);

            half rim = pow(1 - saturate(dot(normalize(IN.viewDir), o.Normal)), _RimPower);
            o.Albedo = albedo;
            o.Smoothness = saturate(IN.paint.x * (1 + tone * 0.5));
            o.Thin = IN.paint.y;
            o.Shade = IN.color.a;
            o.Emission = _RimColor.rgb * rim * (0.35 + 0.65 * saturate(o.Normal.y * 0.5 + 0.6)) * (0.25 + albedo) * IN.color.a + albedo * _Fill;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
