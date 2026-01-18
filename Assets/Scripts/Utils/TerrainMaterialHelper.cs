using UnityEngine;
using UnityEditor;

/// <summary>
/// Helper do tworzenia materiałów dla terenu proceduralnego.
/// Tools -> Procedural Terrain -> Create Terrain Materials
/// </summary>
public static class TerrainMaterialHelper
{
#if UNITY_EDITOR
    [MenuItem("Tools/Procedural Terrain/Create Vertex Color Material")]
    public static void CreateVertexColorMaterial()
    {
        // Znajdź shader
        Shader shader = Shader.Find("Custom/VertexColorLit");
        
        if (shader == null)
        {
            Debug.LogError("❌ Shader 'Custom/VertexColorLit' nie znaleziony! Czy plik VertexColorLit.shader istnieje?");
            return;
        }

        // Stwórz materiał
        Material material = new Material(shader);
        material.name = "VertexColorTerrain";
        material.SetFloat("_Glossiness", 0.2f);
        material.SetFloat("_Metallic", 0f);

        // Zapisz
        string path = "Assets/Materials/VertexColorTerrain.mat";
        
        // Stwórz folder jeśli nie istnieje
        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }

        AssetDatabase.CreateAsset(material, path);
        AssetDatabase.SaveAssets();

        // Zaznacz
        Selection.activeObject = material;
        EditorGUIUtility.PingObject(material);

        Debug.Log($"✅ Materiał Vertex Color stworzony: {path}");
    }

    [MenuItem("Tools/Procedural Terrain/Create Textured Material (with default textures)")]
    public static void CreateTexturedMaterial()
    {
        // Znajdź PROSTY shader (nie triplanar)
        Shader shader = Shader.Find("Custom/TerrainSimpleBlend");
        
        if (shader == null)
        {
            Debug.LogError("❌ Shader 'Custom/TerrainSimpleBlend' nie znaleziony! Czy plik TerrainSimpleBlend.shader istnieje?");
            return;
        }

        // Stwórz materiał
        Material material = new Material(shader);
        material.name = "TexturedTerrain";

        // Ustaw domyślne parametry
        material.SetFloat("_MinHeight", -10f);
        material.SetFloat("_MaxHeight", 20f);
        material.SetFloat("_TextureScale", 0.05f);
        material.SetFloat("_Glossiness", 0.2f);
        
        // Ustaw kolory (fallback)
        material.SetColor("_WaterColor", new Color(0.2f, 0.4f, 0.8f));
        material.SetColor("_SandColor", new Color(0.9f, 0.8f, 0.5f));
        material.SetColor("_GrassColor", new Color(0.3f, 0.6f, 0.2f));
        material.SetColor("_RockColor", new Color(0.5f, 0.5f, 0.5f));
        material.SetColor("_SnowColor", Color.white);

        // Stwórz folder dla tekstur
        if (!AssetDatabase.IsValidFolder("Assets/Textures"))
        {
            AssetDatabase.CreateFolder("Assets", "Textures");
        }

        // Stwórz proste tekstury proceduralne jako placeholder i ZAPISZ
        CreateAndSaveTexture(material, "_WaterTex", "Water", new Color(0.2f, 0.4f, 0.8f));
        CreateAndSaveTexture(material, "_SandTex", "Sand", new Color(0.9f, 0.8f, 0.5f));
        CreateAndSaveTexture(material, "_GrassTex", "Grass", new Color(0.3f, 0.6f, 0.2f));
        CreateAndSaveTexture(material, "_RockTex", "Rock", new Color(0.5f, 0.5f, 0.5f));
        CreateAndSaveTexture(material, "_SnowTex", "Snow", Color.white);

        // Zapisz
        string path = "Assets/Materials/TexturedTerrain.mat";
        
        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }

        AssetDatabase.CreateAsset(material, path);
        AssetDatabase.SaveAssets();

        Selection.activeObject = material;
        EditorGUIUtility.PingObject(material);

        Debug.Log($"✅ Materiał Textured stworzony: {path}\n" +
                  "💡 Materiał używa prostych kolorów jako fallback!\n" +
                  "💡 Możesz przypisać własne tekstury w Inspectorze dla lepszych efektów!\n" +
                  "💡 Dostosuj Min/Max Height do swojego terenu!");
    }

    static void CreateAndSaveTexture(Material mat, string propertyName, string textureName, Color color)
    {
        string path = $"Assets/Textures/Terrain_{textureName}.png";
        
        // Sprawdź czy tekstura już istnieje
        Texture2D existingTex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existingTex != null)
        {
            mat.SetTexture(propertyName, existingTex);
            return;
        }

        // Stwórz teksturę 64x64 z noise
        Texture2D tex = new Texture2D(64, 64, TextureFormat.RGB24, true);
        
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                // Dodaj Perlin noise dla tekstury
                float noise = Mathf.PerlinNoise(x * 0.1f, y * 0.1f) * 0.2f - 0.1f;
                Color pixelColor = new Color(
                    Mathf.Clamp01(color.r + noise),
                    Mathf.Clamp01(color.g + noise),
                    Mathf.Clamp01(color.b + noise)
                );
                tex.SetPixel(x, y, pixelColor);
            }
        }
        
        tex.Apply();
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;

        // ZAPISZ jako PNG
        byte[] pngData = tex.EncodeToPNG();
        System.IO.File.WriteAllBytes(path, pngData);
        
        // Odśwież asset database
        AssetDatabase.Refresh();
        
        // Załaduj zapisaną teksturę
        Texture2D savedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        
        // Ustaw import settings
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        mat.SetTexture(propertyName, savedTex);
        
        Debug.Log($"📄 Tekstura zapisana: {path}");
    }

    [MenuItem("Tools/Procedural Terrain/Apply Material to InfiniteTerrainManager")]
    public static void ApplyMaterialToManager()
    {
        InfiniteTerrainManager manager = Object.FindObjectOfType<InfiniteTerrainManager>();
        
        if (manager == null)
        {
            Debug.LogError("❌ Nie znaleziono InfiniteTerrainManager w scenie!");
            return;
        }

        // Szukaj materiału
        Material material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/VertexColorTerrain.mat");
        
        if (material == null)
        {
            material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/TexturedTerrain.mat");
        }

        if (material == null)
        {
            Debug.LogError("❌ Nie znaleziono żadnego materiału! Stwórz go najpierw.");
            return;
        }

        manager.terrainMaterial = material;
        EditorUtility.SetDirty(manager);

        Debug.Log($"✅ Materiał '{material.name}' przypisany do InfiniteTerrainManager!\n" +
                  "💡 Kliknij Force Regenerate żeby zobaczyć efekt.");
    }
#endif
}
