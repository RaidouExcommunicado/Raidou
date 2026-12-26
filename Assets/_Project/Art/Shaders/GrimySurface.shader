// The Standard look plus grime, drips, cracks, puddles and soaked-in blood.
// The dirt is laid over the object by position, so it needs no texture coordinates.
Shader "Raidou/Grimy Surface"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _MainTex ("Albedo", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0, 1)) = 0.25
        _Metallic ("Metallic", Range(0, 1)) = 0

        [Header(Painted look)]
        [NoScaleOffset] _BrushTex ("Brush strokes (tone, bristles, slope)", 2D) = "gray" {}
        _Painted ("Strength", Range(0, 1)) = 1
        _BrushSize ("Stroke pattern size in units", Float) = 15
        _EdgeWear ("Worn edges (needs a carved mesh)", Range(0, 1)) = 0.6

        [Header(Dirt)]
        [NoScaleOffset] _GrimeTex ("Grime (stains, scratches, drips, cracks)", 2D) = "black" {}
        [NoScaleOffset] _SlopeTex ("Grime relief", 2D) = "gray" {}
        _GrimeSize ("Pattern size in units", Float) = 26
        _GrimeColor ("Grime color", Color) = (0.2, 0.17, 0.12, 1)
        _Grime ("Stains", Range(0, 1)) = 0.8
        _Drips ("Drips on walls", Range(0, 1)) = 0.6
        _Cracks ("Cracks", Range(0, 1)) = 0.6
        _Relief ("Relief", Range(0, 2)) = 0.8
        _FloorHeight ("Floor height (dirt gathers above it)", Float) = 0
        _Damp ("Damp rising from the floor", Range(0, 1)) = 0.6

        [Header(Wet)]
        _BloodColor ("Blood color", Color) = (0.2, 0.012, 0.01, 1)
        _Blood ("Soaked-in blood", Range(0, 1)) = 0
        _Puddles ("Puddles on floors", Range(0, 1)) = 0

        [Header(Dust)]
        _Dust ("Dust lying on top", Range(0, 1)) = 0
        _DustColor ("Dust color", Color) = (0.4, 0.37, 0.31, 1)

        [Header(Placement)]
        [Toggle] _MovesWithObject ("Object moves (dirt sticks to it)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert finalgbuffer:addRelief
        #pragma target 4.0

        sampler2D _MainTex, _GrimeTex, _SlopeTex, _BrushTex;
        fixed4 _Color, _GrimeColor, _BloodColor, _DustColor;
        half _Glossiness, _Metallic, _Grime, _Drips, _Cracks, _Relief, _Damp, _Blood, _Puddles, _MovesWithObject, _Painted, _EdgeWear, _Dust;
        float _GrimeSize, _FloorHeight, _BrushSize;

        // Set by DustTrail: where the dust was walked away, and which part of the floor that covers (corner, 1 / size).
        sampler2D _DustTrail;
        float4 _DustTrailWindow;

        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
            float3 dirtPos;
            float3 dirtNormal;
            float up;
            // Carved meshes store shade in red, unworn in green and board tone in blue. Plain meshes are white.
            fixed4 color : COLOR;
        };

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 scale = float3(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21), length(unity_ObjectToWorld._m02_m12_m22));
            o.dirtPos = _MovesWithObject > 0.5 ? v.vertex.xyz * scale : mul(unity_ObjectToWorld, v.vertex).xyz;
            o.up = UnityObjectToWorldNormal(v.normal).y;
            o.dirtNormal = _MovesWithObject > 0.5 ? v.normal : UnityObjectToWorldNormal(v.normal);
        }

        half3 sideWeights (float3 normal)
        {
            half3 w = pow(abs(normalize(normal)), 6);
            return w / (w.x + w.y + w.z);
        }

        half4 sampleDirt (float3 p, half3 w)
        {
            // Drips only make sense on walls.
            return tex2D(_GrimeTex, p.zy) * w.x + tex2D(_GrimeTex, p.xz) * half4(1, 1, 0, 1) * w.y + tex2D(_GrimeTex, p.xy) * w.z;
        }

        half4 sampleBrush (float3 dirtPos, half3 w)
        {
            float3 p = dirtPos / _BrushSize;
            return tex2D(_BrushTex, p.zy) * w.x + tex2D(_BrushTex, p.xz) * w.y + tex2D(_BrushTex, p.xy) * w.z;
        }

        // How much standing liquid covers this point: only on surfaces that face up.
        half puddle (float3 p, half up)
        {
            half pattern = tex2D(_GrimeTex, p.xz * 0.31 + 0.27).r;
            return smoothstep(1 - _Puddles, 1.12 - _Puddles, pattern) * saturate(up * 4 - 3) * step(0.01, _Puddles);
        }

        // How much dust lies here (x) and how much was pressed or wiped away (y). Only on top of things, and thicker in corners.
        half2 dustLayer (Input IN, half4 dirt, half4 wide, half tone)
        {
            half onTop = saturate(IN.up * 5 - 3.6);
            half amount = saturate(0.8 + (wide.r - 0.35) * 0.6 + (dirt.g - 0.4) * 0.3 + tone * 0.4 + (1 - IN.color.r) * 0.4);

            float2 trail = (IN.worldPos.xz - _DustTrailWindow.xy) * _DustTrailWindow.zw;
            half isInside = all(trail > 0.01 && trail < 0.99);
            half cleared = smoothstep(0.05, 0.7, tex2D(_DustTrail, trail).r) * isInside * (1 - _MovesWithObject);
            return onTop * half2(amount * _Dust * (1 - cleared), cleared * saturate(_Dust * 2));
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            half3 w = sideWeights(IN.dirtNormal);
            float3 p = IN.dirtPos / _GrimeSize;
            half4 dirt = sampleDirt(p, w);
            half4 wide = sampleDirt(p * 0.37 + 0.41, w);

            // Photo detail blurs into broad colour, and brush strokes take its place.
            half4 brush = sampleBrush(IN.dirtPos, w);
            half3 albedo = tex2Dbias(_MainTex, float4(IN.uv_MainTex, 0, 2.5 * _Painted)).rgb * _Color.rgb;
            half tone = brush.r * 0.75 + brush.g * 0.25 - 0.5;
            albedo *= 1 + tone * 0.62 * _Painted;
            albedo *= lerp(1, lerp(half3(0.88, 0.97, 1.12), half3(1.12, 1.01, 0.86), saturate(wide.g + tone * 0.6)), 0.8 * _Painted);
            albedo *= lerp(half3(0.62, 0.55, 0.52), 1, IN.color.b);

            // Stains gather low on the walls.
            half low = saturate(1 - (IN.worldPos.y - _FloorHeight) / 9) * (1 - w.y) * _Damp * (1 - _MovesWithObject);
            half stain = saturate((dirt.r * 0.55 + wide.r * 0.75) * (0.75 + low) + low * 0.45);
            albedo *= lerp(1, _GrimeColor.rgb, stain * _Grime);
            albedo *= lerp(1, _GrimeColor.rgb * 0.8, dirt.b * _Drips);
            albedo *= 1 - (0.25 - dirt.g * 0.55) * _Grime * 0.5;
            albedo *= 1 - dirt.a * _Cracks * 0.8;

            // Edges rubbed pale by hands, corners filled with shade.
            half wear = (1 - IN.color.g) * _EdgeWear * saturate(0.55 + brush.g * 0.9 - dirt.r * 0.5);
            albedo = lerp(albedo, albedo * 1.9 + 0.045, wear);
            albedo *= lerp(half3(0.24, 0.22, 0.27), 1, IN.color.r);

            // Old blood that has soaked in.
            half soaked = smoothstep(1 - _Blood * 0.75, 1.14 - _Blood * 0.75, wide.r * 0.8 + dirt.r * 0.25 + wide.b * 0.35) * step(0.01, _Blood);
            albedo = lerp(albedo, _BloodColor.rgb * (0.55 + 0.6 * dirt.g), soaked * 0.92);

            half wet = puddle(p, w.y);
            albedo *= 1 - wet * 0.45;

            half2 layer = dustLayer(IN, dirt, wide, tone) * (1 - wet) * (1 - soaked * 0.7);
            half dust = layer.x;
            albedo *= 1 - layer.y * 0.88; // bare floor looks dark next to the dust around it
            albedo = lerp(albedo, _DustColor.rgb * (1 + tone * 0.5 * _Painted) * lerp(0.45, 1, IN.color.r), dust);

            o.Albedo = albedo;
            o.Metallic = _Metallic * (1 - soaked) * (1 - stain * _Grime * 0.6) * (1 - dust);
            o.Smoothness = lerp(lerp(_Glossiness * (1 - stain * _Grime * 0.6), 0.62, soaked), 0.93, wet);
            o.Smoothness *= lerp(1, 0.75 + 0.5 * brush.g, _Painted) * (1 - dust);
            o.Occlusion = (1 - dirt.a * _Cracks * 0.6) * lerp(0.35, 1, IN.color.r);
            o.Alpha = 1;
        }

        // Red and green hold the relief of the dirt, blue and alpha that of the cracks.
        half2 slopeAt (float2 uv)
        {
            half4 slope = tex2D(_SlopeTex, uv) * 2 - 1;
            return slope.rg + slope.ba * _Cracks;
        }

        void addRelief (Input IN, SurfaceOutputStandard o, inout half4 diffuse, inout half4 specular, inout half4 normal, inout half4 emission)
        {
            half3 w = sideWeights(IN.dirtNormal);
            float3 p = IN.dirtPos / _GrimeSize;
            half2 x = slopeAt(p.zy);
            half2 y = slopeAt(p.xz);
            half2 z = slopeAt(p.xy);
            float3 slope = float3(0, x.y, x.x) * w.x + float3(y.x, 0, y.y) * w.y + float3(z.x, z.y, 0) * w.z;
            half2 sx = tex2D(_BrushTex, IN.dirtPos.zy / _BrushSize).ba * 2 - 1;
            half2 sy = tex2D(_BrushTex, IN.dirtPos.xz / _BrushSize).ba * 2 - 1;
            half2 sz = tex2D(_BrushTex, IN.dirtPos.xy / _BrushSize).ba * 2 - 1;
            slope += (float3(0, sx.y, sx.x) * w.x + float3(sy.x, 0, sy.y) * w.y + float3(sz.x, sz.y, 0) * w.z) * 0.35 * _Painted;
            slope *= _Relief * (1 - puddle(p, w.y));

            if (_MovesWithObject > 0.5)
            {
                slope = normalize(mul((float3x3)unity_ObjectToWorld, slope) + 1e-5) * length(slope);
            }

            float3 n = normalize(normal.xyz * 2 - 1 - slope);
            normal.xyz = n * 0.5 + 0.5;
        }
        ENDCG
    }
    FallBack "Standard"
}
