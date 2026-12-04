using System.Collections.Generic;
using UnityEngine;

// Una casa de Villa Copito: sabe qué hay que robar en ella y esconde el techo cuando entras.
public class House : MonoBehaviour
{
    public int index;
    public string houseName = "Casa";
    public bool isFinalHouse;
    [Tooltip("Tamaño del interior (ancho, alto, fondo) en metros")]
    public Vector3 size = new Vector3(14f, 4f, 12f);
    public GameObject roof;
    public GameObject lockedDoor;

    public List<Stealable> Items { get; private set; } = new List<Stealable>();
    public int RequiredTotal { get; private set; }
    public bool IsComplete => RequiredStolen >= RequiredTotal;
    public bool IsUnlocked => lockedDoor == null || !lockedDoor.activeSelf;
    public bool PlayerInside { get; private set; }

    public int RequiredStolen
    {
        get
        {
            int n = 0;
            foreach (var item in Items) if (item.required && item.Stolen) n++;
            return n;
        }
    }

    void Awake()
    {
        Items.AddRange(GetComponentsInChildren<Stealable>(true));
        foreach (var item in Items) if (item.required) RequiredTotal++;
    }

    void Update()
    {
        var player = PlayerController.Instance;
        if (player == null) return;

        // Revisamos con una caja (Bounds) en vez de un trigger: es más simple y no depende de la física.
        var bounds = new Bounds(transform.position + Vector3.up * size.y * 0.5f, size);
        bool inside = bounds.Contains(player.transform.position + Vector3.up * 0.5f);
        if (inside == PlayerInside) return;

        PlayerInside = inside;
        if (roof != null) roof.SetActive(!inside);
        if (inside && GameManager.Instance != null) GameManager.Instance.OnEnterHouse(this);
    }

    public void Unlock()
    {
        if (lockedDoor == null) return;
        FX.Poof(lockedDoor.transform.position, new Color(1f, 0.85f, 0.3f), 40);
        lockedDoor.SetActive(false);
    }
}
