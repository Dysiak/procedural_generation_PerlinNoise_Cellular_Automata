using UnityEngine;
using System.Collections.Generic;

/// /// <summary>
/// Manager dla infinite terrain - ładuje i usuwa chunki wokół gracza.
/// /// Działa z Perlin Noise, Cellular Automata lub Hybrid generatorami.
/// </summary>
public class InfiniteTerrainManager : MonoBehaviour
{
    [Header("📍 Target (Gracz/Kamera)")]
    [Tooltip("Obiekt wokół którego generować teren - zostaw puste żeby użyć głównej kamery")]
    public Transform viewer;

    [Header("🗺️ Chunk Settings")]
    [Tooltip("Rozmiar pojedynczego chunka w jednostkach - WIĘKSZY = MNIEJ GRANIC!")]
    public int chunkSize = 150;  // 100 -> 150 (większe chunki = mniej granic!)

    [Tooltip("Jak daleko wokół gracza ładować chunki (w chunkach)")]
    [Range(1, 10)]
    public int viewDistance = 3;

    [Tooltip("Jak często sprawdzać pozycję gracza (w sekundach)")]
    [Range(0.1f, 2f)]
    public float updateInterval = 0.5f;

    [Header("🎨 Generator Type")]
    [Tooltip("Który algorytm użyć do generowania chunków")]
    public GeneratorType generatorType = GeneratorType.PerlinNoise;

    public enum GeneratorType
    {
        PerlinNoise,
        CellularAutomata,
        Hybrid
    }

    [Header("⚙️ Perlin Noise Settings")]
    public float perlinScale = 50f;
    public float perlinHeight = 12f;
    [Range(1, 6)]
    public int perlinOctaves = 3;
    [Range(0f, 1f)]
    public float perlinPersistence = 0.35f;
    [Range(1f, 4f)]
    public float perlinLacunarity = 2f;
    
    [Header("🎲 Chunk Randomization")]
    [Tooltip("Randomizuj parametry każdego chunka dla większej różnorodności")]
    public bool randomizeChunks = true;
    [Range(0f, 1f)]
    [Tooltip("Siła randomizacji (0 = identyczne chunki, 1 = maksymalna różnorodność)")]
    public float randomizationStrength = 0.3f;
    
    [Header("🌊 Advanced Perlin Features")]
    [Tooltip("Domain Warping - zniekształca przestrzeń dla bardziej organicznych form")]
    public bool useDomainWarping = false;
    [Range(0f, 50f)]
    public float warpStrength = 10f;
    
    [Tooltip("Ridged Multifractal - ostre szczyty górskie")]
    public bool useRidgedNoise = false;
    
    [Tooltip("Terracing - efekt schodków dla stylizowanego terenu")]
    public bool useTerracing = false;
    [Range(2, 20)]
    public int terraceSteps = 10;

    [Header("🔨 Terrain Smoothing")]
    [Tooltip("Wygładź teren żeby było łatwiej chodzić")]
    public bool smoothTerrain = true;
    
    [Tooltip("Siła wygładzenia (0 = brak, wyższe = gładsiejszy)") ]
    [Range(0, 5)]
    public int smoothPasses = 1;  // 2 -> 1 (mniej = mniej różnic na granicach)
    
    [Header("🌊 Erosion Simulation")]
    [Tooltip("Symuluj erozję wodną dla bardziej naturalnego terenu")]
    public bool useErosion = false;
    [Range(1, 10)]
    public int erosionIterations = 3;
    [Range(0f, 1f)]
    public float erosionStrength = 0.3f;

    [Header("⚙️ Cellular Automata Settings")]
    [Range(0f, 100f)]
    public float caFillPercent = 45f;
    [Range(1, 8)]
    public int caSmoothIterations = 4;
    [Range(0, 8)]
    public int caWallThreshold = 4;
    [Range(0f, 30f)]
    public float caHeight = 15f;
    
    [Header("🧹 CA Postprocessing")]
    [Tooltip("Usuń małe, oddzielone wyspy (flood fill)")]
    public bool useFloodFill = true;
    [Tooltip("Minimalna wielkość obszaru do zachowania")]
    [Range(10, 200)]
    public int minRegionSize = 50;

    [Header("⚙️ Hybrid Settings")]
    public bool usePerlin = true;
    public bool useCellular = true;
    [Range(0f, 1f)]
    public float hybridBlend = 0.6f;

    [Header("🎨 Visual Settings")]
    public Material terrainMaterial;
    public Gradient heightGradient;
    
    [Header("🌱 World Seed")]
    [Tooltip("Seed dla całego świata - ten sam seed = ten sam świat")]
    public int worldSeed = 0;

    [Header("⚡ Performance")]
    [Tooltip("Liczba chunków generowanych na klatkę")]
    [Range(1, 10)]
    public int chunksPerFrame = 2;
    
