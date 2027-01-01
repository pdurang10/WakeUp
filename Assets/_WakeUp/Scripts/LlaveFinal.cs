using System.Collections;
using UnityEngine;

// La llave del despacho: al guardarla empieza el final.
public class LlaveFinal : MonoBehaviour
{
    public HorrorItemData llaveItem;
    public Escotilla escotilla;
    public Transform[] peluches, sitiosNuevos;
    public AudioClip sonidoLlave, portazo, risas;

    public static bool Conseguida;
    bool cogida;

    void Awake() => Conseguida = false;

    void Update()
    {
        if (cogida || Time.timeScale == 0f || !Interaccion.Mira(transform, 2.2f)) return;
        Monedero.Yo.Aviso("[E] Examinar la llave");
        if (!Monedero.TeclaE()) return;
        var ui = FindFirstObjectByType<HorrorCollectibleInspectionUI>(FindObjectsInactive.Include);
        if (!ui || !llaveItem) { Debug.LogError("Falta la inspección o ejecutar Tools > Conectar bunker al inventario."); return; }
        if (ui.Open(llaveItem, null)) StartCoroutine(Final(ui));
    }

    IEnumerator Final(HorrorCollectibleInspectionUI ui)
    {
        cogida = true;
        while (ui.IsOpen) yield return null;
        if (!HorrorInventory.Instance.HasItem(llaveItem.itemId)) { cogida = false; yield break; }   // canceló

        Conseguida = true;
        Interaccion.Sonar(sonidoLlave);
        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        yield return new WaitForSeconds(1f);

        Parpadeo[] lamparas = transform.root.GetComponentsInChildren<Parpadeo>();
        foreach (var l in lamparas) l.apagada = true;
        Interaccion.Sonar(portazo);
        yield return escotilla.Fundido(0f, 0.97f, 0.1f);

        for (int i = 0; i < peluches.Length && i < sitiosNuevos.Length; i++)
            peluches[i].SetPositionAndRotation(sitiosNuevos[i].position, sitiosNuevos[i].rotation);
        yield return new WaitForSeconds(0.8f);
        Interaccion.Sonar(risas);
        yield return new WaitForSeconds(3.5f);

        yield return escotilla.Fundido(0.97f, 0f, 0.3f);
        foreach (var l in lamparas)
        {
            l.apagada = false;
            l.probabilidad = 0.45f;
        }
        Monedero.Yo.Mensaje("Se han movido. Sal de aquí. YA.", 6f);
    }
}