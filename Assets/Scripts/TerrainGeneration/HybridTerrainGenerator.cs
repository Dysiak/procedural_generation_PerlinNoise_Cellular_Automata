using UnityEngine;

/// <summary>
/// HYBRYDOWY generator łączący Perlin Noise i Cellular Automata.
/// Perlin tworzy płynne wzgórza, a CA dodaje organiczne szczegóły, jaskinie i klipy.
/// </summary>
public class HybridTerrainGenerator : MonoBehaviour
{
    [Header("Position")]
    [Tooltip("Centrum terenu w świecie - użyj do rozstawienia terenów obok siebie")]
    public Vector3 centerPosition = Vector3.zero;

    [Header("Grid Settings")]
    public int width = 150;
    public int depth = 150;

    [Header("🌊 PERLIN NOISE - Podstawowe wzgórza")]
    [Tooltip("Włącz warstwę Perlin Noise")]
    public bool usePerlinNoise = true;

    [Range(10f, 100f)]
    public float perlinScale = 40f;

    [Range(0f, 50f)]
    public float perlinHeightMultiplier = 20f;

    [Range(1, 6)]
    public int perlinOctaves = 3;

    [Range(0f, 1f)]
    public float perlinPersistence = 0.5f;

    [Range(1f, 4f)]
    public float perlinLacunarity = 2f;

    [Header("🔲 CELLULAR AUTOMATA - Organiczne detale")]
    [Tooltip("Włącz warstwę Cellular Automata")]
    public bool useCellularAutomata = true;

    [Tooltip("Wpływ CA na finalną wysokość (0=brak, 1=pełny)")]
    [Range(0f, 1f)]
    public float caInfluence = 0.6f;

    [Tooltip("Szansa że komórka CA będzie wypełniona")]
    [Range(0f, 100f)]
    public float caFillPercent = 45f;

    [Range(1, 8)]
    public int caSmoothIterations = 4;

    [Range(0, 8)]
    public int caWallThreshold = 4;

    [Tooltip("Wysokość którą dodaje CA do terenu")]
    [Range(0f, 30f)]
    public float caHeightBoost = 15f;

    [Header("🎨 Blending Mode")]
    [Tooltip("Jak łączyć Perlin i CA")]
    public BlendMode blendMode = BlendMode.Multiply;

    public enum BlendMode
    {
        Add,        // Perlin + CA
        Multiply,   // Perlin * CA (CA jako maska)
        Max,        // Max(Perlin, CA)
        Overlay     // CA nakłada się na Perlin gdzie są ściany
    }

    [Header("🎯 Advanced Features")]
    [Tooltip("Wymuś płaskie dno (poziom wody)")]
    public bool flattenBottom = true;

    [Range(0f, 20f)]
    public float waterLevel = 5f;

    [Tooltip("Wygładź finalne wysokości")]
    [Range(0, 3)]
    public int finalSmoothPasses = 1;

    [Header("🎨 Visualization")]
    public Gradient terrainGradient;

    public Material terrainMaterial;

    [Header("🌱 Seed")]
    public int seed = 0;

    [Header("⚡ Performance")]
    public bool skipCollider = false;

    [Range(1, 3)]
    public int lodMultiplier = 2;

    // Private
    private int[,] caMap;
    private float[,] heightMap;
    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private MeshCollider meshCollider;

    void Start()
    {
        if (terrainGradient == null)
        {
            terrainGradient = CreateDefaultGradient();
        }

        SetupComponents();
        GenerateTerrain();
    }

    void SetupComponents()
    {
        meshFilter = GetComponent<MeshFilter>();
        if (meshFilter == null)
            meshFilter = gameObject.AddComponent<MeshFilter>();

        meshRenderer = GetComponent<MeshRenderer>();
        if (meshRenderer == null)
            meshRenderer = gameObject.AddComponent<MeshRenderer>();

        if (!skipCollider)
        {
            meshCollider = GetComponent<MeshCollider>();
            if (meshCollider == null)
                meshCollider = gameObject.AddComponent<MeshCollider>();
        }

        if (terrainMaterial != null)
        {
            meshRenderer.material = terrainMaterial;
        }
        else
        {
            meshRenderer.material = CreateVertexColorMaterial();
        }
    }

