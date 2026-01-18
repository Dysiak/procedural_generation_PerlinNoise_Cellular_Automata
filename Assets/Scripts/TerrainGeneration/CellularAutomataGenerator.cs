using UnityEngine;

/// <summary>
/// Generator terenu 3D oparty na algorytmie Cellular Automata.
/// Świetny do tworzenia jaskiń, organicznych struktur i naturalnie wyglądających wysp.
/// </summary>
public class CellularAutomataGenerator : MonoBehaviour
{
    [Header("Position")]
    [Tooltip("Centrum terenu w świecie - użyj do rozstawienia terenów obok siebie")]
    public Vector3 centerPosition = Vector3.zero;

    [Header("Grid Settings")]
    [Tooltip("Szerokość siatki (grid)")]
    public int width = 100;

    [Tooltip("Głębokość siatki")]
    public int depth = 100;

    [Tooltip("Wysokość maksymalna terenu")]
    public float height = 30f;

    [Header("Cellular Automata Settings")]
    [Tooltip("Szansa że komórka będzie wypełniona na starcie (0-100%)")]
    [Range(0f, 100f)]
    public float initialFillPercent = 45f;

    [Tooltip("Liczba iteracji CA - więcej = gładsza mapa")]
    [Range(1, 10)]
    public int smoothIterations = 4;

    [Tooltip("Próg sąsiadów aby komórka stała się ścianą (0-8)")]
    [Range(0, 8)]
    public int wallThreshold = 4;

    [Header("3D Mesh Settings")]
    [Tooltip("Jak wysoko wyciągnąć teren z mapy CA")]
    [Range(0.1f, 5f)]
    public float heightScale = 1f;

    [Tooltip("Dodaj losowe wariacje wysokości dla naturalności")]
    public bool addHeightVariation = true;

    [Tooltip("Siła wariacji wysokości")]
    [Range(0f, 10f)]
    public float heightVariationStrength = 3f;

    [Header("Border Settings")]
    [Tooltip("Czy wymusić ściany na krawędziach mapy?")]
    public bool forceBorders = true;

    [Tooltip("Szerokość obramowania (w komórkach)")]
    [Range(1, 10)]
    public int borderSize = 2;

    [Header("Visualization")]
    [Tooltip("Kolor terenu")]
    public Color terrainColor = new Color(0.3f, 0.6f, 0.3f);

    [Tooltip("Kolor ścian/wyższych części")]
    public Color wallColor = new Color(0.4f, 0.4f, 0.4f);

    [Tooltip("Gradient bazujący na wysokości")]
    public bool useHeightGradient = true;

    [Header("Seed")]
    [Tooltip("Seed dla generatora - zmiana daje inną mapę")]
    public int seed = 0;

    [Header("Performance")]
    [Tooltip("Jeśli true, nie generuje kolizji (szybsze)")]
    public bool skipCollider = false;

    public Material terrainMaterial;

    // Grid data
    private int[,] map;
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

        // 1. INICJALIZUJ MAPĘ
        InitializeMap();

        // 2. ZASTOSUJ CELLULAR AUTOMATA
        for (int i = 0; i < smoothIterations; i++)
        {
            SmoothMap();
        }

        // 3. KONWERTUJ NA 3D MESH
        Mesh mesh = GenerateMesh();
        meshFilter.mesh = mesh;

        // 4. KOLIZJE
        if (!skipCollider && meshCollider != null)
        {
            meshCollider.sharedMesh = mesh;
        }

        float generationTime = (Time.realtimeSinceStartup - startTime) * 1000f;

