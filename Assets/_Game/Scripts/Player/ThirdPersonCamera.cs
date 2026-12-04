using UnityEngine;
using UnityEngine.InputSystem;

// Cámara que orbita detrás de Gruñón con el mouse, no se voltea y no atraviesa paredes.
public class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;
    public float distance = 6f;
    public float minDistance = 1f;
    public float height = 1.7f;
    public float minPitch = -5f;
    public float maxPitch = 65f;
    public float collisionRadius = 0.3f;

    public static float Sensitivity
    {
        get => PlayerPrefs.GetFloat("mouse_sens", 0.12f);
        set => PlayerPrefs.SetFloat("mouse_sens", Mathf.Clamp(value, 0.02f, 0.5f));
    }

    float yaw;
    float pitch = 20f;
    float currentDistance;
    bool hasFocus;
    Vector3 focusPosition, focusLookAt;

    void Start()
    {
        if (target != null) yaw = target.eulerAngles.y;
        currentDistance = distance;
    }

    // Para escenas de diálogo: la cámara se mueve a un punto fijo.
    public void SetFocus(Vector3 position, Vector3 lookAt)
    {
        hasFocus = true;
        focusPosition = position;
        focusLookAt = lookAt;
    }

    public void ClearFocus() => hasFocus = false;

    void LateUpdate()
    {
        if (target == null) return;

        if (hasFocus)
        {
            float k = 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime);
            transform.position = Vector3.Lerp(transform.position, focusPosition, k);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(focusLookAt - transform.position), k);
            return;
        }

        var gm = GameManager.Instance;
        bool canLook = gm == null || gm.IsPlaying;
        if (canLook && Mouse.current != null)
        {
            // El delta del mouse ya viene en píxeles por cuadro: no se multiplica por deltaTime.
            Vector2 delta = Mouse.current.delta.ReadValue() * Sensitivity;
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, minPitch, maxPitch);
        }

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 pivot = target.position + Vector3.up * height;
        Vector3 back = rotation * Vector3.back;

        // Si hay una pared entre Gruñón y la cámara, la acercamos.
        float wanted = distance;
        var hits = Physics.SphereCastAll(pivot, collisionRadius, back, distance, ~0, QueryTriggerInteraction.Ignore);
        foreach (var hit in hits)
        {
            if (hit.transform.IsChildOf(target)) continue;
            if (hit.distance <= 0f) continue;
            wanted = Mathf.Min(wanted, Mathf.Max(minDistance, hit.distance));
        }
        currentDistance = wanted < currentDistance
            ? wanted
            : Mathf.Lerp(currentDistance, wanted, 1f - Mathf.Exp(-6f * Time.deltaTime));

        transform.position = pivot + back * currentDistance;
        transform.rotation = rotation;
    }
}