    [ContextMenu("Generate Terrain")]
    public void GenerateTerrain()
    {
        float startTime = Time.realtimeSinceStartup;

        int effectiveWidth = width * lodMultiplier;
        int effectiveDepth = depth * lodMultiplier;

        heightMap = new float[effectiveWidth, effectiveDepth];

        System.Random prng = new System.Random(seed);
        Vector2 perlinOffset = new Vector2(
            prng.Next(-100000, 100000),
            prng.Next(-100000, 100000)
        );

        // 1️⃣ GENERUJ PERLIN NOISE
        float[,] perlinHeights = null;
        if (usePerlinNoise)
        {
            perlinHeights = GeneratePerlinHeightMap(effectiveWidth, effectiveDepth, perlinOffset);
        }

        // 2️⃣ GENERUJ CELLULAR AUTOMATA
        float[,] caHeights = null;
        if (useCellularAutomata)
        {
            GenerateCellularAutomataMap(effectiveWidth, effectiveDepth);
            caHeights = ConvertCAToHeightMap(effectiveWidth, effectiveDepth);
        }

        // 3️⃣ POŁĄCZ OBA ALGORYTMY
        for (int x = 0; x < effectiveWidth; x++)
        {
            for (int z = 0; z < effectiveDepth; z++)
            {
                float finalHeight = 0f;

                if (usePerlinNoise && useCellularAutomata)
                {
                    float perlinH = perlinHeights[x, z];
                    float caH = caHeights[x, z];

                    switch (blendMode)
                    {
                        case BlendMode.Add:
                            finalHeight = perlinH + caH * caInfluence;
                            break;

                        case BlendMode.Multiply:
                            // CA jako maska - gdzie jest 0, usuwa teren (jaskinie!)
                            float caMask = caMap[x, z] == 0 ? 0f : 1f;
                            finalHeight = perlinH * Mathf.Lerp(1f, caMask, caInfluence);
                            break;

                        case BlendMode.Max:
                            finalHeight = Mathf.Max(perlinH, caH * caInfluence);
                            break;

                        case BlendMode.Overlay:
                            if (caMap[x, z] == 1)
                            {
                                finalHeight = Mathf.Lerp(perlinH, perlinH + caH, caInfluence);
                            }
                            else
                            {
                                finalHeight = perlinH;
                            }
                            break;
                    }
                }
                else if (usePerlinNoise)
                {
                    finalHeight = perlinHeights[x, z];
                }
                else if (useCellularAutomata)
                {
                    finalHeight = caHeights[x, z];
                }

                // Płaskie dno
                if (flattenBottom && finalHeight < waterLevel)
                {
                    finalHeight = waterLevel;
                }

                heightMap[x, z] = finalHeight;
            }
        }

        // 4️⃣ WYGŁADŹ
        for (int pass = 0; pass < finalSmoothPasses; pass++)
        {
            heightMap = SmoothHeightMap(heightMap, effectiveWidth, effectiveDepth);
        }

        // 5️⃣ STWÓRZ MESH
        Mesh mesh = GenerateMesh(effectiveWidth, effectiveDepth);
        meshFilter.mesh = mesh;

        if (!skipCollider && meshCollider != null)
        {
            meshCollider.sharedMesh = mesh;
        }

        float generationTime = (Time.realtimeSinceStartup - startTime) * 1000f;

        Debug.Log($"🔥 HYBRID Terrain Generated!\n" +
                  $"Size: {effectiveWidth}x{effectiveDepth}\n" +
                  $"Perlin: {(usePerlinNoise ? "ON" : "OFF")}\n" +
                  $"Cellular Automata: {(useCellularAutomata ? "ON" : "OFF")}\n" +
                  $"Blend Mode: {blendMode}\n" +
                  $"Generation time: {generationTime:F2}ms");
    }

