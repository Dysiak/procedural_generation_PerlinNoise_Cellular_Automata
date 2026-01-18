using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class TerrainPerformanceMonitor : MonoBehaviour
{
    [Header("Referencje")]
    public InfiniteTerrainManager terrainManager;
    
    [Header("Ustawienia")]
    public bool showStats = true;
    public KeyCode toggleKey = KeyCode.F3;
    
    [Header("Statystyki")]
    public List<float> generationTimes = new List<float>();
    public int maxSamples = 100;
    
    // FPS
    private float deltaTime = 0f;
    private List<float> fpsSamples = new List<float>();
    
    // Style GUI
    private GUIStyle boxStyle;
    private GUIStyle labelStyle;
    private bool stylesInitialized = false;
    
    void Update()
    {
        // Toggle stats
        if (Input.GetKeyDown(toggleKey))
        {
            showStats = !showStats;
        }
        
        // Mierz FPS
        deltaTime += (Time.unscaledDeltaTime - deltaTime) * 0.1f;
        float fps = 1.0f / deltaTime;
        
        fpsSamples.Add(fps);
        if (fpsSamples.Count > maxSamples)
        {
            fpsSamples.RemoveAt(0);
        }
    }
    
    public void RecordGenerationTime(float time)
    {
        generationTimes.Add(time);
        if (generationTimes.Count > maxSamples)
        {
            generationTimes.RemoveAt(0);
        }
    }
    
    void OnGUI()
    {
        if (!showStats) return;
        
        InitializeStyles();
        
        // Box w lewym górnym rogu
        GUI.Box(new Rect(10, 10, 300, 280), "", boxStyle);
        
        float yPos = 20;
        float lineHeight = 20;
        
        DrawLabel($"=== PERFORMANCE STATS ===", ref yPos, lineHeight, Color.yellow);
        DrawLabel($"Tryb: {terrainManager.generatorType}", ref yPos, lineHeight, Color.cyan);
        yPos += 10;
        
        // FPS
        if (fpsSamples.Count > 0)
        {
            float avgFPS = fpsSamples.Average();
            float minFPS = fpsSamples.Min();
            float maxFPS = fpsSamples.Max();
            
            Color fpsColor = avgFPS > 50 ? Color.green : avgFPS > 30 ? Color.yellow : Color.red;
            DrawLabel($"FPS: {avgFPS:F1} (min: {minFPS:F0}, max: {maxFPS:F0})", ref yPos, lineHeight, fpsColor);
        }
        
        // Czas generacji
        if (generationTimes.Count > 0)
        {
            float avgTime = generationTimes.Average() * 1000f; // do ms
            float minTime = generationTimes.Min() * 1000f;
            float maxTime = generationTimes.Max() * 1000f;
            
            Color timeColor = avgTime < 50 ? Color.green : avgTime < 100 ? Color.yellow : Color.red;
            DrawLabel($"Gen Time: {avgTime:F2}ms", ref yPos, lineHeight, timeColor);
            DrawLabel($"  min: {minTime:F2}ms, max: {maxTime:F2}ms", ref yPos, lineHeight, Color.white);
        }
        
        yPos += 10;
        
        // Chunki
        if (terrainManager != null)
        {
            DrawLabel($"Active Chunks: {terrainManager.GetActiveChunkCount()}", ref yPos, lineHeight);
            DrawLabel($"View Distance: {terrainManager.viewDistance}", ref yPos, lineHeight);
            DrawLabel($"Chunk Size: {terrainManager.chunkSize}", ref yPos, lineHeight);
            DrawLabel($"Mesh Detail: {terrainManager.meshDetail}", ref yPos, lineHeight);
        }
        
        yPos += 10;
        
        // Geometria
        int totalTris = 0;
        int totalVerts = 0;
        
        MeshFilter[] meshes = FindObjectsOfType<MeshFilter>();
        foreach (var mf in meshes)
        {
            if (mf.sharedMesh != null && mf.gameObject.name.Contains("Chunk"))
            {
                totalTris += mf.sharedMesh.triangles.Length / 3;
                totalVerts += mf.sharedMesh.vertexCount;
            }
        }
        
        DrawLabel($"Total Triangles: {totalTris:N0}", ref yPos, lineHeight);
        DrawLabel($"Total Vertices: {totalVerts:N0}", ref yPos, lineHeight);
        
        yPos += 10;
        
        // Pamięć
        float memoryMB = (System.GC.GetTotalMemory(false) / 1024f / 1024f);
        DrawLabel($"Memory: {memoryMB:F1} MB", ref yPos, lineHeight);
        
        yPos += 10;
        DrawLabel($"[{toggleKey}] Toggle Stats", ref yPos, lineHeight, Color.gray);
    }
    
    void DrawLabel(string text, ref float yPos, float lineHeight, Color? color = null)
    {
        if (!color.HasValue) color = Color.white;
        
        labelStyle.normal.textColor = color.Value;
        GUI.Label(new Rect(20, yPos, 280, lineHeight), text, labelStyle);
        yPos += lineHeight;
    }
    
    void InitializeStyles()
    {
        if (stylesInitialized) return;
        
        boxStyle = new GUIStyle(GUI.skin.box);
        boxStyle.normal.background = MakeTex(2, 2, new Color(0f, 0f, 0f, 0.8f));
        
        labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = 12;
        labelStyle.normal.textColor = Color.white;
        labelStyle.fontStyle = FontStyle.Bold;
        
        stylesInitialized = true;
    }
    
    private Texture2D MakeTex(int width, int height, Color col)
    {
        Color[] pix = new Color[width * height];
        for (int i = 0; i < pix.Length; i++)
        {
            pix[i] = col;
        }
        
        Texture2D result = new Texture2D(width, height);
        result.SetPixels(pix);
        result.Apply();
        return result;
    }
}
