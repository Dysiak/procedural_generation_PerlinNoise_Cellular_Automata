using UnityEngine;

public class SimpleTerrainGenerator : MonoBehaviour
{
///     [Header("Position")]
    [Tooltip("Centrum terenu w świecie - użyj do rozstawienia terenów obok siebie")]
    public Vector3 centerPosition = Vector3.zero;

    [Header("Basic Terrain Settings")]
    [Tooltip("Szerokość terenu w jednostkach")]
    public int width = 200;

    [Tooltip("Głębokość terenu w jednostkach")]
    public int depth = 150;

    [Tooltip("Skala szumu - większa wartość = większe formy")]
    public float scale = 40f;

    [Tooltip("Maksymalna wysokość terenu")]
    public float heightMultiplier = 40f;

    [Header("Mesh Quality")]
    [Tooltip("Mnożnik szczegółowości - wyższy = więcej wierzchołków")]
    [Range(1, 4)]
    public int lodMultiplier = 3;

    [Header("Fractal Noise (Octaves)")]
    [Tooltip("Liczba warstw szumu - więcej = więcej detali")]
    [Range(1, 8)]
    public int octaves = 4;

    [Tooltip("Jak szybko maleje amplituda - niższa = płynniejszy teren")]
    [Range(0f, 1f)]
    public float persistence = 0.5f;

    [Tooltip("Jak szybko rośnie częstotliwość")]
    [Range(1f, 4f)]
    public float lacunarity = 2f;

    [Header("Domain Warping")]
    [Tooltip("Włącz domain warping dla bardziej organicznych kształtów")]
    public bool enableDomainWarping = false;

    [Tooltip("Siła zakrzywienia przestrzeni - wyższe = bardziej zdeformowany teren")]
    [Range(0f, 20f)]
    public float warpStrength = 5f;

    [Tooltip("Skala warping noise - niższa = większe zaburzenia")]
    [Range(0.001f, 0.1f)]
    public float warpScale = 0.01f;

    [Header("Ridged Multifractal")]
    [Tooltip("Włącz ridged multifractal dla ostrych szczytów i kanionów")]
    public bool enableRidgedMultifractal = false;

    [Tooltip("Ostrość szczytów - wyższe = bardziej ostre")]
    [Range(1f, 5f)]
    public float ridgePower = 3f;

    [Tooltip("Jak mocno ridged wpływa na teren (0 = brak, 1 = pełen efekt)")]
    [Range(0f, 1f)]
    public float ridgedBlend = 1f;

    [Header("Smoothing")]
    [Tooltip("Liczba przejść wygładzania (0 = wyłączone)")]
    [Range(0, 5)]
    public int smoothingPasses = 1;

    [Header("Terrain Colors")]
    [Tooltip("Gradient kolorów bazujący na wysokości (0=najniżej, 1=najwyżej)")]
    public Gradient terrainColorGradient = CreateDefaultGradient();

    [Tooltip("Dodaj losowy szum do kolorów dla większej różnorodności")]
    public bool enableColorNoise = true;

    [Tooltip("Siła szumu kolorów (0 = brak, 1 = mocny efekt)")]
    [Range(0f, 0.3f)]
    public float colorNoiseStrength = 0.05f;

    [Tooltip("Skala szumu kolorów - mniejsza = większe plamy")]
    [Range(0.01f, 1f)]
    public float colorNoiseScale = 0.1f;

    [Header("Seed")]
    [Tooltip("Seed dla generatora - zmiana daje inny teren")]
    public int seed = 0;

    [Tooltip("Offset w przestrzeni szumu")]
    public Vector2 offset = Vector2.zero;

    [Header("Visuals")]
    public Material terrainMaterial;

    [Header("Textures (opcjonalne - dla custom shadera)")]
    public Texture2D waterTexture;
    public Texture2D sandTexture;
    public Texture2D grassTexture;
    public Texture2D rockTexture;
    public Texture2D snowTexture;