    public bool generateColliders = true;
    
    [Tooltip("Szczegółowość mesha - MNIEJSZA = mniej problemów z granicami chunków")]
    [Range(1, 4)]
    public int meshDetail = 2;

    [Header("🔧 Gap Fixing")]
    [Tooltip("Próbuj minimalizować dziury przez dokładniejsze pozycjonowanie")]
    public bool snapToGrid = true;
    
    [Tooltip("Tolerancja snappingu (im mniejsza tym dokładniej)")]
    public float snapTolerance = 0.01f;  // 3 -> 2 (mniej vertices = mniej niezgodności)

    [Header("�️ Safety Settings")]
    [Tooltip("Minimalna wysokość terenu (zapobiega dziurom) - NIE UŻYWANE (psuje seamless)")]
    public float minimumTerrainHeight = -5f;    
    [Header("Performance Monitoring")]
    [SerializeField] private TerrainPerformanceMonitor performanceMonitor;    
    [Tooltip("Stwórz niewidzialną podłogę pod mapą (catch falling players)")]
    public bool createSafetyNet = true;
    
    [Tooltip("Wysokość niewidzialnej podłogi")]
    public float safetyNetHeight = -10f;  // -20 -> -10 (wyżej, szybciej złapie)

    [Header("🔄 Runtime Controls")]
    [Tooltip("Naciśnij R aby przeładować wszystkie chunki z nowymi ustawieniami")]
    public KeyCode reloadChunksKey = KeyCode.R;
    
    [Tooltip("Automatycznie regeneruj chunki po zmianie ustawień")]
    public bool autoReloadOnChange = false;

    [Header("�📊 Debug")]
    public bool showChunkBorders = false;
    public bool logChunkOperations = false;

    // Private
    private Dictionary<Vector2Int, TerrainChunk> terrainChunks = new Dictionary<Vector2Int, TerrainChunk>();
    private List<Vector2Int> chunksToGenerate = new List<Vector2Int>();
    private Vector2Int currentViewerChunk;
    private Vector2Int lastViewerChunk;
    private float lastUpdateTime;
    private Vector2 globalOffset; // WSPÓLNY offset dla wszystkich chunków!
    
    // Tracking zmian ustawień
    private GeneratorType lastGeneratorType;
    private float lastPerlinScale;
    private int lastWorldSeed;
    private int reloadCounter = 0; // Licznik reloadów dla różnych seedów chunków

    void Start()
    {
        if (viewer == null)
        {
            viewer = Camera.main.transform;
        }

        if (heightGradient == null)
        {
            heightGradient = CreateDefaultGradient();
        }

        // Oblicz GLOBALNY offset raz dla całego świata
        System.Random seedRandom = new System.Random(worldSeed);
        globalOffset = new Vector2(
            seedRandom.Next(-100000, 100000),
            seedRandom.Next(-100000, 100000)
        );

        if (createSafetyNet)
        {
            CreateSafetyNetPlane();
        }

        lastViewerChunk = GetChunkCoordFromPosition(viewer.position);
        UpdateVisibleChunks();
    }

    void Update()
    {
        if (viewer == null)
            return;
        
        // Sprawdź czy użytkownik nacisnął klawisz reload
        if (Input.GetKeyDown(reloadChunksKey))
        {
            ReloadAllChunks();
        }
        
        // Auto-reload przy zmianie ważnych parametrów
        if (autoReloadOnChange)
        {
            if (generatorType != lastGeneratorType || 
                Mathf.Abs(perlinScale - lastPerlinScale) > 0.1f ||
                worldSeed != lastWorldSeed)
            {
                ReloadAllChunks();
                lastGeneratorType = generatorType;
                lastPerlinScale = perlinScale;
                lastWorldSeed = worldSeed;
            }
        }
        
        // Sprawdź pozycję gracza co updateInterval sekund
        if (Time.time - lastUpdateTime > updateInterval)
        {
            lastUpdateTime = Time.time;
            
            currentViewerChunk = GetChunkCoordFromPosition(viewer.position);
            
            if (currentViewerChunk != lastViewerChunk)
            {
                lastViewerChunk = currentViewerChunk;
                UpdateVisibleChunks();
            }
        }

        // Generuj chunki z kolejki (max chunksPerFrame na klatkę)
        if (chunksToGenerate.Count > 0)
        {
            int chunksGenerated = 0;
            
            while (chunksToGenerate.Count > 0 && chunksGenerated < chunksPerFrame)
            {
                Vector2Int coord = chunksToGenerate[0];
                chunksToGenerate.RemoveAt(0);
                
                if (!terrainChunks.ContainsKey(coord))
                {
                    GenerateChunk(coord);
                    chunksGenerated++;
                }
            }
        }
    }

