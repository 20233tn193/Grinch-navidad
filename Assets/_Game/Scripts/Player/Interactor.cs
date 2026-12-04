using UnityEngine;
using UnityEngine.InputSystem;

// Busca el objeto robable más cercano y lo roba al mantener E.
public class Interactor : MonoBehaviour
{
    public float reach = 1.4f;

    Stealable current;
    float progress;
    PlayerController player;

    void Awake() => player = GetComponent<PlayerController>();

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        if (!gm.IsPlaying)
        {
            progress = 0f;
            gm.UI.SetPrompt(null, 0f);
            return;
        }

        Stealable best = null;
        float bestDistance = float.MaxValue;
        foreach (var s in Stealable.All)
        {
            Vector3 d = s.transform.position - transform.position;
            d.y = 0f;
            float dist = d.magnitude - s.interactRadius;
            if (dist < reach && dist < bestDistance)
            {
                best = s;
                bestDistance = dist;
            }
        }

        if (best != current)
        {
            current = best;
            progress = 0f;
        }
        if (current == null)
        {
            gm.UI.SetPrompt(null, 0f);
            return;
        }

        var kb = Keyboard.current;
        bool held = kb != null && kb.eKey.isPressed;
        if (held)
        {
            progress += Time.deltaTime / Mathf.Max(0.05f, current.holdTime);
            if (current.noiseWhileStealing > 0f) player.AddNoiseSpike(current.noiseWhileStealing, 0.2f);
            if (progress >= 1f)
            {
                current.Steal();
                current = null;
                progress = 0f;
                gm.UI.SetPrompt(null, 0f);
                return;
            }
        }
        else
        {
            progress = Mathf.Max(0f, progress - Time.deltaTime * 2f);
        }

        gm.UI.SetPrompt(GameText.Steal(current.displayName, current.points), progress);
    }
}
