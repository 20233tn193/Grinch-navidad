using UnityEngine;

// Puerta con bisagra: se abre sola cuando Gruñón se acerca (si no tiene candado).
public class Door : MonoBehaviour
{
    public Transform hinge;
    [Tooltip("Grados que gira al abrirse (negativo = hacia adentro de la casa)")]
    public float openAngle = -100f;
    public float openDistance = 2.6f;
    [Tooltip("Grados por segundo")]
    public float speed = 220f;
    public bool locked;
    public GameObject padlock;

    float angle;
    bool isOpen;
    bool warned;

    void Update()
    {
        var player = PlayerController.Instance;
        bool near = false;
        if (player != null)
        {
            Vector3 d = player.transform.position - transform.position;
            d.y = 0f;
            near = d.magnitude < openDistance;
        }

        // Aviso cuando intentas entrar a la casa cerrada.
        if (locked && near && !warned && GameManager.Instance != null && GameManager.Instance.IsPlaying)
        {
            warned = true;
            GameManager.Instance.UI.Toast(GameText.FinalLocked, new Color(1f, 0.6f, 0.6f));
        }
        if (!near) warned = false;

        bool open = near && !locked;
        if (open != isOpen)
        {
            isOpen = open;
            AudioFX.Play(AudioFX.Sfx.Door, 0.5f);
        }

        angle = Mathf.MoveTowards(angle, open ? openAngle : 0f, speed * Time.deltaTime);
        if (hinge != null) hinge.localRotation = Quaternion.Euler(0f, angle, 0f);
    }

    public void Unlock()
    {
        locked = false;
        if (padlock != null)
        {
            FX.Poof(padlock.transform.position, new Color(1f, 0.85f, 0.3f), 40);
            padlock.SetActive(false);
        }
    }
}
