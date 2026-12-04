using System.Collections.Generic;
using UnityEngine;

// Vecino de Villa Copito. Dormido solo oye; sonámbulo además ve dentro de su cono.
// Si su sospecha llega a 1, Gruñón es descubierto.
public class Villager : MonoBehaviour
{
    public enum Mode { Sleeping, Sleepwalking }

    public static readonly List<Villager> All = new List<Villager>();

    public Mode mode = Mode.Sleepwalking;

    [Header("Patrulla (posiciones en el mundo)")]
    public Vector3[] patrolPoints;
    public float walkSpeed = 1.1f;
    public float waitAtPoint = 1.5f;

    [Header("Sentidos")]
    public float viewDistance = 6.5f;
    public float viewAngle = 70f;
    public float hearingMultiplier = 1f;
    [Tooltip("Sospecha por segundo cuando te ve")]
    public float seeRate = 1.3f;
    [Tooltip("Sospecha por segundo cuando te oye")]
    public float hearRate = 0.5f;
    public float decayRate = 0.3f;

    [Header("Referencias")]
    public Transform eyes;
    public Material visionMaterial;

    public float Suspicion { get; private set; }

    int pointIndex;
    int direction = 1;
    float waitTimer;
    TextMesh indicator;
    Material coneMaterial;
    bool alerted;

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Start()
    {
        CreateIndicator();
        if (mode == Mode.Sleepwalking && visionMaterial != null) CreateVisionCone();
    }

    void Update()
    {
        var gm = GameManager.Instance;
        var player = PlayerController.Instance;
        if (gm == null || player == null) return;
        UpdateIndicator();
        if (!gm.IsPlaying) return;

        Vector3 toPlayer = player.transform.position - transform.position;
        toPlayer.y = 0f;
        float dist = toPlayer.magnitude;

        bool sees = mode == Mode.Sleepwalking && CanSee(player, dist, toPlayer);
        bool hears = dist < player.NoiseRadius * hearingMultiplier;

        if (sees) Suspicion += seeRate * Mathf.Lerp(1.8f, 0.6f, dist / viewDistance) * Time.deltaTime;
        else if (hears) Suspicion += hearRate * Time.deltaTime;
        else Suspicion -= decayRate * Time.deltaTime;
        Suspicion = Mathf.Clamp01(Suspicion);

        // Feedback sonoro la primera vez que algo le parece raro.
        if (Suspicion > 0.5f && !alerted) { alerted = true; AudioFX.Play(AudioFX.Sfx.Alert, 0.6f); }
        if (Suspicion < 0.2f) alerted = false;

        if (Suspicion >= 1f)
        {
            gm.PlayerCaught(this);
            return;
        }

        if (mode == Mode.Sleepwalking)
        {
            if (Suspicion > 0.35f) FaceTowards(toPlayer);
            else Patrol();
        }
    }

    bool CanSee(PlayerController player, float dist, Vector3 toPlayer)
    {
        if (dist > viewDistance) return false;
        if (Vector3.Angle(transform.forward, toPlayer) > viewAngle * 0.5f) return false;

        Vector3 from = eyes != null ? eyes.position : transform.position + Vector3.up * 1.5f;
        Vector3 to = player.transform.position + Vector3.up * 1.2f;
        if (Physics.Linecast(from, to, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
            return hit.transform.IsChildOf(player.transform);
        return true;
    }

    void Patrol()
    {
        if (patrolPoints == null || patrolPoints.Length < 2) return;

        if (waitTimer > 0f)
        {
            waitTimer -= Time.deltaTime;
            return;
        }

        Vector3 target = patrolPoints[pointIndex];
        target.y = transform.position.y;
        Vector3 delta = target - transform.position;
        if (delta.magnitude < 0.1f)
        {
            waitTimer = waitAtPoint;
            // Va y viene por la ruta (ida y vuelta).
            if (pointIndex + direction >= patrolPoints.Length || pointIndex + direction < 0) direction = -direction;
            pointIndex += direction;
            return;
        }

        FaceTowards(delta);
        transform.position = Vector3.MoveTowards(transform.position, target, walkSpeed * Time.deltaTime);
    }

    void FaceTowards(Vector3 dir)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 180f * Time.deltaTime);
    }

    // ----------------- Feedback visual -----------------

    void CreateIndicator()
    {
        var go = new GameObject("Indicador");
        go.transform.SetParent(transform, false);
        indicator = go.AddComponent<TextMesh>();
        indicator.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        go.GetComponent<MeshRenderer>().sharedMaterial = indicator.font.material;
        indicator.fontSize = 64;
        indicator.characterSize = 0.08f;
        indicator.anchor = TextAnchor.MiddleCenter;
        indicator.alignment = TextAlignment.Center;
        indicator.fontStyle = FontStyle.Bold;
    }

    void UpdateIndicator()
    {
        if (indicator == null) return;
        Vector3 head = eyes != null ? eyes.position : transform.position + Vector3.up * 1.6f;
        indicator.transform.position = head + Vector3.up * 0.7f;
        if (Camera.main != null) indicator.transform.rotation = Camera.main.transform.rotation;

        if (Suspicion > 0.66f) { indicator.text = "!"; indicator.color = new Color(1f, 0.25f, 0.2f); }
        else if (Suspicion > 0.25f) { indicator.text = "?"; indicator.color = new Color(1f, 0.85f, 0.2f); }
        else if (mode == Mode.Sleeping) { indicator.text = "z z"; indicator.color = new Color(0.8f, 0.9f, 1f); }
        else indicator.text = "";

        if (coneMaterial != null)
        {
            Color c = Color.Lerp(new Color(1f, 0.95f, 0.6f, 0.18f), new Color(1f, 0.2f, 0.15f, 0.35f), Suspicion);
            coneMaterial.color = c;
        }
    }

    // Abanico plano en el piso que muestra lo que el sonámbulo puede ver.
    void CreateVisionCone()
    {
        const int segments = 24;
        var vertices = new Vector3[segments + 2];
        var triangles = new int[segments * 3];
        vertices[0] = Vector3.zero;
        for (int i = 0; i <= segments; i++)
        {
            float a = Mathf.Lerp(-viewAngle * 0.5f, viewAngle * 0.5f, i / (float)segments) * Mathf.Deg2Rad;
            vertices[i + 1] = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * viewDistance;
        }
        for (int i = 0; i < segments; i++)
        {
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = i + 1;
            triangles[i * 3 + 2] = i + 2;
        }
        var mesh = new Mesh { name = "VisionCone", vertices = vertices, triangles = triangles };
        mesh.RecalculateNormals();

        var go = new GameObject("ConoDeVision");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0.12f, 0f);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        coneMaterial = new Material(visionMaterial);
        r.sharedMaterial = coneMaterial;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