    void UpdateVisibleChunks()
    {
        // Ukryj wszystkie chunki
        foreach (var chunk in terrainChunks.Values)
        {
            chunk.IsVisible = false;
        }

        // Dodaj do kolejki chunki w zasięgu widoku
        chunksToGenerate.Clear();
        
        for (int yOffset = -viewDistance; yOffset <= viewDistance; yOffset++)
        {
            for (int xOffset = -viewDistance; xOffset <= viewDistance; xOffset++)
            {
                Vector2Int viewedChunkCoord = new Vector2Int(
                    currentViewerChunk.x + xOffset,
                    currentViewerChunk.y + yOffset
                );

                if (terrainChunks.ContainsKey(viewedChunkCoord))
                {
                    terrainChunks[viewedChunkCoord].IsVisible = true;
                }
                else
                {
                    chunksToGenerate.Add(viewedChunkCoord);
                }
            }
        }

        // Usuń chunki które są za daleko (opcjonalnie - memory optimization)
        List<Vector2Int> chunksToRemove = new List<Vector2Int>();
        
        foreach (var kvp in terrainChunks)
        {
            Vector2Int coord = kvp.Key;
            float distance = Mathf.Max(
                Mathf.Abs(coord.x - currentViewerChunk.x),
                Mathf.Abs(coord.y - currentViewerChunk.y)
            );

            if (distance > viewDistance + 2) // +2 = bufor przed usunięciem
            {
                chunksToRemove.Add(coord);
            }
        }

        foreach (var coord in chunksToRemove)
        {
            if (logChunkOperations)
                Debug.Log($"🗑️ Removing chunk {coord}");
            
            terrainChunks[coord].Destroy();
            terrainChunks.Remove(coord);
        }
    }

    void GenerateChunk(Vector2Int coord)
    {
        if (logChunkOperations)
            Debug.Log($"🏗️ Generating chunk {coord}");

        // Stwórz chunk object
        TerrainChunk chunk = new TerrainChunk(
            coord, 
            chunkSize, 
            transform, 
            terrainMaterial, 
            generateColliders
        );

        // Wygeneruj mesh bazując na wybranym generatorze
        Mesh mesh = null;
        
        switch (generatorType)
        {
            case GeneratorType.PerlinNoise:
                mesh = GeneratePerlinChunk(coord);
                break;
            case GeneratorType.CellularAutomata:
                mesh = GenerateCellularChunk(coord);
                break;
            case GeneratorType.Hybrid:
                mesh = GenerateHybridChunk(coord);
                break;
        }

        chunk.SetMesh(mesh);
        chunk.IsVisible = true;
        
        terrainChunks.Add(coord, chunk);
    }

    Mesh GeneratePerlinChunk(Vector2Int coord)
    {
        float startTime = Time.realtimeSinceStartup;
        
        // +1 żeby ostatni wierzchołek był na granicy chunka!
        int resolution = chunkSize * meshDetail + 1;
        
        Vector3[] vertices = new Vector3[resolution * resolution];
        Vector2[] uv = new Vector2[resolution * resolution];
        Color[] colors = new Color[resolution * resolution];

        float minHeight = float.MaxValue;
        float maxHeight = float.MinValue;

        // Użyj GLOBALNEGO offsetu (wspólnego dla wszystkich chunków)
        // NIE generuj nowego offsetu per chunk!

        // Generuj wierzchołki
        for (int z = 0; z < resolution; z++)
        {
            for (int x = 0; x < resolution; x++)
            {
                // KLUCZOWE: dziel przez (resolution-1) żeby ostatni wierzchołek był na chunkSize!
                float localX = (float)x / (resolution - 1) * chunkSize;
                float localZ = (float)z / (resolution - 1) * chunkSize;
                
                // SNAP do gridu dla perfect alignment
                if (snapToGrid)
                {
                    localX = Mathf.Round(localX / snapTolerance) * snapTolerance;
                    localZ = Mathf.Round(localZ / snapTolerance) * snapTolerance;
                }
                
                float globalX = coord.x * chunkSize + localX;
                float globalZ = coord.y * chunkSize + localZ;
                
                int chunkSeed = GetChunkSeed(coord);
                float height = CalculatePerlinHeight(globalX, globalZ, globalOffset, chunkSeed);
                
                if (height < minHeight) minHeight = height;
                if (height > maxHeight) maxHeight = height;

                int idx = z * resolution + x;
                vertices[idx] = new Vector3(localX, height, localZ);
                uv[idx] = new Vector2((float)x / (resolution - 1), (float)z / (resolution - 1));
            }
        }

        // Wygładzenie
        if (smoothTerrain && smoothPasses > 0)
        {
            vertices = SmoothVertices(vertices, resolution, smoothPasses);
        }
        
        // Erozja - symulacja spływu wody
        if (useErosion)
        {
            vertices = ApplyErosion(vertices, resolution, erosionIterations, erosionStrength);
        }

        // NIE stosuj minimumTerrainHeight - psuje seamless chunki!
        // Zamiast tego użyj safetyNet pod mapą

        // Przelicz min/max po smoothingu
        minHeight = float.MaxValue;
        maxHeight = float.MinValue;
        for (int i = 0; i < vertices.Length; i++)
        {
            if (vertices[i].y < minHeight) minHeight = vertices[i].y;
            if (vertices[i].y > maxHeight) maxHeight = vertices[i].y;
        }

        // ZAWSZE generuj kolory z gradientu!
        for (int i = 0; i < vertices.Length; i++)
        {
            float t = Mathf.InverseLerp(minHeight, maxHeight, vertices[i].y);
            colors[i] = heightGradient.Evaluate(t);
        }

        // Triangles
        int[] triangles = GenerateTriangles(resolution);

        Mesh mesh = new Mesh();
        mesh.name = $"Chunk_{coord.x}_{coord.y}";
        
        if (vertices.Length > 65535)
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uv;
        mesh.colors = colors;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        
        // Record performance
        if (performanceMonitor != null)
        {
            float generationTime = Time.realtimeSinceStartup - startTime;
            performanceMonitor.RecordGenerationTime(generationTime);
        }

        return mesh;
    }

