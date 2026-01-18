using UnityEngine;

/// <summary>
/// Reprezentuje pojedynczy chunk terenu w systemie infinite terrain.
/// Zawiera mesh, pozycję i informacje o stanie.
/// </summary>
public class TerrainChunk
{
    public GameObject meshObject;
    public Vector2Int chunkCoord; // Pozycja w gridzie chunków (np. 0,0 / 1,0 / 0,1)
    public Vector3 worldPosition;
    public Bounds bounds;
    
    private MeshRenderer meshRenderer;
    private MeshFilter meshFilter;
    private MeshCollider meshCollider;
    
    public bool IsVisible
    {
        get { return meshObject.activeSelf; }
        set { meshObject.SetActive(value); }
    }

    public TerrainChunk(Vector2Int coord, int chunkSize, Transform parent, Material material, bool useCollider)
    {
        chunkCoord = coord;
        worldPosition = new Vector3(coord.x * chunkSize, 0, coord.y * chunkSize);
        
        // Stwórz GameObject dla chunka
        meshObject = new GameObject($"Chunk_{coord.x}_{coord.y}");
        meshObject.transform.parent = parent;
        meshObject.transform.position = worldPosition;
        
        // Dodaj komponenty
        meshRenderer = meshObject.AddComponent<MeshRenderer>();
        meshFilter = meshObject.AddComponent<MeshFilter>();
        
        if (useCollider)
        {
            meshCollider = meshObject.AddComponent<MeshCollider>();
        }
        
        // Ustaw materiał
        if (material != null)
        {
            meshRenderer.material = material;
        }
        else
        {
            meshRenderer.material = CreateDefaultMaterial();
        }
        
        // Oblicz bounds
        bounds = new Bounds(worldPosition + new Vector3(chunkSize / 2f, 0, chunkSize / 2f), 
                           new Vector3(chunkSize, 1000, chunkSize));
        
        IsVisible = false;
    }

    public void SetMesh(Mesh mesh)
    {
        meshFilter.mesh = mesh;
        
        if (meshCollider != null)
        {
            meshCollider.sharedMesh = mesh;
        }
    }

    public void UpdateBounds(float maxHeight)
    {
        Vector3 center = bounds.center;
        center.y = maxHeight / 2f;
        bounds = new Bounds(center, new Vector3(bounds.size.x, maxHeight, bounds.size.z));
    }

    public void Destroy()
    {
        if (meshObject != null)
        {
            Object.Destroy(meshObject);
        }
    }

    Material CreateDefaultMaterial()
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
}
