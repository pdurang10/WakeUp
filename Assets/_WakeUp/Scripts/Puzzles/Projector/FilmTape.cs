using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

/// <summary>Datos de una cinta. Crear con: clic derecho > Create > Juego > Cinta de película.</summary>
[CreateAssetMenu(menuName = "Juego/Cinta de película", fileName = "NuevaCinta")]
public class FilmTape : ScriptableObject
{
    public string tapeName = "Cinta";
    public VideoClip video;
    [Range(0f, 1f)] public float volume = 1f;

    [Tooltip("Ficha con la que aparece en el inventario.")]
    public HorrorItemData ficha;
}

/// <summary>Cintas que lleva el jugador.</summary>
public static class TapeInventory
{
    public static readonly List<FilmTape> Tapes = new List<FilmTape>();
    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { Tapes.Clear(); Changed = null; }

    public static void Add(FilmTape tape)
    {
        if (tape == null || Tapes.Contains(tape)) return;
        Tapes.Add(tape);

        if (HorrorInventory.Instance != null)
            HorrorInventory.Instance.AddItem(tape.ficha);

        Changed?.Invoke();
    }
}