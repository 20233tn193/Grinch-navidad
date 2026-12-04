using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Interfaz de la partida: HUD, avisos, diálogos, pausa, derrota y victoria.
public class UIManager : MonoBehaviour
{
    Canvas canvas;
    GameObject hud;
    Text scoreText, housesText, clockText, promptText, toastText;
    RectTransform promptFill, noiseFill, suspicionFill;
    GameObject promptRoot;

    GameObject pausePanel;
    Text sensitivityText;

    GameObject endPanel;
    GameObject dialoguePanel;
    Text dialogueSpeaker, dialogueBody;
    RectTransform dialogueOptions;
    Action<int> dialogueCallback;
    int dialogueOptionCount;

    readonly Queue<(string, Color)> toasts = new Queue<(string, Color)>();
    float toastTimer;

    void Awake() => Build();

    void Build()
    {
        canvas = UIFactory.CreateCanvas("UI_Partida");
        Transform root = canvas.transform;

        // ----- HUD -----
        hud = UIFactory.Stretch("HUD", root).gameObject;
        var topLeft = UIFactory.Panel(hud.transform, new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(470f, 250f), new Color(0f, 0f, 0f, 0.45f));
        scoreText = UIFactory.Label(topLeft.transform, "", 30, UIFactory.Gold, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(16f, -12f), new Vector2(440f, 40f), FontStyle.Bold);
        housesText = UIFactory.Label(topLeft.transform, "", 22, Color.white, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(16f, -58f), new Vector2(440f, 180f));

        var topRight = UIFactory.Panel(hud.transform, new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(330f, 90f), new Color(0f, 0f, 0f, 0.45f));
        clockText = UIFactory.Label(topRight.transform, "", 38, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(320f, 50f), FontStyle.Bold);
        UIFactory.Label(topRight.transform, "Amanece a las 6:00 a.m.", 18, new Color(1f, 0.8f, 0.6f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.15f), Vector2.zero, new Vector2(320f, 24f));

        noiseFill = UIFactory.Bar(hud.transform, "RUIDO", new Vector2(0f, 0f), new Vector2(20f, 70f), new Vector2(320f, 30f), new Color(0.3f, 0.7f, 1f));
        suspicionFill = UIFactory.Bar(hud.transform, "SOSPECHA", new Vector2(0f, 0f), new Vector2(20f, 25f), new Vector2(320f, 30f), new Color(1f, 0.3f, 0.2f));

        UIFactory.Label(hud.transform, "WASD mover · Shift correr · Ctrl sigilo · E robar · Esc pausa", 18, new Color(1f, 1f, 1f, 0.7f),
            TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(-20f, 20f), new Vector2(800f, 30f));

        promptRoot = UIFactory.Panel(hud.transform, new Vector2(0.5f, 0f), new Vector2(0f, 140f), new Vector2(640f, 70f), new Color(0f, 0f, 0f, 0.6f)).gameObject;
        promptText = UIFactory.Label(promptRoot.transform, "", 26, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(620f, 40f));
        var promptBar = UIFactory.Panel(promptRoot.transform, new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(600f, 10f), new Color(1f, 1f, 1f, 0.15f));
        promptFill = UIFactory.Stretch("Relleno", promptBar.transform);
        promptFill.gameObject.AddComponent<Image>().color = new Color(0.5f, 1f, 0.4f);
        promptRoot.SetActive(false);

        toastText = UIFactory.Label(hud.transform, "", 30, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(1100f, 80f), FontStyle.Bold);

        // ----- Diálogo -----
        dialoguePanel = UIFactory.Panel(root, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(1300f, 330f), UIFactory.PanelColor, "Dialogo").gameObject;
        var outline = dialoguePanel.AddComponent<Outline>();
        outline.effectColor = UIFactory.Gold;
        outline.effectDistance = new Vector2(3f, -3f);
        dialogueSpeaker = UIFactory.Label(dialoguePanel.transform, "", 34, UIFactory.Gold, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(30f, -20f), new Vector2(800f, 44f), FontStyle.Bold);
        dialogueBody = UIFactory.Label(dialoguePanel.transform, "", 30, Color.white, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(30f, -75f), new Vector2(1240f, 150f));
        dialogueOptions = UIFactory.Rect("Opciones", dialoguePanel.transform, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(1240f, 70f));
        dialoguePanel.SetActive(false);

        // ----- Pausa -----
        pausePanel = UIFactory.Stretch("Pausa", root).gameObject;
        pausePanel.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
        var box = UIFactory.Panel(pausePanel.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 560f), UIFactory.PanelColor);
        UIFactory.Label(box.transform, GameText.Paused, 56, UIFactory.Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(500f, 70f), FontStyle.Bold);
        UIFactory.Button(box.transform, GameText.Resume, () => GameManager.Instance.Resume(), new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(380f, 64f), UIFactory.Green);
        UIFactory.Button(box.transform, GameText.Restart, () => GameManager.Instance.Restart(), new Vector2(0.5f, 1f), new Vector2(0f, -215f), new Vector2(380f, 64f));
        sensitivityText = UIFactory.Label(box.transform, "", 24, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -300f), new Vector2(380f, 30f));
        UIFactory.Button(box.transform, "-", () => ChangeSensitivity(-0.02f), new Vector2(0.5f, 1f), new Vector2(-110f, -345f), new Vector2(80f, 50f), new Color(0.2f, 0.25f, 0.4f));
        UIFactory.Button(box.transform, "+", () => ChangeSensitivity(0.02f), new Vector2(0.5f, 1f), new Vector2(110f, -345f), new Vector2(80f, 50f), new Color(0.2f, 0.25f, 0.4f));
        UIFactory.Button(box.transform, GameText.MainMenu, () => GameManager.Instance.GoToMenu(), new Vector2(0.5f, 1f), new Vector2(0f, -440f), new Vector2(380f, 64f));
        pausePanel.SetActive(false);
        ChangeSensitivity(0f);
    }

    void Update()
    {
        // Avisos en cola, uno tras otro.
        if (toastTimer > 0f)
        {
            toastTimer -= Time.unscaledDeltaTime;
            var c = toastText.color;
            c.a = Mathf.Clamp01(toastTimer / 0.4f);
            toastText.color = c;
        }
        else if (toasts.Count > 0)
        {
            var (msg, color) = toasts.Dequeue();
            toastText.text = msg;
            toastText.color = color;
            toastTimer = toasts.Count > 1 ? 1.6f : 2.8f;
        }
        else toastText.text = "";

        // Atajos de teclado en diálogos: 1, 2... o Espacio/Enter si solo hay una opción.
        if (dialoguePanel.activeSelf && dialogueCallback != null)
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.digit1Key.wasPressedThisFrame) ChooseOption(0);
            else if (kb.digit2Key.wasPressedThisFrame && dialogueOptionCount > 1) ChooseOption(1);
            else if (dialogueOptionCount == 1 && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) ChooseOption(0);
        }
    }

    public void UpdateHUD(GameManager gm, float noise01, float suspicion01)
    {
        scoreText.text = $"Botín: {gm.Score} pts   ({gm.ItemsStolen} objetos)";

        var sb = new StringBuilder();
        foreach (var h in gm.Houses)
        {
            if (h.isFinalHouse)
                sb.AppendLine(h.IsUnlocked ? $"{h.houseName}: ¡abierta!" : $"{h.houseName}: cerrada");
            else
                sb.AppendLine($"{h.houseName}: {h.RequiredStolen}/{h.RequiredTotal}{(h.IsComplete ? "  - lista" : "")}");
        }
        housesText.text = sb.ToString();
        clockText.text = gm.ClockText;
        clockText.color = gm.TimeLeft < 60f ? new Color(1f, 0.5f, 0.3f) : Color.white;
        UIFactory.SetBar(noiseFill, noise01);
        UIFactory.SetBar(suspicionFill, suspicion01);
    }

    public void SetPrompt(string text, float progress)
    {
        bool show = !string.IsNullOrEmpty(text);
        if (promptRoot.activeSelf != show) promptRoot.SetActive(show);
        if (!show) return;
        promptText.text = text;
        promptFill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
    }

    public void Toast(string message, Color color)
    {
        toasts.Enqueue((message, color));
    }

    // ----------------- Diálogo -----------------

    public void ShowDialogue(string speaker, string text, string[] options, Action<int> onChoose)
    {
        dialoguePanel.SetActive(true);
        hud.SetActive(false);
        dialogueSpeaker.text = speaker;
        dialogueBody.text = text;
        dialogueCallback = onChoose;
        dialogueOptionCount = options.Length;

        foreach (Transform child in dialogueOptions) Destroy(child.gameObject);
        float width = options.Length == 1 ? 420f : 600f;
        for (int i = 0; i < options.Length; i++)
        {
            int index = i;
            float x = options.Length == 1 ? 0f : (i == 0 ? -310f : 310f);
            string label = options.Length > 1 ? $"{i + 1}. {options[i]}" : options[i];
            UIFactory.Button(dialogueOptions, label, () => ChooseOption(index), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(width, 64f),
                i == 0 ? UIFactory.Green : UIFactory.Red);
        }
    }

    void ChooseOption(int index)
    {
        var callback = dialogueCallback;
        dialogueCallback = null;
        HideDialogue();
        callback?.Invoke(index);
    }

    public void HideDialogue()
    {
        dialoguePanel.SetActive(false);
        hud.SetActive(true);
    }

    // ----------------- Pausa / fin -----------------

    public void ShowPause(bool show) => pausePanel.SetActive(show);

    void ChangeSensitivity(float delta)
    {
        ThirdPersonCamera.Sensitivity += delta;
        sensitivityText.text = $"Sensibilidad del mouse: {ThirdPersonCamera.Sensitivity:0.00}";
    }

    public void ShowDefeat(string title, string reason, int score)
    {
        ShowEndPanel(title, $"{reason}\n\nBotín conseguido: {score} pts", new Color(0.35f, 0.05f, 0.08f, 0.92f),
            GameText.Retry, () => GameManager.Instance.Restart());
    }

    public void ShowVictory(string title, string body, int score, int items, string clock, float seconds)
    {
        int min = Mathf.FloorToInt(seconds / 60f);
        int sec = Mathf.FloorToInt(seconds % 60f);
        string stats = $"\n\nBotín: {score} pts · {items} objetos · Terminaste a las {clock} ({min}:{sec:00} min)";
        ShowEndPanel(title, body + stats, new Color(0.05f, 0.18f, 0.1f, 0.92f),
            GameText.PlayAgain, () => GameManager.Instance.Restart());
    }

    void ShowEndPanel(string title, string body, Color color, string primaryLabel, Action primary)
    {
        hud.SetActive(false);
        dialoguePanel.SetActive(false);
        if (endPanel != null) Destroy(endPanel);

        endPanel = UIFactory.Stretch("Fin", canvas.transform).gameObject;
        endPanel.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        var box = UIFactory.Panel(endPanel.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 640f), color);
        var outline = box.gameObject.AddComponent<Outline>();
        outline.effectColor = UIFactory.Gold;
        outline.effectDistance = new Vector2(3f, -3f);
        UIFactory.Label(box.transform, title, 64, UIFactory.Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(1000f, 80f), FontStyle.Bold);
        UIFactory.Label(box.transform, body, 28, Color.white, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(980f, 360f));
        UIFactory.Button(box.transform, primaryLabel, primary, new Vector2(0.5f, 0f), new Vector2(-210f, 40f), new Vector2(380f, 70f), UIFactory.Green);
        UIFactory.Button(box.transform, GameText.MainMenu, () => GameManager.Instance.GoToMenu(), new Vector2(0.5f, 0f), new Vector2(210f, 40f), new Vector2(380f, 70f));
    }
}
