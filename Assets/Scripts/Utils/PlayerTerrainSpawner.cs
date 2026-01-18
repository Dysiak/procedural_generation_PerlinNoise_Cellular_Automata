using UnityEngine;
using System.Collections;

/// <summary>
/// Automatycznie ustawia gracza na terenie po jego wygenerowaniu.
/// Dodaj do obiektu Player.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerTerrainSpawner : MonoBehaviour
{
    [Header("Spawn Settings")]
    [Tooltip("Wysokość nad terenem przy spawnie")]
    public float spawnHeightAboveTerrain = 2f;

    [Tooltip("Maksymalny czas oczekiwania na teren (sekundy)")]
    public float maxWaitTime = 5f;

    [Tooltip("Wysokość raycast do szukania terenu")]
    public float raycastHeight = 200f;

    [Header("Debug")]
    public bool debugMode = true;

    private CharacterController characterController;
    private InfiniteTerrainManager terrainManager;
    private bool isPositioned = false;

    void Start()
    {
        characterController = GetComponent<CharacterController>();
        terrainManager = FindObjectOfType<InfiniteTerrainManager>();

        if (terrainManager == null)
        {
            Debug.LogError("❌ Nie znaleziono InfiniteTerrainManager w scenie!");
            return;
        }

        // Wyłącz fizikę na chwilę
        if (characterController != null)
        {
            characterController.enabled = false;
        }

        StartCoroutine(WaitForTerrainAndPosition());
    }

    IEnumerator WaitForTerrainAndPosition()
    {
        if (debugMode)
            Debug.Log("⏳ Czekam na wygenerowanie terenu pod graczem...");

        float waitedTime = 0f;
        bool foundTerrain = false;

        // Poczekaj aż teren pod graczem się wygeneruje
        while (waitedTime < maxWaitTime && !foundTerrain)
        {
            yield return new WaitForSeconds(0.2f);
            waitedTime += 0.2f;

            // Sprawdź czy jest teren pod graczem
            RaycastHit hit;
            Vector3 rayStart = transform.position + Vector3.up * raycastHeight;

            if (Physics.Raycast(rayStart, Vector3.down, out hit, raycastHeight * 2f))
            {
                // Znaleziono teren!
                foundTerrain = true;

                // Ustaw gracza na terenie
                Vector3 newPos = hit.point + Vector3.up * spawnHeightAboveTerrain;
                transform.position = newPos;

                if (debugMode)
                    Debug.Log($"✅ Gracz ustawiony na terenie! Wysokość: {hit.point.y:F2}");

                break;
            }
        }

        if (!foundTerrain)
        {
            Debug.LogWarning($"⚠️ Nie znaleziono terenu po {maxWaitTime}s - ustawiam domyślną wysokość");
            // Ustaw na bezpieczną wysokość
            transform.position = new Vector3(transform.position.x, 50f, transform.position.z);
        }

        // Włącz z powrotem fizykę
        if (characterController != null)
        {
            characterController.enabled = true;
        }

        isPositioned = true;
    }

    // Funkcja do ręcznego repositioning
    [ContextMenu("Reposition On Terrain")]
    public void RepositionOnTerrain()
    {
        RaycastHit hit;
        Vector3 rayStart = transform.position + Vector3.up * raycastHeight;

        if (Physics.Raycast(rayStart, Vector3.down, out hit, raycastHeight * 2f))
        {
            Vector3 newPos = hit.point + Vector3.up * spawnHeightAboveTerrain;
            transform.position = newPos;
            Debug.Log($"✅ Gracz przesunięty na teren! Wysokość: {hit.point.y:F2}");
        }
        else
        {
            Debug.LogWarning("⚠️ Nie znaleziono terenu pod graczem!");
        }
    }

    void OnDrawGizmos()
    {
        if (!debugMode || !Application.isPlaying) return;

        // Pokaż raycast w dół
        Vector3 rayStart = transform.position + Vector3.up * raycastHeight;
        Gizmos.color = isPositioned ? Color.green : Color.yellow;
        Gizmos.DrawLine(rayStart, transform.position - Vector3.up * raycastHeight);
        Gizmos.DrawWireSphere(transform.position, 1f);
    }
}