    [Header("Performance")]
    [Tooltip("Jeśli true, nie generuje kolizji (szybsze)")]
    public bool skipCollider = false;

    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private MeshCollider meshCollider;

    void Start()
    {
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

        // Ustaw materiał
        if (terrainMaterial != null)
        {
            meshRenderer.material = terrainMaterial;

            // Jeśli materiał ma shader z teksturami, przypisz je
            if (terrainMaterial.shader.name.Contains("TerrainTextured"))
            {
                if (waterTexture != null) terrainMaterial.SetTexture("_WaterTex", waterTexture);
                if (sandTexture != null) terrainMaterial.SetTexture("_SandTex", sandTexture);
                if (grassTexture != null) terrainMaterial.SetTexture("_GrassTex", grassTexture);
                if (rockTexture != null) terrainMaterial.SetTexture("_RockTex", rockTexture);
                if (snowTexture != null) terrainMaterial.SetTexture("_SnowTex", snowTexture);
            }
        }
        else
        {
            // Stwórz materiał ze Standard shader + oświetlenie + vertex colors
            meshRenderer.material = CreateVertexColorMaterial();
        }
    }

    [ContextMenu("Generate Terrain")]
    public void GenerateTerrain()
    {
        float startTime = Time.realtimeSinceStartup;

        Mesh mesh = new Mesh();
        mesh.name = "Procedural Terrain";

        // Oblicz rzeczywist� rozdzielczo��
        int effectiveWidth = width * lodMultiplier;
        int effectiveDepth = depth * lodMultiplier;

        // Dla większych terenów użyj 32-bit index format
        if (effectiveWidth * effectiveDepth > 65535)
        {
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        }

        // 1. GENERUJ WIERZCHOŁKI
        Vector3[] vertices = new Vector3[effectiveWidth * effectiveDepth];
        Vector2[] uv = new Vector2[effectiveWidth * effectiveDepth];
        Color[] colors = new Color[effectiveWidth * effectiveDepth];

        // Losowy offset je�li seed != 0
        System.Random prng = new System.Random(seed);
        Vector2 seedOffset = new Vector2(
            prng.Next(-100000, 100000),
            prng.Next(-100000, 100000)
        );

        float minHeight = float.MaxValue;
        float maxHeight = float.MinValue;

        // Skala dla prawidłowej wielkości mesh
        float xScale = (float)width / effectiveWidth;
        float zScale = (float)depth / effectiveDepth;

        // Oblicz surowe wysokości
        float[] rawHeights = new float[effectiveWidth * effectiveDepth];

        for (int z = 0; z < effectiveDepth; z++)
        {
            for (int x = 0; x < effectiveWidth; x++)
            {
                int vertexIndex = z * effectiveWidth + x;
                float xPos = x * xScale;
                float zPos = z * zScale;

                rawHeights[vertexIndex] = CalculateHeight(xPos, zPos, seedOffset);
            }
        }

        // Wygładzanie (opcjonalne)
        float[] smoothedHeights = new float[effectiveWidth * effectiveDepth];
        System.Array.Copy(rawHeights, smoothedHeights, rawHeights.Length);

        for (int pass = 0; pass < smoothingPasses; pass++)
        {
            float[] tempHeights = new float[effectiveWidth * effectiveDepth];

            for (int z = 0; z < effectiveDepth; z++)
            {
                for (int x = 0; x < effectiveWidth; x++)
                {
                    int idx = z * effectiveWidth + x;
                    tempHeights[idx] = SmoothHeight(smoothedHeights, x, z, effectiveWidth, effectiveDepth);
                }
            }

            smoothedHeights = tempHeights;
        }

        // Użyj smoothedHeights do tworzenia wierzchołków
        for (int z = 0; z < effectiveDepth; z++)
        {
            for (int x = 0; x < effectiveWidth; x++)
            {
                int vertexIndex = z * effectiveWidth + x;
                float height = smoothedHeights[vertexIndex];

                if (height < minHeight) minHeight = height;
                if (height > maxHeight) maxHeight = height;

                // Dodaj centerPosition do każdego wierzchołka
                vertices[vertexIndex] = new Vector3(x * xScale, height, z * zScale) + centerPosition;
                uv[vertexIndex] = new Vector2((float)x / effectiveWidth, (float)z / effectiveDepth);
            }
        }

        // 2. KOLORUJ - użyj gradientu + opcjonalny szum
        for (int i = 0; i < vertices.Length; i++)
        {
            float normalizedHeight = Mathf.InverseLerp(minHeight, maxHeight, vertices[i].y);

            // Dodaj subtle noise do wysokości dla różnorodności kolorów
            float heightForColor = normalizedHeight;

            if (enableColorNoise)
            {
                float noiseX = vertices[i].x * colorNoiseScale;
                float noiseZ = vertices[i].z * colorNoiseScale;
                float noise = Mathf.PerlinNoise(noiseX + seedOffset.x * 0.001f, noiseZ + seedOffset.y * 0.001f);

                // Przekształć noise z [0,1] do [-1,1] i zastosuj strength
                noise = (noise - 0.5f) * 2f * colorNoiseStrength;
                heightForColor = Mathf.Clamp01(normalizedHeight + noise);
            }

            // Użyj gradientu do obliczenia koloru
            colors[i] = terrainColorGradient.Evaluate(heightForColor);
        }

        // 3. GENERUJ TRÓJKĄTY
        int[] triangles = new int[(effectiveWidth - 1) * (effectiveDepth - 1) * 6];
        int triangleIndex = 0;

        for (int z = 0; z < effectiveDepth - 1; z++)
        {
            for (int x = 0; x < effectiveWidth - 1; x++)
            {
                int bottomLeft = z * effectiveWidth + x;
                int bottomRight = bottomLeft + 1;
                int topLeft = (z + 1) * effectiveWidth + x;
                int topRight = topLeft + 1;

                // Pierwszy trójkąt
                triangles[triangleIndex] = bottomLeft;
                triangles[triangleIndex + 1] = topLeft;
                triangles[triangleIndex + 2] = bottomRight;

                // Drugi trójkąt
                triangles[triangleIndex + 3] = bottomRight;
                triangles[triangleIndex + 4] = topLeft;
                triangles[triangleIndex + 5] = topRight;

                triangleIndex += 6;
            }
        }

        // 4. PRZYPISZ DO MESH
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uv;
        mesh.colors = colors;

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        meshFilter.mesh = mesh;

        // 5. KOLIZJE
        if (!skipCollider && meshCollider != null)
        {
            // ZABEZPIECZENIE: sprawd� czy mesh nie ma NaN
            bool hasInvalidVertices = false;
            for (int i = 0; i < vertices.Length; i++)
            {
                if (float.IsNaN(vertices[i].y) || float.IsInfinity(vertices[i].y))
                {
                    Debug.LogError($"Invalid vertex at index {i}: {vertices[i]}");
                    vertices[i].y = 0f;
                    hasInvalidVertices = true;
                }
            }

            if (hasInvalidVertices)
            {
                Debug.LogWarning("Mesh had invalid vertices - they were fixed to y=0");
                mesh.vertices = vertices;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
            }

            meshCollider.sharedMesh = mesh;
        }

        float generationTime = (Time.realtimeSinceStartup - startTime) * 1000f;

        Debug.Log($"??? Terrain generated!\n" +
                  $"Resolution: {effectiveWidth}x{effectiveDepth}\n" +
                  $"Vertices: {vertices.Length:N0}\n" +
                  $"Triangles: {triangles.Length / 3:N0}\n" +
                  $"Height range: {minHeight:F2} to {maxHeight:F2}\n" +
                  $"Generation time: {generationTime:F2}ms\n" +
                  $"Smoothing passes: {smoothingPasses}\n" +
                  $"Color noise: {(enableColorNoise ? "ON" : "OFF")}\n" +
                  $"Domain Warping: {(enableDomainWarping ? "ON" : "OFF")}\n" +
                  $"Ridged Multifractal: {(enableRidgedMultifractal ? "ON" : "OFF")}");
    }

