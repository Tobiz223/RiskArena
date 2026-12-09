using System.Collections.Generic;
using UnityEngine;

// Звуки генеруються кодом (короткі біпи та шум).
public class Sfx : MonoBehaviour
{
    AudioSource src;
    readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    const int Rate = 44100;

    enum Wave { Sine, Square, Saw, Noise }

    void Awake()
    {
        src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        Add("swing", Wave.Noise, 900, 500, 0.07f, 0.18f);
        Add("hit", Wave.Square, 220, 110, 0.08f, 0.25f);
        Add("crit", Wave.Saw, 880, 220, 0.22f, 0.35f);
        Add("dash", Wave.Noise, 300, 1400, 0.12f, 0.16f);
        Add("graze", Wave.Sine, 660, 990, 0.12f, 0.3f);
        Add("perfect", Wave.Sine, 880, 1760, 0.2f, 0.35f);
        Add("hurt", Wave.Square, 160, 60, 0.18f, 0.35f);
        Add("shoot", Wave.Saw, 600, 300, 0.08f, 0.15f);
        Add("slam", Wave.Noise, 120, 40, 0.25f, 0.4f);
        Add("die", Wave.Noise, 400, 80, 0.2f, 0.25f);
        Add("spawn", Wave.Sine, 220, 440, 0.15f, 0.15f);
        Add("select", Wave.Sine, 520, 780, 0.1f, 0.25f);
        Add("tired", Wave.Square, 120, 120, 0.06f, 0.12f);
        Add("win", Wave.Sine, 440, 1320, 0.6f, 0.3f);
        Add("lose", Wave.Saw, 300, 60, 0.7f, 0.3f);
    }

    void Add(string name, Wave w, float f0, float f1, float dur, float vol)
    {
        int n = Mathf.CeilToInt(dur * Rate);
        var data = new float[n];
        float phase = 0f;
        uint seed = 12345u;
        for (int i = 0; i < n; i++)
        {
            float k = (float)i / n;
            float f = Mathf.Lerp(f0, f1, k);
            phase += f / Rate;
            float s;
            switch (w)
            {
                case Wave.Sine: s = Mathf.Sin(phase * Mathf.PI * 2f); break;
                case Wave.Square: s = (phase % 1f) < 0.5f ? 1f : -1f; break;
                case Wave.Saw: s = (phase % 1f) * 2f - 1f; break;
                default:
                    seed = seed * 1664525u + 1013904223u;
                    s = ((seed >> 8) / 16777216f) * 2f - 1f;
                    break;
            }
            float env = Mathf.Min(1f, i / (Rate * 0.004f)) * (1f - k) * (1f - k);
            data[i] = s * env * vol;
        }
        var clip = AudioClip.Create(name, n, 1, Rate, false);
        clip.SetData(data, 0);
        clips[name] = clip;
    }

    public void Play(string name, float vol = 1f)
    {
        if (src == null || !clips.TryGetValue(name, out var c)) return;
        src.pitch = Random.Range(0.94f, 1.06f);
        src.PlayOneShot(c, vol);
    }
}
