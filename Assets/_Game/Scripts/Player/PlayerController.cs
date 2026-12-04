using UnityEngine;
using UnityEngine.InputSystem;

// Movimiento en tercera persona de Gruñón y cuánto ruido hace al moverse.
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance { get; private set; }

    [Header("Velocidad (metros por segundo)")]
    public float sneakSpeed = 2.2f;
    public float walkSpeed = 4.2f;
    public float runSpeed = 7.5f;
    public float turnSpeed = 720f;
    public float gravity = -20f;

    [Header("Ruido: radio (m) en el que los vecinos te oyen")]
    public float sneakNoise = 1.2f;
    public float walkNoise = 4.5f;
    public float runNoise = 10f;

    [Header("Referencias")]
    public Transform cameraTransform;
    public Transform visual;   // modelo que se balancea al caminar
    public Transform sack;     // saco que crece con el botín

    public bool CanMove { get; set; } = true;
    public float NoiseRadius { get; private set; }
    public bool IsSneaking { get; private set; }
    public float MaxNoise => runNoise;

    CharacterController controller;
    float verticalVelocity;
    float spikeRadius, spikeTimer;
    float bobTime;
    Vector3 sackBaseScale;
    float sackFill;

    void Awake()
    {
        Instance = this;
        controller = GetComponent<CharacterController>();
        if (sack != null) sackBaseScale = sack.localScale;
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
    }

    void Update()
    {
        Vector2 input = Vector2.zero;
        bool sneak = false, run = false;
        var kb = Keyboard.current;

        if (CanMove && kb != null)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1f;
            sneak = kb.leftCtrlKey.isPressed || kb.cKey.isPressed;
            run = !sneak && kb.leftShiftKey.isPressed;
        }
        input = Vector2.ClampMagnitude(input, 1f);

        // El movimiento es relativo a hacia dónde mira la cámara.
        Vector3 move = Vector3.zero;
        if (input.sqrMagnitude > 0.01f)
        {
            Vector3 forward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = new Vector3(forward.z, 0f, -forward.x);
            float speed = sneak ? sneakSpeed : run ? runSpeed : walkSpeed;
            move = (forward * input.y + right * input.x) * speed;

            Quaternion target = Quaternion.LookRotation(move);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
        }
        IsSneaking = sneak;

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;
        controller.Move((move + Vector3.up * verticalVelocity) * Time.deltaTime);

        // Ruido: depende de cómo te mueves, más los picos (pisar juguetes, robar cosas grandes).
        bool moving = move.sqrMagnitude > 0.01f;
        float noise = !moving ? 0f : sneak ? sneakNoise : run ? runNoise : walkNoise;
        if (spikeTimer > 0f)
        {
            spikeTimer -= Time.deltaTime;
            noise = Mathf.Max(noise, spikeRadius);
        }
        NoiseRadius = noise;

        Animate(moving ? move.magnitude : 0f, sneak);
    }

    public void AddNoiseSpike(float radius, float duration)
    {
        spikeRadius = spikeTimer > 0f ? Mathf.Max(spikeRadius, radius) : radius;
        spikeTimer = Mathf.Max(spikeTimer, duration);
    }

    // 0 = saco vacío, 1 = saco lleno.
    public void SetLoot(float fill01)
    {
        sackFill = Mathf.Clamp01(fill01);
    }

    void Animate(float speed, bool sneak)
    {
        if (visual != null)
        {
            bobTime += Time.deltaTime * (speed > 0f ? 2.2f + speed : 0f);
            float bob = speed > 0f ? Mathf.Abs(Mathf.Sin(bobTime * 3f)) * 0.08f : 0f;
            float squash = sneak ? 0.82f : 1f;
            visual.localPosition = new Vector3(0f, bob, 0f);
            visual.localScale = Vector3.Lerp(visual.localScale, new Vector3(1f, squash, 1f), 10f * Time.deltaTime);
        }
        if (sack != null)
        {
            Vector3 target = sackBaseScale * (0.6f + sackFill * 1.4f);
            sack.localScale = Vector3.Lerp(sack.localScale, target, 5f * Time.deltaTime);
        }
    }
}
