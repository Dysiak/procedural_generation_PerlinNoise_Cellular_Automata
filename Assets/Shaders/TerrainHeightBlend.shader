Shader "Custom/TerrainHeightBlend"
{
    Properties
    {
        [Header(Textures)]
        _WaterTex ("Water Texture", 2D) = "white" {}
        _SandTex ("Sand Texture", 2D) = "white" {}
        _GrassTex ("Grass Texture", 2D) = "white" {}
        _RockTex ("Rock Texture", 2D) = "white" {}
        _SnowTex ("Snow Texture", 2D) = "white" {}
        
        [Header(Height Thresholds)]
        _MinHeight ("Min Height (world)", Float) = 0.0
        _MaxHeight ("Max Height (world)", Float) = 50.0
        _WaterHeight ("Water Height", Range(0, 1)) = 0.2
        _SandHeight ("Sand Height", Range(0, 1)) = 0.3
        _GrassHeight ("Grass Height", Range(0, 1)) = 0.6
        _RockHeight ("Rock Height", Range(0, 1)) = 0.85
        
        [Header(Blending)]
        _BlendStrength ("Blend Smoothness", Range(0.01, 0.5)) = 0.1
        _TextureScale ("Texture Scale", Range(0.1, 10)) = 0.05
        
        [Header(Lighting)]
        _Glossiness ("Smoothness", Range(0, 1)) = 0.2
        _Metallic ("Metallic", Range(0, 1)) = 0.0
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
        
        float _MinHeight;
        float _MaxHeight;
        float _WaterHeight;
        float _SandHeight;
        float _GrassHeight;
        float _RockHeight;
        float _BlendStrength;
        float _TextureScale;
        
        half _Glossiness;
        half _Metallic;
        
        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
        };
        
        // Triplanar mapping - tekstury z 3 stron (nie rozciągają się na stromych ścianach)
        float4 TriplanarTexture(sampler2D tex, float3 worldPos, float3 normal)
        {
            // Oblicz wagi dla każdej osi
            float3 blendWeights = abs(normal);
            blendWeights = blendWeights / (blendWeights.x + blendWeights.y + blendWeights.z);
            
            // Sample tekstury z 3 stron
            float4 xProjection = tex2D(tex, worldPos.zy * _TextureScale);
            float4 yProjection = tex2D(tex, worldPos.xz * _TextureScale);
            float4 zProjection = tex2D(tex, worldPos.xy * _TextureScale);
            
            // Zblenduj bazując na normalnej
            return xProjection * blendWeights.x + 
                   yProjection * blendWeights.y + 
                   zProjection * blendWeights.z;
        }
        
        // Smooth blending między teksturami
        float HeightBlend(float height, float threshold, float blendRange)
        {
            return smoothstep(threshold - blendRange, threshold + blendRange, height);
        }
        
        void surf (Input IN, inout Surfac bazując na min/max
            float height = saturate((IN.worldPos.y - _MinHeight) / (_MaxHeight - _MinHeight));
            // Znormalizuj wysokość (0-1)
            float height = saturate(IN.worldPos.y / 50.0); // Zakładam max wysokość ~50
            
            // Sample wszystkie tekstury
            float4 waterColor = TriplanarTexture(_WaterTex, IN.worldPos, IN.worldNormal);
            float4 sandColor = TriplanarTexture(_SandTex, IN.worldPos, IN.worldNormal);
            float4 grassColor = TriplanarTexture(_GrassTex, IN.worldPos, IN.worldNormal);
            float4 rockColor = TriplanarTexture(_RockTex, IN.worldPos, IN.worldNormal);
            float4 snowColor = TriplanarTexture(_SnowTex, IN.worldPos, IN.worldNormal);
            
            // Oblicz wagi blendingu
            float waterBlend = 1.0 - HeightBlend(height, _WaterHeight, _BlendStrength);
            float sandBlend = HeightBlend(height, _WaterHeight, _BlendStrength) * 
                             (1.0 - HeightBlend(height, _SandHeight, _BlendStrength));
            float grassBlend = HeightBlend(height, _SandHeight, _BlendStrength) * 
                              (1.0 - HeightBlend(height, _GrassHeight, _BlendStrength));
            float rockBlend = HeightBlend(height, _GrassHeight, _BlendStrength) * 
                             (1.0 - HeightBlend(height, _RockHeight, _BlendStrength));
            float snowBlend = HeightBlend(height, _RockHeight, _BlendStrength);
            
            // Zblenduj kolory
            float4 finalColor = waterColor * waterBlend +
                               sandColor * sandBlend +
                               grassColor * grassBlend +
                               rockColor * rockBlend +
                               snowColor * snowBlend;
            
            o.Albedo = finalColor.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = 1.0;
        }
        ENDCG
    }
    
    FallBack "Diffuse"
}
