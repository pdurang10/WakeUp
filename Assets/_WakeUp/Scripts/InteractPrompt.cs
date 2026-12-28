using UnityEngine;

/// <summary>
/// Muestra "E: Interactuar" cuando hay un coleccionable al alcance.
/// Se crea solo al arrancar: no hay que anadirlo a ningun objeto.
/// </summary>
public class InteractPrompt : MonoBehaviour
{
    private PlayerInteractor player;
    private GUIStyle style;
    private bool visible;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        DontDestroyOnLoad(new GameObject("InteractPrompt", typeof(InteractPrompt)));
    }

    private void Update()
    {
        visible = false;
        if (Time.timeScale == 0f) return; // inventario o inspeccion abiertos
        if (player == null) player = FindAnyObjectByType<PlayerInteractor>();
        if (player == null) return;

        // El mismo rayo que usa PlayerInteractor
        Transform eye = player.transform;
        if (Physics.Raycast(eye.position, eye.forward, out RaycastHit hit, player.distance))
            visible = hit.collider.GetComponentInParent<HorrorCollectiblePickup>() != null;

        // Figuras que huyen, ya cansadas
        if (!visible)
            foreach (CollectibleMover m in FindObjectsByType<CollectibleMover>(FindObjectsSortMode.None))
                if (m.CanCatch) { visible = true; break; }
    }

    private void OnGUI()
    {
        if (!visible) return;
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter };
            style.normal.textColor = Color.white;
        }
        style.fontSize = Mathf.RoundToInt(Screen.height * 0.028f);
        float w = Screen.height * 0.3f, h = Screen.height * 0.055f;
        GUI.Box(new Rect((Screen.width - w) / 2f, Screen.height * 0.72f, w, h), "E: Interactuar", style);
    }
}
