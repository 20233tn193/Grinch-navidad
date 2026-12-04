using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum GameState { Playing, Paused, Cutscene, Won, Lost }

// Reglas de la partida: puntaje, reloj de la noche, casas, pausa, victoria y derrota.
[RequireComponent(typeof(UIManager))]
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Noche")]
    [Tooltip("Segundos reales que dura la noche (de 12:00 a 6:00 a.m.)")]
    public float nightDuration = 480f;

    [Header("Efectos")]
    public Material particleMaterial;

    public GameState State { get; private set; } = GameState.Cutscene;
    public bool IsPlaying => State == GameState.Playing;
    public UIManager UI { get; private set; }
    public int Score { get; private set; }
    public int ItemsStolen { get; private set; }
    public float TimeLeft { get; private set; }
    public IReadOnlyList<House> Houses => houses;

    List<House> houses = new List<House>();
    readonly List<Stealable> stolenItems = new List<Stealable>();
    int totalStealables;
    bool finalUnlocked;
    bool hintedSneak;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        FX.ParticleMaterial = particleMaterial;
        UI = GetComponent<UIManager>();
        houses = FindObjectsByType<House>(FindObjectsSortMode.None).OrderBy(h => h.index).ToList();
        TimeLeft = nightDuration;
    }

    void Start()
    {
        foreach (var h in houses) if (!h.isFinalHouse) totalStealables += h.Items.Count;
        AudioFX.PlayMusic();
        StartCoroutine(Intro());
    }

    IEnumerator Intro()
    {
        BeginCutscene();
        for (int i = 0; i < GameText.Intro.Length; i++)
        {
            bool last = i == GameText.Intro.Length - 1;
            bool next = false;
            UI.ShowDialogue(GameText.Hero, GameText.Intro[i], new[] { last ? GameText.IntroStart : GameText.IntroButton }, _ => next = true);
            while (!next) yield return null;
        }
        EndCutscene();
        UI.Toast(GameText.HintMove, Color.white);
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            if (State == GameState.Playing) Pause();
            else if (State == GameState.Paused) Resume();
        }

        if (State == GameState.Playing)
        {
            TimeLeft -= Time.deltaTime;
            if (TimeLeft <= 0f)
            {
                TimeLeft = 0f;
                Lose(GameText.DawnTitle, GameText.DawnReason);
            }
        }

        var player = PlayerController.Instance;
        float noise = player != null ? player.NoiseRadius / player.MaxNoise : 0f;
        float suspicion = Villager.All.Count == 0 ? 0f : Villager.All.Max(v => v.Suspicion);
        UI.UpdateHUD(this, noise, suspicion);
    }

    // Hora del reloj: la noche va de 12:00 a 6:00 a.m.
    public string ClockText
    {
        get
        {
            float hours = 6f * (1f - TimeLeft / nightDuration);
            int h = Mathf.FloorToInt(hours);
            int m = Mathf.FloorToInt((hours - h) * 60f);
            return $"{(h == 0 ? 12 : h)}:{m:00} a.m.";
        }
    }

    // ----------------- Eventos del juego -----------------

    public void OnEnterHouse(House house)
    {
        if (!hintedSneak && !house.isFinalHouse)
        {
            hintedSneak = true;
            UI.Toast(GameText.HintSneak, new Color(0.7f, 0.9f, 1f));
        }
    }

    public void OnItemStolen(Stealable item)
    {
        Score += item.points;
        ItemsStolen++;
        stolenItems.Add(item);
        UI.Toast($"+{item.points}  {item.displayName}", new Color(0.6f, 1f, 0.5f));

        var player = PlayerController.Instance;
        if (player != null && totalStealables > 0) player.SetLoot(ItemsStolen / (float)totalStealables);

        var house = item.House;
        if (house != null && item.required && house.IsComplete && !house.isFinalHouse)
        {
            UI.Toast(GameText.HouseDone(house.houseName), new Color(1f, 0.85f, 0.3f));
            AudioFX.Play(AudioFX.Sfx.Unlock);
            CheckFinalHouse();
        }
    }

    void CheckFinalHouse()
    {
        if (finalUnlocked) return;
        if (!houses.Where(h => !h.isFinalHouse).All(h => h.IsComplete)) return;

        finalUnlocked = true;
        var final = houses.FirstOrDefault(h => h.isFinalHouse);
        if (final != null) final.Unlock();
        UI.Toast(GameText.FinalUnlocked, new Color(1f, 0.6f, 0.8f));
    }

    public void PlayerCaught(Villager villager)
    {
        if (!IsPlaying) return;
        AudioFX.Play(AudioFX.Sfx.Caught);
        Lose(GameText.CaughtTitle, GameText.CaughtReason);
    }

    void Lose(string title, string reason)
    {
        State = GameState.Lost;
        SetPlayerControl(false);
        AudioFX.Play(AudioFX.Sfx.Lose);
        UI.ShowDefeat(title, reason, Score);
    }

    public void EndGame(bool happy) => StartCoroutine(EndRoutine(happy));

    IEnumerator EndRoutine(bool happy)
    {
        State = GameState.Won;
        UI.HideDialogue();
        if (happy)
        {
            // Todo lo robado regresa a su lugar.
            foreach (var item in stolenItems) item.Restore();
            if (PlayerController.Instance != null) PlayerController.Instance.SetLoot(0f);
            AudioFX.Play(AudioFX.Sfx.Win);
        }
        else
        {
            AudioFX.Play(AudioFX.Sfx.Lose);
        }
        yield return new WaitForSeconds(2.5f);
        float used = nightDuration - TimeLeft;
        UI.ShowVictory(happy ? GameText.HappyTitle : GameText.ColdTitle,
                       happy ? GameText.HappyBody : GameText.ColdBody,
                       Score, ItemsStolen, ClockText, used);
        SetCursor(true);
    }

    // ----------------- Estados -----------------

    public void BeginCutscene()
    {
        State = GameState.Cutscene;
        SetPlayerControl(false);
    }

    public void EndCutscene()
    {
        State = GameState.Playing;
        SetPlayerControl(true);
    }

    public void Pause()
    {
        State = GameState.Paused;
        Time.timeScale = 0f;
        SetCursor(true);
        UI.ShowPause(true);
    }

    public void Resume()
    {
        State = GameState.Playing;
        Time.timeScale = 1f;
        SetCursor(false);
        UI.ShowPause(false);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    void SetPlayerControl(bool enabled)
    {
        if (PlayerController.Instance != null) PlayerController.Instance.CanMove = enabled;
        SetCursor(!enabled);
    }

    static void SetCursor(bool visible)
    {
        Cursor.lockState = visible ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = visible;
    }
}