    float[,] GeneratePerlinHeightMap(int w, int d, Vector2 offset)
    {
        float[,] heights = new float[w, d];

        for (int x = 0; x < w; x++)
        {
            for (int z = 0; z < d; z++)
            {
                float amplitude = 1f;
                float frequency = 1f;
                float noiseHeight = 0f;

                for (int i = 0; i < perlinOctaves; i++)
                {
                    float sampleX = (x + offset.x) / width * perlinScale * frequency;
                    float sampleZ = (z + offset.y) / depth * perlinScale * frequency;

                    float perlinValue = Mathf.PerlinNoise(sampleX, sampleZ) * 2f - 1f;
                    noiseHeight += perlinValue * amplitude;

                    amplitude *= perlinPersistence;
                    frequency *= perlinLacunarity;
                }

                heights[x, z] = noiseHeight * perlinHeightMultiplier;
            }
        }

        return heights;
    }

    void GenerateCellularAutomataMap(int w, int d)
    {
        caMap = new int[w, d];
        System.Random prng = new System.Random(seed + 12345);

        // Inicjalizacja
        for (int x = 0; x < w; x++)
        {
            for (int z = 0; z < d; z++)
            {
                caMap[x, z] = (prng.Next(0, 100) < caFillPercent) ? 1 : 0;
            }
        }

        // Smooth iterations
        for (int i = 0; i < caSmoothIterations; i++)
        {
            int[,] newMap = new int[w, d];

            for (int x = 0; x < w; x++)
            {
                for (int z = 0; z < d; z++)
                {
                    int neighbors = GetCANeighborCount(x, z, w, d);
                    newMap[x, z] = neighbors >= caWallThreshold ? 1 : 0;
                }
            }

            caMap = newMap;
        }
    }

    int GetCANeighborCount(int x, int z, int w, int d)
    {
        int count = 0;

        for (int nx = x - 1; nx <= x + 1; nx++)
        {
            for (int nz = z - 1; nz <= z + 1; nz++)
            {
                if (nx == x && nz == z) continue;

                if (nx < 0 || nx >= w || nz < 0 || nz >= d)
                {
                    count++;
                }
                else if (caMap[nx, nz] == 1)
                {
                    count++;
                }
            }
        }

        return count;
    }

    float[,] ConvertCAToHeightMap(int w, int d)
    {
        float[,] heights = new float[w, d];
        System.Random prng = new System.Random(seed + 9999);

        for (int x = 0; x < w; x++)
        {
            for (int z = 0; z < d; z++)
            {
                if (caMap[x, z] == 1)
                {
                    float variation = ((float)prng.NextDouble() - 0.5f) * 3f;
                    heights[x, z] = caHeightBoost + variation;
                }
                else
                {
                    heights[x, z] = 0f;
                }
            }
        }

        return heights;
    }

    float[,] SmoothHeightMap(float[,] original, int w, int d)
    {
        float[,] smoothed = new float[w, d];

        for (int x = 0; x < w; x++)
        {
            for (int z = 0; z < d; z++)
            {
                float sum = 0f;
                int count = 0;

                for (int nx = x - 1; nx <= x + 1; nx++)
                {
                    for (int nz = z - 1; nz <= z + 1; nz++)
                    {
                        if (nx >= 0 && nx < w && nz >= 0 && nz < d)
                        {
                            sum += original[nx, nz];
                            count++;
                        }
                    }
                }

                smoothed[x, z] = sum / count;
            }
        }

        return smoothed;
    }

