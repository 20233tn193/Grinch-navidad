using UnityEngine;
using UnityEngine.SceneManagement;

// Menú principal: Jugar, Cómo jugar, Créditos y Salir, con la cámara girando sobre el pueblo.
public class MainMenu : MonoBehaviour
{
    public Material particleMaterial;
    public Transform orbitCenter;
    public float orbitSpeed = 5f;
    public float orbitRadius = 11f;
    public float orbitHeight = 4f;

    GameObject mainPanel, howPanel, creditsPanel;
    float angle = 200f;
    Camera cam;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        FX.ParticleMaterial = particleMaterial;
        cam = Camera.main;
        AudioFX.PlayMusic();
        Build();
    }

    void Update()
    {
        if (cam == null || orbitCenter == null) return;
        angle += orbitSpeed * Time.deltaTime;
        Vector3 offset = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, orbitHeight, -orbitRadius);
        cam.transform.position = orbitCenter.position + offset;
        cam.transform.LookAt(orbitCenter.position + Vector3.up * 1.5f);
    }

    void Build()
    {
        var canvas = UIFactory.CreateCanvas("UI_Menu");
        Transform root = canvas.transform;

        // Título
        UIFactory.Label(root, GameText.GameTitle, 110, UIFactory.Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(1600f, 140f), FontStyle.Bold);
        UIFactory.Label(root, GameText.Subtitle, 40, new Color(0.85f, 1f, 0.85f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -215f), new Vector2(1400f, 60f));

        mainPanel = UIFactory.Stretch("Principal", root).gameObject;
        Vector2 anchor = new Vector2(0.5f, 0.5f);
        UIFactory.Button(mainPanel.transform, GameText.Play, () => SceneManager.LoadScene("Villa"), anchor, new Vector2(0f, 40f), new Vector2(420f, 76f), UIFactory.Green);
        UIFactory.Button(mainPanel.transform, GameText.HowTo, () => Show(howPanel), anchor, new Vector2(0f, -55f), new Vector2(420f, 76f));
        UIFactory.Button(mainPanel.transform, GameText.Credits, () => Show(creditsPanel), anchor, new Vector2(0f, -150f), new Vector2(420f, 76f));
        UIFactory.Button(mainPanel.transform, GameText.Quit, Quit, anchor, new Vector2(0f, -245f), new Vector2(420f, 76f), new Color(0.25f, 0.25f, 0.35f));

        howPanel = TextPanel(root, GameText.HowTo, GameText.HowToText);
        creditsPanel = TextPanel(root, GameText.Credits, GameText.CreditsText);
        Show(mainPanel);
    }

    GameObject TextPanel(Transform root, string title, string body)
    {
        var panel = UIFactory.Panel(root, new Vector2(0.5f, 0.45f), Vector2.zero, new Vector2(1200f, 700f), UIFactory.PanelColor, title);
        UIFactory.Label(panel.transform, title, 52, UIFactory.Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -25f), new Vector2(1100f, 70f), FontStyle.Bold);
        UIFactory.Label(panel.transform, body, 25, Color.white, TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(1100f, 470f));
        UIFactory.Button(panel.transform, GameText.Back, () => Show(mainPanel), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(320f, 64f));
        return panel.gameObject;
    }

    void Show(GameObject panel)
    {
        mainPanel.SetActive(panel == mainPanel);
        howPanel.SetActive(panel == howPanel);
        creditsPanel.SetActive(panel == creditsPanel);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
