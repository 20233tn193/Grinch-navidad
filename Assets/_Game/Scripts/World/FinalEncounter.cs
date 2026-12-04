using System.Collections;
using UnityEngine;

// Lulú, la niña de la última casa. Cuando Gruñón se acerca empieza el diálogo final
// y el jugador elige el final del juego.
public class FinalEncounter : MonoBehaviour
{
    public float triggerDistance = 3.5f;

    bool started;
    int choice;

    void Update()
    {
        var gm = GameManager.Instance;
        var player = PlayerController.Instance;
        if (started || gm == null || player == null || !gm.IsPlaying) return;

        Vector3 d = player.transform.position - transform.position;
        d.y = 0f;
        if (d.magnitude < triggerDistance)
        {
            started = true;
            StartCoroutine(Run());
        }
    }

    IEnumerator Run()
    {
        var gm = GameManager.Instance;
        var ui = gm.UI;
        var player = PlayerController.Instance;

        gm.BeginCutscene();

        // Se miran de frente y la cámara se pone de lado.
        Vector3 toPlayer = player.transform.position - transform.position;
        toPlayer.y = 0f;
        transform.rotation = Quaternion.LookRotation(toPlayer);
        player.transform.rotation = Quaternion.LookRotation(-toPlayer);
        Vector3 middle = (player.transform.position + transform.position) * 0.5f;
        Vector3 side = Vector3.Cross(toPlayer.normalized, Vector3.up);
        var cam = Camera.main != null ? Camera.main.GetComponent<ThirdPersonCamera>() : null;
        if (cam != null) cam.SetFocus(middle + side * 3.5f + Vector3.up * 1.8f, middle + Vector3.up * 1.1f);

        yield return Say(GameText.Girl, GameText.LuluLine1, GameText.AnswerLie, GameText.AnswerTruth);
        bool lied = choice == 0;
        yield return Say(GameText.Girl, lied ? GameText.LuluAfterLie : GameText.LuluAfterTruth, GameText.Continue);
        yield return Say(GameText.Girl, GameText.LuluLine2, GameText.Continue);
        yield return Say(GameText.Hero, GameText.GrunonLine1, GameText.Continue);
        yield return Say(GameText.Girl, GameText.LuluLine3, GameText.Continue);
        yield return Say(GameText.Hero, GameText.GrunonLine2, GameText.ChoiceReturn, GameText.ChoiceKeep);

        if (cam != null) cam.SetFocus(middle + side * 7f + Vector3.up * 5f, middle + Vector3.up * 1f);
        gm.EndGame(choice == 0);
    }

    IEnumerator Say(string speaker, string text, params string[] options)
    {
        choice = -1;
        GameManager.Instance.UI.ShowDialogue(speaker, text, options, i => choice = i);
        while (choice < 0) yield return null;
    }
}
