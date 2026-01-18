using UnityEngine;

/// <summary>
/// Helper do szybkiego setupu gracza FPS w scenie.
/// Użyj: Tools -> Procedural Terrain -> Create FPS Player
/// </summary>
public static class PlayerSetupHelper
{
#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/Procedural Terrain/Create FPS Player")]
    public static void CreateFPSPlayer()
    {
        // Sprawdź czy już istnieje
        FirstPersonController existing = Object.FindObjectOfType<FirstPersonController>();
        if (existing != null)
        {
            Debug.LogWarning("⚠️ Player już istnieje w scenie!");
            UnityEditor.Selection.activeGameObject = existing.gameObject;
            return;
        }

        // Stwórz gracza
        GameObject player = new GameObject("Player");
        player.tag = "Player";
        player.layer = LayerMask.NameToLayer("Default");

        // Dodaj CharacterController - BARDZO MAŁY gracz!
        CharacterController controller = player.AddComponent<CharacterController>();
        controller.radius = 0.15f;     // 0.3 -> 0.15 (bardzo wąski)
        controller.height = 1.0f;      // 1.8 -> 1.0 (bardzo niski)
        controller.center = new Vector3(0, 0.5f, 0);  // 0.9 -> 0.5
        controller.skinWidth = 0.05f;  // 0.08 -> 0.05
        controller.minMoveDistance = 0.001f;

        // Dodaj FirstPersonController
        FirstPersonController fpsController = player.AddComponent<FirstPersonController>();

        // Dodaj PlayerTerrainSpawner (automatycznie ustawi gracza na terenie)
        PlayerTerrainSpawner spawner = player.AddComponent<PlayerTerrainSpawner>();
        spawner.spawnHeightAboveTerrain = 2f;

        // Dodaj FallRespawn (zapobiega spadaniu przez dziury)
        FallRespawn fallRespawn = player.AddComponent<FallRespawn>();
        fallRespawn.fallThreshold = -30f;

        // Stwórz kamerę - bardzo nisko (mały gracz)
        GameObject cameraObject = new GameObject("PlayerCamera");
        cameraObject.transform.parent = player.transform;
        cameraObject.transform.localPosition = new Vector3(0, 0.8f, 0);  // 1.4 -> 0.8 (bardzo nisko)
        cameraObject.transform.localRotation = Quaternion.identity;
        cameraObject.tag = "MainCamera";
        
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 75f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 1000f;

        // AudioListener
        cameraObject.AddComponent<AudioListener>();

        // Przypisz kamerę do FPS controllera
        fpsController.playerCamera = camera;

        // Ustaw startową pozycję (wysoko - spawner ustawi właściwą wysokość)
        player.transform.position = new Vector3(0, 100f, 0);

        // Zaznacz w hierarchii
        UnityEditor.Selection.activeGameObject = player;

        // Zaktualizuj InfiniteTerrainManager jeśli istnieje
        InfiniteTerrainManager terrainManager = Object.FindObjectOfType<InfiniteTerrainManager>();
        if (terrainManager != null)
        {
            terrainManager.viewer = player.transform;
            UnityEditor.EditorUtility.SetDirty(terrainManager);
            Debug.Log("✅ Viewer w InfiniteTerrainManager został ustawiony na gracza!");
        }

        Debug.Log("✅ FPS Player stworzony!\n" +
                  "🎮 WASD - poruszanie\n" +
                  "🏃 Shift - bieg\n" +
                  "⬆️ Space - skok\n" +
                  "🖱️ Mysz - rozglądanie\n" +
                  "⌨️ ESC - odblokuj kursor");
    }

    [UnityEditor.MenuItem("Tools/Procedural Terrain/Setup Infinite Terrain Manager")]
    public static void SetupInfiniteTerrainManager()
    {
        // Sprawdź czy już istnieje
        InfiniteTerrainManager existing = Object.FindObjectOfType<InfiniteTerrainManager>();
        if (existing != null)
        {
            Debug.LogWarning("⚠️ InfiniteTerrainManager już istnieje w scenie!");
            UnityEditor.Selection.activeGameObject = existing.gameObject;
            return;
        }

        // Stwórz manager
        GameObject managerObject = new GameObject("InfiniteTerrainManager");
        InfiniteTerrainManager manager = managerObject.AddComponent<InfiniteTerrainManager>();

        // Podstawowe ustawienia
        manager.chunkSize = 100;
        manager.viewDistance = 3;
        manager.updateInterval = 0.5f;
        manager.generatorType = InfiniteTerrainManager.GeneratorType.PerlinNoise;
        manager.worldSeed = Random.Range(0, 999999);
        
        // Perlin settings
        manager.perlinScale = 40f;
        manager.perlinHeight = 20f;
        manager.perlinOctaves = 3;
        
        manager.generateColliders = true;
        manager.meshDetail = 2;

        // Znajdź gracza jeśli istnieje
        FirstPersonController player = Object.FindObjectOfType<FirstPersonController>();
        if (player != null)
        {
            manager.viewer = player.transform;
            Debug.Log("✅ Viewer ustawiony na gracza!");
        }

        UnityEditor.Selection.activeGameObject = managerObject;
        Debug.Log("✅ InfiniteTerrainManager stworzony!");
    }

    [UnityEditor.MenuItem("Tools/Procedural Terrain/Quick Setup (Player + Terrain)")]
    public static void QuickSetup()
    {
        SetupInfiniteTerrainManager();
        CreateFPSPlayer();
        
        Debug.Log("🎉 Wszystko gotowe! Naciśnij Play!");
    }
#endif
}
