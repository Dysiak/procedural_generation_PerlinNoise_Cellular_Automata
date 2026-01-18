using UnityEngine;

/// <summary>
/// Teleportuje gracza na spawn jeśli spadnie za nisko.
/// Dodaj do gracza jako zabezpieczenie.
/// </summary>
public class FallRespawn : MonoBehaviour
{
    [Header("Respawn Settings")]
    [Tooltip("Jeśli gracz spadnie poniżej tej wysokości - respawn")]
    public float fallThreshold = -15f;  // -50 -> -15 (szybszy respawn)

    [Tooltip("Pozycja respawnu (0,0,0 = środek mapy)")]
    public Vector3 respawnPosition = new Vector3(0, 100f, 0);

    [Tooltip("Automatycznie znajdź teren do respawnu")]
    public bool autoFindSpawnHeight = true;

    [Header("Debug")]
    public bool showWarnings = true;

    private CharacterController characterController;
    private PlayerTerrainSpawner terrainSpawner;

    void Start()
    {
        characterController = GetComponent<CharacterController>();
        terrainSpawner = GetComponent<PlayerTerrainSpawner>();
    }

    void Update()
    {
        // Sprawdź czy gracz spadł za nisko
        if (transform.position.y < fallThreshold)
        {
            if (showWarnings)
            {
                Debug.LogWarning($"⚠️ Gracz spadł za nisko! Respawn...");
            }

            Respawn();
        }
    }

    void Respawn()
    {
        // Wyłącz physics na chwilę
        if (characterController != null)
        {
            characterController.enabled = false;
        }

        // Teleportuj
        if (autoFindSpawnHeight)
        {
            // Użyj raycast żeby znaleźć teren
            RaycastHit hit;
            Vector3 rayStart = new Vector3(respawnPosition.x, 200f, respawnPosition.z);

            if (Physics.Raycast(rayStart, Vector3.down, out hit, 400f))
            {
                transform.position = hit.point + Vector3.up * 5f;
                Debug.Log($"✅ Respawn na wysokości: {hit.point.y:F2}");
            }
            else
            {
                // Fallback do ustawionej pozycji
                transform.position = respawnPosition;
                Debug.Log($"✅ Respawn na pozycji: {respawnPosition}");
            }
        }
        else
        {
            transform.position = respawnPosition;
            Debug.Log($"✅ Respawn na pozycji: {respawnPosition}");
        }

        // Włącz physics
        if (characterController != null)
        {
            characterController.enabled = true;
        }

        // Jeśli ma terrain spawner, użyj go do repositioningu
        if (terrainSpawner != null)
        {
            terrainSpawner.RepositionOnTerrain();
        }
    }

    [ContextMenu("Test Respawn")]
    void TestRespawn()
    {
        Respawn();
    }

    void OnDrawGizmos()
    {
        // Pokaż threshold line
        Gizmos.color = Color.red;
        Vector3 pos = transform.position;
        pos.y = fallThreshold;
        Gizmos.DrawWireCube(pos, new Vector3(50, 0.1f, 50));

        // Pokaż spawn point
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(respawnPosition, 2f);
    }
}
