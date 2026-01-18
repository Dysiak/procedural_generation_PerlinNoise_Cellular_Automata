Shader "Custom/TerrainSimpleBlend"
{
    Properties
    {
        [Header(Textures)]
        _WaterTex ("Water Texture", 2D) = "blue" {}
        _SandTex ("Sand Texture", 2D) = "white" {}
        _GrassTex ("Grass Texture", 2D) = "white" {}
        _RockTex ("Rock Texture", 2D) = "gray" {}
        _SnowTex ("Snow Texture", 2D) = "white" {}
        
        [Header(Colors - Fallback)]
        _WaterColor ("Water Color", Color) = (0.2, 0.4, 0.8, 1)
        _SandColor ("Sand Color", Color) = (0.9, 0.8, 0.5, 1)
        _GrassColor ("Grass Color", Color) = (0.3, 0.6, 0.2, 1)
        _RockColor ("Rock Color", Color) = (0.5, 0.5, 0.5, 1)
        _SnowColor ("Snow Color", Color) = (1, 1, 1, 1)
        
        [Header(Settings)]
        _MinHeight ("Min Height", Float) = -10
        _MaxHeight ("Max Height", Float) = 20
        _TextureScale ("Texture Scale", Range(0.001, 1)) = 0.05
        _Glossiness ("Smoothness", Range(0,1)) = 0.2
    }
    
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        
        sampler2D _WaterTex;
        sampler2D _SandTex;
        sampler2D _GrassTex;
        sampler2D _RockTex;
        sampler2D _SnowTex;
        
        fixed4 _WaterColor;
        fixed4 _SandColor;
        fixed4 _GrassColor;
        fixed4 _RockColor;
        fixed4 _SnowColor;
        
        float _MinHeight;
        float _MaxHeight;
        float _TextureScale;
        half _Glossiness;
        
        struct Input
        {
            float3 worldPos;
        };
        
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            // Oblicz wysokość znormalizowaną 0-1
            float heightNormalized = saturate((IN.worldPos.y - _MinHeight) / max(0.1, _MaxHeight - _MinHeight));
            
            // Sample tekstury (TOP-DOWN tylko)
            float2 uv = IN.worldPos.xz * _TextureScale;
            
            fixed4 waterSample = tex2D(_WaterTex, uv) * _WaterColor;
            fixed4 sandSample = tex2D(_SandTex, uv) * _SandColor;
            fixed4 grassSample = tex2D(_GrassTex, uv) * _GrassColor;
            fixed4 rockSample = tex2D(_RockTex, uv) * _RockColor;
            fixed4 snowSample = tex2D(_SnowTex, uv) * _SnowColor;
            
            // Blending bazujący na wysokości
            fixed4 finalColor = fixed4(0, 0, 0, 1);
            
            if (heightNormalized < 0.25)
            {
                // Water
                float blend = saturate(heightNormalized / 0.25);
                finalColor = lerp(waterSample, sandSample, blend);
            }
            else if (heightNormalized < 0.4)
            {
                // Sand
                float blend = saturate((heightNormalized - 0.25) / 0.15);
                finalColor = lerp(sandSample, grassSample, blend);
            }
            else if (heightNormalized < 0.7)
            {
                // Grass
                float blend = saturate((heightNormalized - 0.4) / 0.3);
                finalColor = lerp(grassSample, rockSample, blend);
            }
            else if (heightNormalized < 0.9)
            {
                // Rock
                float blend = saturate((heightNormalized - 0.7) / 0.2);
                finalColor = lerp(rockSample, snowSample, blend);
            }
            else
            {
                // Snow
                finalColor = snowSample;
            }
            
            o.Albedo = finalColor.rgb;
            o.Smoothness = _Glossiness;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