    float CalculateHeight(float x, float z, Vector2 seedOffset)
    {
        float xCoord = x;
        float zCoord = z;

        // DOMAIN WARPING
        if (enableDomainWarping)
        {
            float warpOffsetX = seedOffset.x * 0.1f;
            float warpOffsetZ = seedOffset.y * 0.1f;

            float warpX = Mathf.PerlinNoise(Mathf.Abs((x + warpOffsetX) * warpScale), Mathf.Abs((z + warpOffsetZ) * warpScale)) * warpStrength;
            float warpZ = Mathf.PerlinNoise(Mathf.Abs((x + warpOffsetX + 1000) * warpScale), Mathf.Abs((z + warpOffsetZ + 1000) * warpScale)) * warpStrength;

            xCoord += warpX;
            zCoord += warpZ;
        }

        float amplitude = 1f;
        float frequency = 1f;
        float noiseHeight = 0f;
        float maxPossibleHeight = 0f;

        for (int i = 0; i < octaves; i++)
        {
            float sampleX = (xCoord + offset.x + seedOffset.x) / width * scale * frequency;
            float sampleZ = (zCoord + offset.y + seedOffset.y) / depth * scale * frequency;

            sampleX = Mathf.Abs(sampleX);
            sampleZ = Mathf.Abs(sampleZ);

            float perlinValue;

            if (enableRidgedMultifractal)
            {
                float perlinRaw = Mathf.PerlinNoise(sampleX, sampleZ);
                perlinValue = 1f - Mathf.Abs(perlinRaw * 2f - 1f);
                perlinValue = Mathf.Clamp01(perlinValue);
                perlinValue = Mathf.Pow(perlinValue, ridgePower);

                if (ridgedBlend < 1f)
                {
                    float normalPerlin = Mathf.PerlinNoise(sampleX, sampleZ) * 2f - 1f;
                    perlinValue = Mathf.Lerp(normalPerlin, perlinValue, ridgedBlend);
                }
            }
            else
            {
                perlinValue = Mathf.PerlinNoise(sampleX, sampleZ) * 2f - 1f;
            }

            if (float.IsNaN(perlinValue) || float.IsInfinity(perlinValue))
            {
                Debug.LogWarning($"NaN detected at octave {i}, coords ({sampleX}, {sampleZ})");
                perlinValue = 0f;
            }

            noiseHeight += perlinValue * amplitude;
            maxPossibleHeight += amplitude;
            amplitude *= persistence;
            frequency *= lacunarity;
        }

        if (maxPossibleHeight < 0.0001f)
            maxPossibleHeight = 1f;

        float normalizedHeight = noiseHeight / maxPossibleHeight;
        float finalHeight = normalizedHeight * heightMultiplier;

        if (float.IsNaN(finalHeight) || float.IsInfinity(finalHeight))
        {
            Debug.LogError($"NaN in final height at ({x}, {z})! Returning 0.");
            return 0f;
        }

        return finalHeight;
    }

