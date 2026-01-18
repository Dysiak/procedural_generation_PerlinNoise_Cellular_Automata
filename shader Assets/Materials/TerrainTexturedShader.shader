Shader "Custom/TerrainTexturedSimple"
{
    Properties
    {
        _WaterTex ("Water Texture", 2D) = "white" {}
        _SandTex ("Sand Texture", 2D) = "white" {}
        _GrassTex ("Grass Texture", 2D) = "white" {}
        _RockTex ("Rock Texture", 2D) = "white" {}
        _SnowTex ("Snow Texture", 2D) = "white" {}
        
        _TextureScale ("Texture Tiling", Float) = 10.0
        _Glossiness ("Smoothness", Range(0,1)) = 0.2
        _Metallic ("Metallic", Range(0,1)) = 0.0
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
        
        float _TextureScale;
        half _Glossiness;
        half _Metallic;

        struct Input
        {
            float3 worldPos;
            float4 color : COLOR;
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            // UV bazuj¹ce na pozycji œwiata
            float2 uv = IN.worldPos.xz * _TextureScale * 0.01;
            
            // Pobierz wysokoœæ z vertex color (0-1)
            float height = IN.color.r;
            
            // Sample tekstur
            fixed4 waterCol = tex2D(_WaterTex, uv);
            fixed4 sandCol = tex2D(_SandTex, uv);
            fixed4 grassCol = tex2D(_GrassTex, uv);
            fixed4 rockCol = tex2D(_RockTex, uv);
            fixed4 snowCol = tex2D(_SnowTex, uv);
            
            // Height-based blending
            // Woda: 0.0 - 0.25
            float waterWeight = 1.0 - smoothstep(0.2, 0.25, height);
            
            // Piasek: 0.25 - 0.35
            float sandWeight = smoothstep(0.2, 0.3, height) * (1.0 - smoothstep(0.3, 0.35, height));
            
            // Trawa: 0.35 - 0.65
            float grassWeight = smoothstep(0.35, 0.5, height) * (1.0 - smoothstep(0.6, 0.65, height));
            
            // Ska³y: 0.65 - 0.9
            float rockWeight = smoothstep(0.65, 0.75, height) * (1.0 - smoothstep(0.85, 0.9, height));
            
            // Œnieg: 0.9 - 1.0
            float snowWeight = smoothstep(0.9, 1.0, height);
            
            // Normalizuj wagi
            float totalWeight = waterWeight + sandWeight + grassWeight + rockWeight + snowWeight + 0.001;
            waterWeight /= totalWeight;
            sandWeight /= totalWeight;
            grassWeight /= totalWeight;
            rockWeight /= totalWeight;
            snowWeight /= totalWeight;
            
            // Blend tekstur
            fixed4 finalColor = 
                waterCol * waterWeight +
                sandCol * sandWeight +
                grassCol * grassWeight +
                rockCol * rockWeight +
                snowCol * snowWeight;
            
            o.Albedo = finalColor.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = 1.0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}