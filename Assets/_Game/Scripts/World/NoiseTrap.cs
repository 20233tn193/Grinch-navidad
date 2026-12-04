using UnityEngine;

// Juguete tirado en el piso: si lo pisas sin ir agachado, rechina y hace mucho ruido.
public class NoiseTrap : MonoBehaviour
{
    public float radius = 0.9f;
    public float noise = 11f;
    public float cooldown = 2f;

    float timer;
    bool warned;

    void Update()
    {
        var gm = GameManager.Instance;
        var player = PlayerController.Instance;
        if (gm == null || player == null || !gm.IsPlaying) return;

        timer -= Time.deltaTime;
        Vector3 d = player.transform.position - transform.position;
        d.y = 0f;
        if (d.magnitude > radius || player.IsSneaking || timer > 0f) return;

        timer = cooldown;
        player.AddNoiseSpike(noise, 0.8f);
        AudioFX.Play(AudioFX.Sfx.Squeak);
        FX.Poof(transform.position + Vector3.up * 0.3f, new Color(1f, 0.6f, 0.2f), 12);
        if (!warned)
        {
            warned = true;
            gm.UI.Toast(GameText.HintTrap, new Color(1f, 0.6f, 0.3f));
        }
    }
}