    float SmoothHeight(float[] heights, int x, int z, int width, int depth)
    {
        // Uśrednij wysokość z sąsiadami (3x3 kernel)
        float sum = 0f;
        int count = 0;

        for (int zOffset = -1; zOffset <= 1; zOffset++)
        {
            for (int xOffset = -1; xOffset <= 1; xOffset++)
            {
                int nx = x + xOffset;
                int nz = z + zOffset;

                if (nx >= 0 && nx < width && nz >= 0 && nz < depth)
                {
                    sum += heights[nz * width + nx];
                    count++;
                }
            }
        }

        return sum / count;
    }

    // Stwórz domyślny gradient (taki jak poprzednie kolory)
    static Gradient CreateDefaultGradient()
    {
        Gradient gradient = new Gradient();

        GradientColorKey[] colorKeys = new GradientColorKey[8];
        GradientAlphaKey[] alphaKeys = new GradientAlphaKey[2];

        // Kolory (pozycja 0.0 = dół, 1.0 = góra)
        colorKeys[0] = new GradientColorKey(new Color(0.1f, 0.2f, 0.6f), 0.0f);   // Głęboka woda
        colorKeys[1] = new GradientColorKey(new Color(0.2f, 0.5f, 0.9f), 0.25f);  // Płytka woda
        colorKeys[2] = new GradientColorKey(new Color(0.9f, 0.8f, 0.4f), 0.32f);  // Plaża
        colorKeys[3] = new GradientColorKey(new Color(0.2f, 0.6f, 0.2f), 0.4f);   // Niziny (jasna trawa)
        colorKeys[4] = new GradientColorKey(new Color(0.15f, 0.45f, 0.15f), 0.6f); // Wzgórza (ciemna trawa)
        colorKeys[5] = new GradientColorKey(new Color(0.4f, 0.35f, 0.3f), 0.75f);  // Góry (kamienie)
        colorKeys[6] = new GradientColorKey(new Color(0.5f, 0.5f, 0.5f), 0.88f);  // Wysokie góry (szare skały)
        colorKeys[7] = new GradientColorKey(Color.white, 1.0f);                    // Szczyty (śnieg)

        // Alpha (zawsze pełna nieprzezroczystość)
        alphaKeys[0] = new GradientAlphaKey(1.0f, 0.0f);
        alphaKeys[1] = new GradientAlphaKey(1.0f, 1.0f);

        gradient.SetKeys(colorKeys, alphaKeys);
        return gradient;
    }