    Mesh GenerateMesh(int w, int d)
    {
        Mesh mesh = new Mesh();
        mesh.name = "Hybrid Terrain";

        if (w * d > 65535)
        {
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        }

        float xScale = (float)width / w;
        float zScale = (float)depth / d;

        Vector3[] vertices = new Vector3[w * d];
        Vector2[] uv = new Vector2[w * d];
        Color[] colors = new Color[w * d];

        float minHeight = float.MaxValue;
        float maxHeight = float.MinValue;

        for (int z = 0; z < d; z++)
        {
            for (int x = 0; x < w; x++)
            {
                int idx = z * w + x;
                float h = heightMap[x, z];

                if (h < minHeight) minHeight = h;
                if (h > maxHeight) maxHeight = h;

                // Dodaj centerPosition do każdego wierzchołka
                vertices[idx] = new Vector3(x * xScale, h, z * zScale) + centerPosition;
                uv[idx] = new Vector2((float)x / w, (float)z / d);
            }
        }

        // Kolory
        for (int i = 0; i < vertices.Length; i++)
        {
            float t = Mathf.InverseLerp(minHeight, maxHeight, vertices[i].y);
            colors[i] = terrainGradient.Evaluate(t);
        }

        // Triangles
        int[] triangles = new int[(w - 1) * (d - 1) * 6];
        int triIndex = 0;

        for (int z = 0; z < d - 1; z++)
        {
            for (int x = 0; x < w - 1; x++)
            {
                int bottomLeft = z * w + x;
                int bottomRight = bottomLeft + 1;
                int topLeft = (z + 1) * w + x;
                int topRight = topLeft + 1;

                triangles[triIndex++] = bottomLeft;
                triangles[triIndex++] = topLeft;
                triangles[triIndex++] = bottomRight;

                triangles[triIndex++] = bottomRight;
                triangles[triIndex++] = topLeft;
                triangles[triIndex++] = topRight;
            }
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uv;
        mesh.colors = colors;

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }

    Material CreateVertexColorMaterial()
    {
        Shader shader = Shader.Find("Custom/VertexColorLit");
        if (shader == null) shader = Shader.Find("Legacy Shaders/VertexLit");
        if (shader == null) shader = Shader.Find("Standard");

        Material mat = new Material(shader);
        if (shader.name.Contains("Standard") || shader.name.Contains("VertexColorLit"))
        {
            mat.SetFloat("_Glossiness", 0.2f);
            mat.SetFloat("_Metallic", 0f);
        }

        return mat;
    }

    static Gradient CreateDefaultGradient()
    {
        Gradient gradient = new Gradient();

        GradientColorKey[] colorKeys = new GradientColorKey[6];
        colorKeys[0] = new GradientColorKey(new Color(0.1f, 0.3f, 0.6f), 0.0f);   // Woda
        colorKeys[1] = new GradientColorKey(new Color(0.9f, 0.8f, 0.4f), 0.3f);   // Plaża
        colorKeys[2] = new GradientColorKey(new Color(0.2f, 0.6f, 0.2f), 0.5f);   // Trawa
        colorKeys[3] = new GradientColorKey(new Color(0.4f, 0.35f, 0.3f), 0.75f); // Kamienie
        colorKeys[4] = new GradientColorKey(new Color(0.5f, 0.5f, 0.5f), 0.9f);   // Skały
        colorKeys[5] = new GradientColorKey(Color.white, 1.0f);                    // Śnieg

        GradientAlphaKey[] alphaKeys = new GradientAlphaKey[2];
        alphaKeys[0] = new GradientAlphaKey(1f, 0f);
        alphaKeys[1] = new GradientAlphaKey(1f, 1f);

        gradient.SetKeys(colorKeys, alphaKeys);
        return gradient;
    }

    [ContextMenu("Randomize Seed")]
    void RandomizeSeed()
    {
        seed = Random.Range(0, 999999);
        GenerateTerrain();
    }

#if UNITY_EDITOR
    [ContextMenu("Save Mesh As Asset")]
    void SaveMeshAsAsset()
    {
        if (meshFilter == null || meshFilter.sharedMesh == null)
        {
            Debug.LogError("No mesh to save!");
            return;
        }

        string path = $"Assets/HybridTerrain_Seed{seed}.asset";
        UnityEditor.AssetDatabase.CreateAsset(meshFilter.sharedMesh, path);
        UnityEditor.AssetDatabase.SaveAssets();
        Debug.Log($"Mesh saved to: {path}");
    }
#endif
}