    Mesh GenerateCellularChunk(Vector2Int coord)
    {
        float startTime = Time.realtimeSinceStartup;
        
        int resolution = chunkSize * meshDetail + 1;
        int chunkSeed = GetChunkSeed(coord);
        
        // Randomizacja parametrów CA per chunk
        float localFillPercent = caFillPercent;
        float localHeight = caHeight;
        
        if (randomizeChunks)
        {
            System.Random chunkRng = new System.Random(chunkSeed + 12345); // Różny offset dla parametrów
            float variation = randomizationStrength;
            
            localFillPercent *= 1f + ((float)chunkRng.NextDouble() * 2f - 1f) * variation * 0.5f; // Mniejsza wariacja dla fill percent
            localFillPercent = Mathf.Clamp(localFillPercent, 20f, 70f); // Ogranicz do sensownych wartości
            localHeight *= 1f + ((float)chunkRng.NextDouble() * 2f - 1f) * variation;
        }
        
        // Generuj CA mapę
        int[,] caMap = new int[resolution, resolution];
        System.Random prng = new System.Random(chunkSeed);

        for (int x = 0; x < resolution; x++)
        {
            for (int z = 0; z < resolution; z++)
            {
                caMap[x, z] = (prng.Next(0, 100) < localFillPercent) ? 1 : 0;
            }
        }

        // Smooth
        for (int i = 0; i < caSmoothIterations; i++)
        {
            caMap = SmoothCAMap(caMap, resolution);
        }
        
        // Flood Fill - usuń małe wyspy
        if (useFloodFill)
        {
            caMap = FloodFillPostprocess(caMap, resolution);
        }

        // Konwertuj na mesh
        Vector3[] vertices = new Vector3[resolution * resolution];
        Vector2[] uv = new Vector2[resolution * resolution];
        Color[] colors = new Color[resolution * resolution];

        for (int z = 0; z < resolution; z++)
        {
            for (int x = 0; x < resolution; x++)
            {
                float localX = (float)x / (resolution - 1) * chunkSize;
                float localZ = (float)z / (resolution - 1) * chunkSize;
                
                // SNAP do gridu
                if (snapToGrid)
                {
                    localX = Mathf.Round(localX / snapTolerance) * snapTolerance;
                    localZ = Mathf.Round(localZ / snapTolerance) * snapTolerance;
                }
                
                // Mapuj do CA grid (mniejszego)
                int caX = Mathf.Min(x * (resolution - 1) / chunkSize, resolution - 2);
                int caZ = Mathf.Min(z * (resolution - 1) / chunkSize, resolution - 2);
                
                float height = caMap[caX, caZ] == 1 ? localHeight : 0f;

                int idx = z * resolution + x;
                vertices[idx] = new Vector3(localX, height, localZ);
                uv[idx] = new Vector2((float)x / (resolution - 1), (float)z / (resolution - 1));
                
                // Zawsze użyj kolorów
                colors[idx] = caMap[caX, caZ] == 1 ? heightGradient.Evaluate(0.7f) : heightGradient.Evaluate(0.2f);
            }
        }

        // Wygładzenie CA terenu
        if (smoothTerrain && smoothPasses > 0)
        {
            vertices = SmoothVertices(vertices, resolution, smoothPasses);
        }

        // NIE stosuj minimumTerrainHeight - psuje seamless chunki!

        int[] triangles = GenerateTriangles(resolution);

        Mesh mesh = new Mesh();
        mesh.name = $"CAChunk_{coord.x}_{coord.y}";
        
        if (vertices.Length > 65535)
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uv;
        mesh.colors = colors;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        
        // Record performance
        if (performanceMonitor != null)
        {
            float generationTime = Time.realtimeSinceStartup - startTime;
            performanceMonitor.RecordGenerationTime(generationTime);
        }

        return mesh;
    }