    Material CreateVertexColorMaterial()
    {
        // NAJPIERW szukaj naszego custom shadera
        Shader shader = Shader.Find("Custom/VertexColorLit");

        // Fallback do standardowych (jeśli custom nie istnieje)
        if (shader == null)
        {
            Debug.LogWarning("Custom/VertexColorLit shader not found! Using fallback (colors may not work correctly)");
            shader = Shader.Find("Legacy Shaders/VertexLit"); // Ten obsługuje vertex colors!
        }

        if (shader == null)
            shader = Shader.Find("Legacy Shaders/Diffuse");

        if (shader == null)
            shader = Shader.Find("Standard");

        Material mat = new Material(shader);

        // Ustawienia dla lepszego wygl�du
        if (shader.name.Contains("Standard") || shader.name.Contains("VertexColorLit"))
        {
            mat.SetFloat("_Glossiness", 0.2f); // Matowa powierzchnia
            mat.SetFloat("_Metallic", 0f);     // Nie metaliczny
        }

        return mat;
    }

    [ContextMenu("Randomize Seed")]
    void RandomizeSeed()
    {
        seed = Random.Range(0, 999999);
        GenerateTerrain();
    }

    [ContextMenu("Reset to Default")]
    void ResetToDefault()
    {
        width = 200;
        depth = 150;
        scale = 40f;
        heightMultiplier = 40f;
        lodMultiplier = 3;
        octaves = 4;
        persistence = 0.5f;
        lacunarity = 2f;
        seed = 0;
        offset = Vector2.zero;
        smoothingPasses = 1;
        enableColorNoise = true;
        colorNoiseStrength = 0.05f;
        colorNoiseScale = 0.1f;
        enableDomainWarping = false;
        warpStrength = 5f;
        warpScale = 0.01f;
        enableRidgedMultifractal = false;
        ridgePower = 3f;
        ridgedBlend = 1f;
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

        string path = $"Assets/GeneratedTerrain_Seed{seed}.asset";
        UnityEditor.AssetDatabase.CreateAsset(meshFilter.sharedMesh, path);
        UnityEditor.AssetDatabase.SaveAssets();
        Debug.Log($"Mesh saved to: {path}");
    }
#endif
}