        int wallCount = 0;
        int emptyCount = 0;
        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < depth; z++)
            {
                if (map[x, z] == 1) wallCount++;
                else emptyCount++;
            }
        }

        Debug.Log($"🏔️ Cellular Automata Terrain Generated!\n" +
                  $"Grid Size: {width}x{depth}\n" +
                  $"Cells: Wall={wallCount:N0}, Empty={emptyCount:N0}\n" +
                  $"Smooth Iterations: {smoothIterations}\n" +
                  $"Generation time: {generationTime:F2}ms");
    }

    void InitializeMap()
    {
        map = new int[width, depth];
        System.Random prng = new System.Random(seed);

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < depth; z++)
            {
                // Wymuś brzegi jako ściany
                if (forceBorders && (x < borderSize || x >= width - borderSize || z < borderSize || z >= depth - borderSize))
                {
                    map[x, z] = 1;
                }
                else
                {
                    // Losowo wypełnij mapę
                    map[x, z] = (prng.Next(0, 100) < initialFillPercent) ? 1 : 0;
                }
            }
        }
    }

    void SmoothMap()
    {
        int[,] newMap = new int[width, depth];

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < depth; z++)
            {
                int neighborWallCount = GetSurroundingWallCount(x, z);

                // REGUŁA CELLULAR AUTOMATA
                // Jeśli masz >= wallThreshold sąsiadów-ścian, stajesz się ścianą
                // W przeciwnym razie pusty teren
                if (neighborWallCount >= wallThreshold)
                {
                    newMap[x, z] = 1;
                }
                else
                {
                    newMap[x, z] = 0;
                }
            }
        }

        map = newMap;
    }

    int GetSurroundingWallCount(int gridX, int gridZ)
    {
        int wallCount = 0;

        // Sprawdź 8 sąsiadów (3x3 minus środek)
        for (int neighborX = gridX - 1; neighborX <= gridX + 1; neighborX++)
        {
            for (int neighborZ = gridZ - 1; neighborZ <= gridZ + 1; neighborZ++)
            {
                // Pomiń środek
                if (neighborX == gridX && neighborZ == gridZ)
                    continue;

                // Jeśli poza mapą - traktuj jako ścianę
                if (neighborX < 0 || neighborX >= width || neighborZ < 0 || neighborZ >= depth)
                {
                    wallCount++;
                }
                else if (map[neighborX, neighborZ] == 1)
                {
                    wallCount++;
                }
            }
        }

        return wallCount;
    }

    Mesh GenerateMesh()
    {
        Mesh mesh = new Mesh();
        mesh.name = "Cellular Automata Terrain";

        if (width * depth > 65535)
        {
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        }

        // Przygotuj listy
        var vertices = new System.Collections.Generic.List<Vector3>();
        var triangles = new System.Collections.Generic.List<int>();
        var colors = new System.Collections.Generic.List<Color>();
        var uvs = new System.Collections.Generic.List<Vector2>();

        System.Random prng = new System.Random(seed + 1000);

        // GENERUJ WIERZCHOŁKI
        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < depth; z++)
            {
                float baseHeight = 0f;

                if (map[x, z] == 1)
                {
                    // Ściana - wyciągnij do góry
                    baseHeight = height * heightScale;

                    // Dodaj wariacje
                    if (addHeightVariation)
                    {
                        float variation = ((float)prng.NextDouble() - 0.5f) * heightVariationStrength;
                        baseHeight += variation;
                    }
                }

                int vertexIndex = vertices.Count;
                // Dodaj centerPosition do każdego wierzchołka
                vertices.Add(new Vector3(x, baseHeight, z) + centerPosition);
                uvs.Add(new Vector2((float)x / width, (float)z / depth));

                // Kolor bazujący na wysokości
                Color color;
                if (useHeightGradient && baseHeight > 0.1f)
                {
                    float t = Mathf.InverseLerp(0f, height * heightScale, baseHeight);
                    color = Color.Lerp(terrainColor, wallColor, t);
                }
                else if (map[x, z] == 1)
                {
                    color = wallColor;
                }
                else
                {
                    color = terrainColor;
                }
                colors.Add(color);

                // TRIANGLES - połącz z sąsiadami
                if (x < width - 1 && z < depth - 1)
                {
                    int current = z * width + x;
                    int right = z * width + (x + 1);
                    int top = (z + 1) * width + x;
                    int topRight = (z + 1) * width + (x + 1);

                    // Pierwszy trójkąt
                    triangles.Add(current);
                    triangles.Add(top);
                    triangles.Add(right);

                    // Drugi trójkąt
                    triangles.Add(right);
                    triangles.Add(top);
                    triangles.Add(topRight);
                }
            }
        }

        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.SetColors(colors);
        mesh.SetUVs(0, uvs);

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }

    Material CreateVertexColorMaterial()
    {
        Shader shader = Shader.Find("Custom/VertexColorLit");

        if (shader == null)
        {
            shader = Shader.Find("Legacy Shaders/VertexLit");
        }

        if (shader == null)
            shader = Shader.Find("Standard");

        Material mat = new Material(shader);

        if (shader.name.Contains("Standard") || shader.name.Contains("VertexColorLit"))
        {
            mat.SetFloat("_Glossiness", 0.2f);
            mat.SetFloat("_Metallic", 0f);
        }

        return mat;
    }

    [ContextMenu("Randomize Seed")]
    void RandomizeSeed()
    {
        seed = Random.Range(0, 999999);
        GenerateTerrain();
    }

    // POMOCNICZA FUNKCJA - zobacz mapę w Gizmos
    void OnDrawGizmosSelected()
    {
        if (map == null) return;

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < depth; z++)
            {
                Gizmos.color = (map[x, z] == 1) ? Color.black : Color.white;
                Vector3 pos = transform.position + new Vector3(x, 0, z);
                Gizmos.DrawCube(pos, Vector3.one * 0.5f);
            }
        }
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

        string path = $"Assets/CATerrain_Seed{seed}.asset";
        UnityEditor.AssetDatabase.CreateAsset(meshFilter.sharedMesh, path);
        UnityEditor.AssetDatabase.SaveAssets();
        Debug.Log($"Mesh saved to: {path}");
    }
#endif
}
