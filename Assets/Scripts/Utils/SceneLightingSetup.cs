using UnityEngine;

/// <summary>
/// Automatycznie dodaje oświetlenie i niebo do sceny jeśli ich nie ma
/// </summary>
public class SceneLightingSetup : MonoBehaviour
{
    [Header("Lighting")]
    [Tooltip("Intensywność światła słonecznego")]
    public float lightIntensity = 1.2f;
    
    [Tooltip("Kolor światła słonecznego")]
    public Color lightColor = new Color(1f, 0.95f, 0.8f);
    
    [Header("Skybox")]
    [Tooltip("Kolor górnej części nieba")]
    public Color skyTopColor = new Color(0.4f, 0.7f, 1f);
    
    [Tooltip("Kolor środkowej części nieba")]
    public Color skyMiddleColor = new Color(0.6f, 0.8f, 1f);
    
    [Tooltip("Kolor horyzontu")]
    public Color skyHorizonColor = new Color(0.8f, 0.9f, 1f);
    
    [Tooltip("Kolor ziemi")]
    public Color groundColor = new Color(0.4f, 0.3f, 0.2f);
    
    private Light directionalLight;

    void Start()
    {
        SetupLighting();
        SetupSkybox();
        SetupFog();
    }

    void SetupLighting()
    {
        // Znajdź lub stwórz Directional Light
        directionalLight = FindObjectOfType<Light>();
        
        if (directionalLight == null || directionalLight.type != LightType.Directional)
        {
            GameObject lightGO = new GameObject("Directional Light");
            directionalLight = lightGO.AddComponent<Light>();
            directionalLight.type = LightType.Directional;
        }
        
        // Ustaw parametry światła
        directionalLight.intensity = lightIntensity;
        directionalLight.color = lightColor;
        directionalLight.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        directionalLight.shadows = LightShadows.Soft;
        
        // Ambient light
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = skyMiddleColor;
        RenderSettings.ambientEquatorColor = skyHorizonColor;
        RenderSettings.ambientGroundColor = groundColor;
        RenderSettings.ambientIntensity = 1.0f;
    }

    void SetupSkybox()
    {
        // Stwórz prosty proceduralny skybox
        Material skyboxMat = new Material(Shader.Find("Skybox/Procedural"));
        
        if (skyboxMat != null)
        {
            skyboxMat.SetColor("_SkyTint", skyTopColor);
            skyboxMat.SetColor("_GroundColor", groundColor);
            skyboxMat.SetFloat("_SunSize", 0.04f);
            skyboxMat.SetFloat("_SunSizeConvergence", 5f);
            skyboxMat.SetFloat("_AtmosphereThickness", 1.0f);
            skyboxMat.SetFloat("_Exposure", 1.3f);
            
            RenderSettings.skybox = skyboxMat;
            
            // Odśwież skybox
            DynamicGI.UpdateEnvironment();
        }
    }

    void SetupFog()
    {
        // Włącz mgłę dla lepszej głębi
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.7f, 0.8f, 0.9f);
        RenderSettings.fogStartDistance = 50f;
        RenderSettings.fogEndDistance = 500f;
    }

    void Update()
    {
        // Aktualizuj parametry w czasie rzeczywistym
        if (directionalLight != null)
        {
            directionalLight.intensity = lightIntensity;
            directionalLight.color = lightColor;
        }
        
        RenderSettings.ambientSkyColor = skyMiddleColor;
        RenderSettings.ambientEquatorColor = skyHorizonColor;
        RenderSettings.ambientGroundColor = groundColor;
    }

    // Opcjonalnie: zmiana pory dnia
    [ContextMenu("Day Time")]
    void SetDayTime()
    {
        lightIntensity = 1.2f;
        lightColor = new Color(1f, 0.95f, 0.8f);
        skyTopColor = new Color(0.4f, 0.7f, 1f);
    }

    [ContextMenu("Sunset Time")]
    void SetSunsetTime()
    {
        lightIntensity = 0.8f;
        lightColor = new Color(1f, 0.6f, 0.3f);
        skyTopColor = new Color(1f, 0.5f, 0.3f);
    }

    [ContextMenu("Night Time")]
    void SetNightTime()
    {
        lightIntensity = 0.3f;
        lightColor = new Color(0.5f, 0.6f, 0.8f);
        skyTopColor = new Color(0.05f, 0.05f, 0.15f);
    }
}
