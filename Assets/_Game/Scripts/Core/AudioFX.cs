using System.Collections.Generic;
using UnityEngine;

// Genera todos los sonidos y la música por código (sin archivos de audio),
// así el proyecto no depende de assets externos ni de licencias.
public static class AudioFX
{
    public enum Sfx { Steal, Squeak, Alert, Caught, Unlock, Click, Win, Lose, Big, Door }

    const int Rate = 22050;
    static AudioSource sfxSource;
    static AudioSource musicSource;
    static readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
    static AudioClip music;

    static void Ensure()
    {
        if (sfxSource != null) return;
        var go = new GameObject("AudioFX");
        Object.DontDestroyOnLoad(go);
        sfxSource = go.AddComponent<AudioSource>();
        musicSource = go.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.volume = 0.25f;
        clips.Clear();
    }

    public static void Play(Sfx sfx, float volume = 1f)
    {
        Ensure();
        if (!clips.TryGetValue(sfx, out var clip))
        {
            clip = Generate(sfx);
            clips[sfx] = clip;
        }
        sfxSource.PlayOneShot(clip, volume);
    }

    public static void PlayMusic()
    {
        Ensure();
        if (music == null) music = GenerateMusic();
        if (musicSource.isPlaying && musicSource.clip == music) return;
        musicSource.clip = music;
        musicSource.Play();
    }

    public static void SetMusicVolume(float v)
    {
        Ensure();
        musicSource.volume = v;
    }

    // ----------------- Síntesis -----------------

    static float Freq(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

    // Campana: suma de armónicos con caída exponencial (suena a caja musical).
    static void Bell(float[] buf, float start, int midi, float dur, float vol)
    {
        float f = Freq(midi);
        int s0 = (int)(start * Rate);
        int n = (int)(dur * Rate);
        for (int i = 0; i < n && s0 + i < buf.Length; i++)
        {
            float t = i / (float)Rate;
            float env = Mathf.Exp(-t * 5f) * Mathf.Min(1f, t * 200f);
            float w = Mathf.Sin(2 * Mathf.PI * f * t) + 0.4f * Mathf.Sin(2 * Mathf.PI * f * 2f * t) + 0.15f * Mathf.Sin(2 * Mathf.PI * f * 3.01f * t);
            buf[s0 + i] += w * env * vol;
        }
    }

    static void Tone(float[] buf, float start, float f0, float f1, float dur, float vol, bool square)
    {
        int s0 = (int)(start * Rate);
        int n = (int)(dur * Rate);
        float phase = 0f;
        for (int i = 0; i < n && s0 + i < buf.Length; i++)
        {
            float k = i / (float)n;
            float f = Mathf.Lerp(f0, f1, k);
            phase += 2 * Mathf.PI * f / Rate;
            float w = square ? Mathf.Sign(Mathf.Sin(phase)) * 0.5f : Mathf.Sin(phase);
            float env = Mathf.Min(1f, k * 30f) * (1f - k);
            buf[s0 + i] += w * env * vol;
        }
    }

    static AudioClip Make(string name, float[] data)
    {
        float peak = 0.01f;
        foreach (var v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
        if (peak > 1f) for (int i = 0; i < data.Length; i++) data[i] /= peak;
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip Generate(Sfx sfx)
    {
        float[] b;
        switch (sfx)
        {
            case Sfx.Steal:
                b = new float[(int)(0.5f * Rate)];
                Bell(b, 0f, 84, 0.45f, 0.5f);
                Bell(b, 0.08f, 91, 0.4f, 0.4f);
                break;
            case Sfx.Big:
                b = new float[(int)(0.9f * Rate)];
                Tone(b, 0f, 90f, 60f, 0.5f, 0.6f, true);
                Bell(b, 0.25f, 79, 0.6f, 0.5f);
                break;
            case Sfx.Squeak:
                b = new float[(int)(0.35f * Rate)];
                Tone(b, 0f, 1100f, 1900f, 0.15f, 0.5f, false);
                Tone(b, 0.15f, 1700f, 1200f, 0.18f, 0.4f, false);
                break;
            case Sfx.Alert:
                b = new float[(int)(0.3f * Rate)];
                Tone(b, 0f, 700f, 900f, 0.25f, 0.35f, true);
                break;
            case Sfx.Caught:
                b = new float[(int)(1.2f * Rate)];
                Tone(b, 0f, 500f, 420f, 0.35f, 0.4f, true);
                Tone(b, 0.35f, 420f, 340f, 0.35f, 0.4f, true);
                Tone(b, 0.7f, 340f, 200f, 0.5f, 0.4f, true);
                break;
            case Sfx.Unlock:
                b = new float[(int)(1.0f * Rate)];
                Bell(b, 0f, 72, 0.6f, 0.4f);
                Bell(b, 0.12f, 76, 0.6f, 0.4f);
                Bell(b, 0.24f, 79, 0.6f, 0.4f);
                Bell(b, 0.36f, 84, 0.6f, 0.5f);
                break;
            case Sfx.Click:
                b = new float[(int)(0.12f * Rate)];
                Bell(b, 0f, 88, 0.1f, 0.3f);
                break;
            case Sfx.Win:
                b = new float[(int)(2.2f * Rate)];
                int[] notes = { 72, 76, 79, 84, 83, 79, 84 };
                for (int i = 0; i < notes.Length; i++) Bell(b, i * 0.18f, notes[i], 1f, 0.45f);
                break;
            case Sfx.Door:
                b = new float[(int)(0.5f * Rate)];
                Tone(b, 0f, 160f, 110f, 0.45f, 0.35f, true);
                Tone(b, 0.05f, 620f, 480f, 0.3f, 0.12f, false);
                break;
            default: // Lose
                b = new float[(int)(1.6f * Rate)];
                Bell(b, 0f, 67, 0.8f, 0.4f);
                Bell(b, 0.3f, 63, 0.8f, 0.4f);
                Bell(b, 0.6f, 60, 1f, 0.4f);
                break;
        }
        return Make(sfx.ToString(), b);
    }

    // Melodía original de 8 compases estilo caja musical, con bajo suave.
    static AudioClip GenerateMusic()
    {
        const float beat = 0.55f;
        int[,] melody =
        {
            {76,1},{79,1},{81,1},{79,1}, {77,1},{76,1},{74,2},
            {74,1},{77,1},{79,1},{77,1}, {76,1},{74,1},{72,2},
            {72,1},{76,1},{79,1},{84,1}, {83,1},{81,1},{79,2},
            {81,1},{79,1},{77,1},{74,1}, {72,3},{0,1}
        };
        int[] bass = { 48, 53, 50, 48, 48, 55, 53, 48 };
        float total = 32 * beat;
        var b = new float[(int)(total * Rate) + Rate];

        float t = 0f;
        for (int i = 0; i < melody.GetLength(0); i++)
        {
            int note = melody[i, 0];
            float len = melody[i, 1] * beat;
            if (note > 0) Bell(b, t, note, Mathf.Max(len, 0.8f), 0.32f);
            t += len;
        }
        for (int bar = 0; bar < 8; bar++)
        {
            Bell(b, bar * 4 * beat, bass[bar], 1.4f, 0.22f);
            Bell(b, (bar * 4 + 2) * beat, bass[bar] + 7, 1.2f, 0.14f);
        }
        // Cascabeles suaves en cada tiempo.
        for (int i = 0; i < 32; i++) Bell(b, i * beat + beat * 0.5f, 96, 0.08f, 0.05f);

        System.Array.Resize(ref b, (int)(total * Rate));
        return Make("Musica", b);
    }
}
