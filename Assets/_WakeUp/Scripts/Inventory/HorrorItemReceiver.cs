using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Ponlo en el objeto del escenario donde se usa algo (puerta, cofre, proyector...).
/// Necesita un Collider en él o en sus hijos.
/// </summary>
public class HorrorItemReceiver : MonoBehaviour
{
    [SerializeField] private HorrorItemData objetoNecesario;
    [SerializeField] private float distancia = 2.5f;
    [SerializeField] private bool gastarObjeto = true;
    [SerializeField] private bool soloUnaVez = true;
    [SerializeField] private UnityEvent alUsar;
    [Tooltip("Se puede usar sin mirar nada (linterna...).")]
    [SerializeField] private bool sinMirar = false;
    [Tooltip("Opcional: objeto que se enciende o apaga cada vez.")]
    [SerializeField] private GameObject encenderApagar;

    private static readonly List<HorrorItemReceiver> active = new List<HorrorItemReceiver>();
    private bool used;

    private void OnEnable() => active.Add(this);
    private void OnDisable() => active.Remove(this);

    /// <summary>True si en la escena queda algún sitio donde usar ese objeto.</summary>
    public static bool IsUsable(HorrorItemData item) =>
        active.Exists(r => r.objetoNecesario == item && !(r.soloUnaVez && r.used));

    /// <summary>Receptor que el jugador está mirando y que acepta ese objeto, o null.</summary>
    public static HorrorItemReceiver Find(HorrorItemData item)
    {
        Camera cam = Camera.main;
        if (cam != null && Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit hit, 20f))
            foreach (HorrorItemReceiver receiver in active)
                if (receiver.Accepts(item) && !receiver.sinMirar && hit.distance <= receiver.distancia &&
                    hit.transform.IsChildOf(receiver.transform))
                    return receiver;

        return active.Find(r => r.Accepts(item) && r.sinMirar);
    }

    private bool Accepts(HorrorItemData item) => objetoNecesario == item && !(soloUnaVez && used);

    public void Use()
    {
        used = true;
        if (gastarObjeto && HorrorInventory.Instance != null)
            HorrorInventory.Instance.RemoveItem(objetoNecesario.itemId);
        if (encenderApagar != null) encenderApagar.SetActive(!encenderApagar.activeSelf);
        alUsar.Invoke();
    }
}