    Mesh GenerateHybridChunk(Vector2Int coord)
    {
        float startTime = Time.realtimeSinceStartup;
        
        int resolution = chunkSize * meshDetail + 1;
        int chunkSeed = GetChunkSeed(coord);
        
        float[,] heightMap = new float[resolution, resolution];

        // Perlin
        if (usePerlin)
        {
            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    // Używaj globalnych współrzędnych!
                    float localX = (float)x / (resolution - 1) * chunkSize;
                    float localZ = (float)z / (resolution - 1) * chunkSize;
                    
                    // SNAP do gridu
                    if (snapToGrid)
                    {
                        localX = Mathf.Round(localX / snapTolerance) * snapTolerance;
                        localZ = Mathf.Round(localZ / snapTolerance) * snapTolerance;
                    }
                    
                    float globalX = coord.x * chunkSize + localX;
                    float globalZ = coord.y * chunkSize + localZ;
                    
                    heightMap[x, z] = CalculatePerlinHeight(globalX, globalZ, globalOffset, chunkSeed);
                }
            }
        }

        // Cellular Automata
        if (useCellular)
        {
            // Randomizacja parametrów CA per chunk
            float localFillPercent = caFillPercent;
            float localCAHeight = caHeight;
            
            if (randomizeChunks)
            {
                System.Random chunkRng = new System.Random(chunkSeed + 12345);
                float variation = randomizationStrength;
                
                localFillPercent *= 1f + ((float)chunkRng.NextDouble() * 2f - 1f) * variation * 0.5f;
                localFillPercent = Mathf.Clamp(localFillPercent, 20f, 70f);
                localCAHeight *= 1f + ((float)chunkRng.NextDouble() * 2f - 1f) * variation;
            }
            
            System.Random prng = new System.Random(chunkSeed);
            
            int[,] caMap = new int[resolution, resolution];
            
            for (int x = 0; x < resolution; x++)
            {
                for (int z = 0; z < resolution; z++)
                {
                    caMap[x, z] = (prng.Next(0, 100) < localFillPercent) ? 1 : 0;
                }
            }

            for (int i = 0; i < caSmoothIterations; i++)
            {
                caMap = SmoothCAMap(caMap, resolution);
            }

            // Blend
            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float caMask = caMap[x, z] == 0 ? 0f : 1f;
                    heightMap[x, z] = heightMap[x, z] * Mathf.Lerp(1f, caMask, hybridBlend);
                }
            }
        }

        // Konwertuj na mesh
        Vector3[] vertices = new Vector3[resolution * resolution];
        Vector2[] uv = new Vector2[resolution * resolution];
        Color[] colors = new Color[resolution * resolution];

        float minHeight = float.MaxValue;
        float maxHeight = float.MinValue;

        for (int z = 0; z < resolution; z++)
        {
            for (int x = 0; x < resolution; x++)
            {
                float h = heightMap[x, z];
                if (h < minHeight) minHeight = h;
                if (h > maxHeight) maxHeight = h;

                float localX = (float)x / (resolution - 1) * chunkSize;
                float localZ = (float)z / (resolution - 1) * chunkSize;
                
                // SNAP do gridu
                if (snapToGrid)
                {
                    localX = Mathf.Round(localX / snapTolerance) * snapTolerance;
                    localZ = Mathf.Round(localZ / snapTolerance) * snapTolerance;
                }

                int idx = z * resolution + x;
                vertices[idx] = new Vector3(localX, h, localZ);
                uv[idx] = new Vector2((float)x / (resolution - 1), (float)z / (resolution - 1));
            }
        }

        // Wygładzenie hybrid terenu
        if (smoothTerrain && smoothPasses > 0)
        {
            vertices = SmoothVertices(vertices, resolution, smoothPasses);
        }

        // NIE stosuj minimumTerrainHeight - psuje seamless chunki!

        // Przelicz min/max
        minHeight = float.MaxValue;
        maxHeight = float.MinValue;
        for (int i = 0; i < vertices.Length; i++)
        {
            if (vertices[i].y < minHeight) minHeight = vertices[i].y;
            if (vertices[i].y > maxHeight) maxHeight = vertices[i].y;
        }

        // ZAWSZE generuj kolory
        for (int i = 0; i < vertices.Length; i++)
        {
            float t = Mathf.InverseLerp(minHeight, maxHeight, vertices[i].y);
            colors[i] = heightGradient.Evaluate(t);
        }

        int[] triangles = GenerateTriangles(resolution);

        Mesh mesh = new Mesh();
        mesh.name = $"HybridChunk_{coord.x}_{coord.y}";
        
        if (vertices.Length > 65535)
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uv;
        mesh.colors = colors;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        
        // Record performance
        if (performanceMonitor != null)
        {
            float generationTime = Time.realtimeSinceStartup - startTime;
            performanceMonitor.RecordGenerationTime(generationTime);
        }

        return mesh;
    }

    float CalculatePerlinHeight(float x, float z, Vector2 offset, int chunkSeed = 0)
    {
        // Randomizacja parametrów per chunk
        float localScale = perlinScale;
        float localHeight = perlinHeight;
        float localWarpStrength = warpStrength;
        
        if (randomizeChunks && chunkSeed != 0)
        {
            System.Random chunkRng = new System.Random(chunkSeed);
            float variation = randomizationStrength;
            
            localScale *= 1f + ((float)chunkRng.NextDouble() * 2f - 1f) * variation;
            localHeight *= 1f + ((float)chunkRng.NextDouble() * 2f - 1f) * variation;
            localWarpStrength *= 1f + ((float)chunkRng.NextDouble() * 2f - 1f) * variation;
        }
        
        // Domain Warping - zniekształć przestrzeń przed samplingiem
        if (useDomainWarping)
        {
            float warpX = Mathf.PerlinNoise(x * 0.02f, z * 0.02f) * localWarpStrength;
            float warpZ = Mathf.PerlinNoise(x * 0.02f + 100f, z * 0.02f + 100f) * localWarpStrength;
            x += warpX;
            z += warpZ;
        }
        
        float amplitude = 1f;
        float frequency = 1f;
        float noiseHeight = 0f;

        for (int i = 0; i < perlinOctaves; i++)
        {
            float sampleX = (x + offset.x) / chunkSize * localScale * frequency;
            float sampleZ = (z + offset.y) / chunkSize * localScale * frequency;

            float perlin = Mathf.PerlinNoise(sampleX, sampleZ) * 2f - 1f;
            
            // Ridged Multifractal - ostre szczyty
            if (useRidgedNoise)
            {
                perlin = 1f - Mathf.Abs(perlin);
                perlin = perlin * perlin; // Kwadrat dla większego kontrastu
            }
            
            noiseHeight += perlin * amplitude;

            amplitude *= perlinPersistence;
            frequency *= perlinLacunarity;
        }
        
        float finalHeight = noiseHeight * localHeight;
        
        // Terracing - schodki
        if (useTerracing)
        {
            finalHeight = Mathf.Round(finalHeight * terraceSteps) / terraceSteps;
        }

        return finalHeight;
    }

    int[,] SmoothCAMap(int[,] oldMap, int size)
    {
        int[,] newMap = new int[size, size];

        for (int x = 0; x < size; x++)
        {
            for (int z = 0; z < size; z++)
            {
                int neighbors = GetCANeighborCount(oldMap, x, z, size);
                newMap[x, z] = neighbors >= caWallThreshold ? 1 : 0;
            }
        }

        return newMap;
    }

    int GetCANeighborCount(int[,] map, int x, int z, int size)
    {
        int count = 0;

        for (int nx = x - 1; nx <= x + 1; nx++)
        {
            for (int nz = z - 1; nz <= z + 1; nz++)
            {
                if (nx == x && nz == z) continue;

                if (nx < 0 || nx >= size || nz < 0 || nz >= size)
                    count++;
                else if (map[nx, nz] == 1)
                    count++;
            }
        }

        return count;
    }
    
    // Hydraulic Erosion - symulacja spływu wody
    Vector3[] ApplyErosion(Vector3[] vertices, int resolution, int iterations, float strength)
    {
        Vector3[] eroded = (Vector3[])vertices.Clone();
        
        for (int iter = 0; iter < iterations; iter++)
        {
            for (int z = 1; z < resolution - 1; z++)
            {
                for (int x = 1; x < resolution - 1; x++)
                {
                    int idx = z * resolution + x;
                    float currentHeight = eroded[idx].y;
                    
                    // Znajdź najniższego sąsiada
                    float lowestHeight = currentHeight;
                    int lowestIdx = idx;
                    
                    for (int nz = z - 1; nz <= z + 1; nz++)
                    {
                        for (int nx = x - 1; nx <= x + 1; nx++)
                        {
                            if (nx == x && nz == z) continue;
                            
                            int neighborIdx = nz * resolution + nx;
                            if (eroded[neighborIdx].y < lowestHeight)
                            {
                                lowestHeight = eroded[neighborIdx].y;
                                lowestIdx = neighborIdx;
                            }
                        }
                    }
                    
                    // Jeśli znaleziono niższego sąsiada - symuluj spływ
                    if (lowestIdx != idx)
                    {
                        float heightDiff = currentHeight - lowestHeight;
                        float erosionAmount = heightDiff * strength * 0.5f;
                        
                        // Eroduj źródło
                        eroded[idx].y -= erosionAmount;
                        // Osadź sedyment w dole
                        eroded[lowestIdx].y += erosionAmount * 0.5f; // połowa osadza się
                    }
                }
            }
        }
        
        return eroded;
    }
    
    // Flood Fill - usuń małe, oddzielone obszary
    int[,] FloodFillPostprocess(int[,] map, int size)
    {
        bool[,] visited = new bool[size, size];
        int[,] result = (int[,])map.Clone();
        
        // Znajdź wszystkie regiony
        for (int x = 0; x < size; x++)
        {
            for (int z = 0; z < size; z++)
            {
                if (!visited[x, z] && map[x, z] == 0) // pusty teren (jaskinia)
                {
                    List<Vector2Int> region = GetRegion(map, x, z, size, visited);
                    
                    // Usuń małe regiony (wypełnij ścianami)
                    if (region.Count < minRegionSize)
                    {
                        foreach (var tile in region)
                        {
                            result[tile.x, tile.y] = 1; // zamień w ścianę
                        }
                    }
                }
            }
        }
        
        return result;
    }
    
    // BFS - znajdź wszystkie połączone tile'y
    List<Vector2Int> GetRegion(int[,] map, int startX, int startZ, int size, bool[,] visited)
    {
        List<Vector2Int> region = new List<Vector2Int>();
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        
        queue.Enqueue(new Vector2Int(startX, startZ));
        visited[startX, startZ] = true;
        
        while (queue.Count > 0)
        {
            Vector2Int tile = queue.Dequeue();
            region.Add(tile);
            
            // Sprawdź 4 sąsiadów (nie 8 - lepiej dla jaskiń)
            for (int x = tile.x - 1; x <= tile.x + 1; x++)
            {
                for (int z = tile.y - 1; z <= tile.y + 1; z++)
                {
                    // Skip diagonals
                    if (x != tile.x && z != tile.y) continue;
                    
                    if (x >= 0 && x < size && z >= 0 && z < size)
                    {
                        if (!visited[x, z] && map[x, z] == 0)
                        {
                            visited[x, z] = true;
                            queue.Enqueue(new Vector2Int(x, z));
                        }
                    }
                }
            }
        }
        
        return region;
    }

    // Lepsze hashowanie seeda dla unikalnych chunków
    int GetChunkSeed(Vector2Int coord)
    {
        // Użyj większych liczb pierwszych dla lepszego hashowania
        // reloadCounter sprawia że każdy reload daje inne chunki
        int hash = worldSeed + reloadCounter * 999983; // Duża liczba pierwsza
        hash = hash * 73856093 ^ coord.x;
        hash = hash * 19349663 ^ coord.y;
        return hash;
    }

    int[] GenerateTriangles(int resolution)
    {
        int[] triangles = new int[(resolution - 1) * (resolution - 1) * 6];
        int triIndex = 0;

        for (int z = 0; z < resolution - 1; z++)
        {
            for (int x = 0; x < resolution - 1; x++)
            {
                int bottomLeft = z * resolution + x;
                int bottomRight = bottomLeft + 1;
                int topLeft = (z + 1) * resolution + x;
                int topRight = topLeft + 1;

                triangles[triIndex++] = bottomLeft;
                triangles[triIndex++] = topLeft;
                triangles[triIndex++] = bottomRight;

                triangles[triIndex++] = bottomRight;
                triangles[triIndex++] = topLeft;
                triangles[triIndex++] = topRight;
            }
        }

        return triangles;
    }

    Vector3[] SmoothVertices(Vector3[] vertices, int resolution, int passes)
    {
        Vector3[] smoothed = new Vector3[vertices.Length];
        System.Array.Copy(vertices, smoothed, vertices.Length);

        for (int pass = 0; pass < passes; pass++)
        {
            Vector3[] temp = new Vector3[vertices.Length];

            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    int idx = z * resolution + x;
                    
                    // WYGŁADZAJ WSZYSTKO, łącznie z krawędziami
                    // Tak, to może stworzyć małe szczeliny, ale lepsze niż kolce!
                    
                    float sumY = 0f;
                    int count = 0;

                    // Uśrednij z sąsiadami
                    for (int nz = z - 1; nz <= z + 1; nz++)
                    {
                        for (int nx = x - 1; nx <= x + 1; nx++)
                        {
                            if (nx >= 0 && nx < resolution && nz >= 0 && nz < resolution)
                            {
                                int nIdx = nz * resolution + nx;
                                sumY += smoothed[nIdx].y;
                                count++;
                            }
                        }
                    }

                    temp[idx] = smoothed[idx];
                    temp[idx].y = sumY / count;
                }
            }

            smoothed = temp;
        }

        return smoothed;
    }

    Vector2Int GetChunkCoordFromPosition(Vector3 position)
    {
        return new Vector2Int(
            Mathf.FloorToInt(position.x / chunkSize),
            Mathf.FloorToInt(position.z / chunkSize)
        );
    }

    void CreateSafetyNetPlane()
    {
        GameObject safetyNet = GameObject.CreatePrimitive(PrimitiveType.Plane);
        safetyNet.name = "SafetyNet";
        safetyNet.transform.parent = transform;
        safetyNet.transform.position = new Vector3(0, safetyNetHeight, 0);
        safetyNet.transform.localScale = new Vector3(1000, 1, 1000); // Ogromna płaszczyzna

        // Niewidzialny materiał
        MeshRenderer renderer = safetyNet.GetComponent<MeshRenderer>();
        renderer.enabled = false; // Wyłącz renderowanie

        // Ustaw layer na "Ignore Raycast" jeśli istnieje
        int ignoreRaycastLayer = LayerMask.NameToLayer("Ignore Raycast");
        if (ignoreRaycastLayer != -1)
        {
            safetyNet.layer = ignoreRaycastLayer;
        }

        Debug.Log($"🛡️ Safety net utworzony na wysokości {safetyNetHeight}");
    }
    
    public int GetActiveChunkCount()
    {
        return terrainChunks.Count;
    }

    Gradient CreateDefaultGradient()
    {
        Gradient gradient = new Gradient();

        GradientColorKey[] colorKeys = new GradientColorKey[6];
        colorKeys[0] = new GradientColorKey(new Color(0.1f, 0.3f, 0.6f), 0.0f);
        colorKeys[1] = new GradientColorKey(new Color(0.9f, 0.8f, 0.4f), 0.3f);
        colorKeys[2] = new GradientColorKey(new Color(0.2f, 0.6f, 0.2f), 0.5f);
        colorKeys[3] = new GradientColorKey(new Color(0.4f, 0.35f, 0.3f), 0.75f);
        colorKeys[4] = new GradientColorKey(new Color(0.5f, 0.5f, 0.5f), 0.9f);
        colorKeys[5] = new GradientColorKey(Color.white, 1.0f);

        GradientAlphaKey[] alphaKeys = new GradientAlphaKey[2];
        alphaKeys[0] = new GradientAlphaKey(1f, 0f);
        alphaKeys[1] = new GradientAlphaKey(1f, 1f);

        gradient.SetKeys(colorKeys, alphaKeys);
        return gradient;
    }

    void OnDrawGizmosSelected()
    {
        if (!showChunkBorders || !Application.isPlaying) return;

        Gizmos.color = Color.yellow;
        
        foreach (var chunk in terrainChunks.Values)
        {
            if (chunk.IsVisible)
            {
                Gizmos.DrawWireCube(chunk.bounds.center, chunk.bounds.size);
            }
        }

        // Pokaż pozycję gracza
        if (viewer != null)
        {
            Gizmos.color = Color.red;
            Vector3 viewerPos = viewer.position;
            Gizmos.DrawWireSphere(viewerPos, 5f);
        }
    }

    [ContextMenu("Clear All Chunks")]
    void ClearAllChunks()
    {
        foreach (var chunk in terrainChunks.Values)
        {
            chunk.Destroy();
        }
        terrainChunks.Clear();
        chunksToGenerate.Clear();
        Debug.Log("🗑️ All chunks cleared!");
    }

    [ContextMenu("Force Regenerate")]
    void ForceRegenerate()
    {
        ClearAllChunks();
        UpdateVisibleChunks();
        Debug.Log("🔄 Force regenerating visible chunks...");
    }
    
    // Funkcja do przeładowania wszystkich chunków z nowymi ustawieniami
    void ReloadAllChunks()
    {
        reloadCounter++; // Inkrementuj licznik - chunki będą inne!
        Debug.Log($"Przeładowywanie wszystkich chunków (reload #{reloadCounter})...");
        
        // Usuń wszystkie chunki
        foreach (var chunk in terrainChunks.Values)
        {
            if (chunk.meshObject != null)
                Destroy(chunk.meshObject);
        }
        
        terrainChunks.Clear();
        chunksToGenerate.Clear();
        
        // Przelicz globalny offset jeśli zmienił się seed
        System.Random seedRng = new System.Random(worldSeed);
        globalOffset = new Vector2(
            (float)seedRng.NextDouble() * 10000f,
            (float)seedRng.NextDouble() * 10000f
        );
        
        // Wygeneruj na nowo chunki wokół gracza
        UpdateVisibleChunks();
        
        Debug.Log($"Przeładowano teren. Tryb: {generatorType}");
    }
}
