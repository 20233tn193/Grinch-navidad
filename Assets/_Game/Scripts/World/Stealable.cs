using System.Collections.Generic;
using UnityEngine;

// Cualquier cosa navideña que Gruñón puede meter a su saco.
public class Stealable : MonoBehaviour
{
    // Lista de todos los robables activos; así el Interactor no usa física para buscarlos.
    public static readonly List<Stealable> All = new List<Stealable>();

    public string displayName = "Regalo";
    public int points = 10;
    [Tooltip("Segundos que hay que mantener E")]
    public float holdTime = 0.5f;
    [Tooltip("Radio del objeto, para medir la distancia desde su borde")]
    public float interactRadius = 0.5f;
    [Tooltip("Si es obligatorio para dar la casa por saqueada")]
    public bool required = true;
    [Tooltip("Ruido (radio en m) mientras lo robas; 0 = silencioso")]
    public float noiseWhileStealing = 0f;
    public Color fxColor = new Color(0.4f, 1f, 0.4f);

    public House House { get; private set; }
    public bool Stolen { get; private set; }

    void Awake() => House = GetComponentInParent<House>();

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    public void Steal()
    {
        if (Stolen) return;
        Stolen = true;
        FX.Poof(transform.position + Vector3.up * 0.5f, fxColor);
        AudioFX.Play(points >= 25 ? AudioFX.Sfx.Big : AudioFX.Sfx.Steal);
        GameManager.Instance.OnItemStolen(this);
        gameObject.SetActive(false);
    }

    // Final feliz: todo regresa a su lugar.
    public void Restore()
    {
        Stolen = false;
        gameObject.SetActive(true);
        FX.Poof(transform.position + Vector3.up * 0.5f, new Color(1f, 0.85f, 0.3f), 15);
    }
}
