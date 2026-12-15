using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Generates all sound effects + music in code (chiptune style). No audio files needed.</summary>
public static class SoundFx
{
    const int Rate = 44100;
    static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    static AudioSource src;

    public static AudioClip Jump     { get { return Get("jump",     () => Sweep(260f, 700f, 0.20f, 0.28f)); } }
    public static AudioClip Coin     { get { return Get("coin",     () => Notes(new[] { 988f, 1319f }, 0.08f, 0.25f)); } }
    public static AudioClip Stomp    { get { return Get("stomp",    () => Sweep(420f, 90f, 0.14f, 0.30f)); } }
    public static AudioClip Bump     { get { return Get("bump",     () => Sweep(160f, 90f, 0.09f, 0.35f)); } }
    public static AudioClip Break    { get { return Get("break",    () => Noise(0.22f, 0.30f)); } }
    public static AudioClip PowerUp  { get { return Get("powerup",  () => Notes(new[] { 392f, 494f, 587f, 784f, 988f, 1175f }, 0.07f, 0.25f)); } }
    public static AudioClip Shrink   { get { return Get("shrink",   () => Sweep(900f, 150f, 0.35f, 0.30f)); } }
    public static AudioClip Die      { get { return Get("die",      () => Notes(new[] { 523f, 494f, 466f, 440f, 392f, 330f, 262f }, 0.12f, 0.30f)); } }
    public static AudioClip Win      { get { return Get("win",      () => Notes(new[] { 523f, 659f, 784f, 1047f, 784f, 1047f, 1319f }, 0.13f, 0.28f)); } }
    public static AudioClip GameOver { get { return Get("gameover", () => Notes(new[] { 392f, 330f, 262f, 196f }, 0.30f, 0.30f)); } }
    public static AudioClip Music    { get { return Get("music", MakeMusic); } }

    public static void Play(AudioClip clip, float volume = 0.8f)
    {
        if (clip == null) return;
        if (src == null)
        {
            var go = new GameObject("SFX");
            src = go.AddComponent<AudioSource>();
        }
        src.PlayOneShot(clip, volume);
    }

    static AudioClip Get(string key, Func<AudioClip> make)
    {
        AudioClip c;
        if (!cache.TryGetValue(key, out c) || c == null) { c = make(); cache[key] = c; }
        return c;
    }

    static AudioClip Make(string name, float[] data)
    {
        var c = AudioClip.Create(name, data.Length, 1, Rate, false);
        c.SetData(data, 0);
        return c;
    }

    static AudioClip Sweep(float f0, float f1, float dur, float vol)
    {
        int n = (int)(Rate * dur);
        var data = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            phase += Mathf.Lerp(f0, f1, t) / Rate;
            float sq = (phase % 1f < 0.5f) ? 1f : -1f;
            data[i] = sq * vol * (1f - t);
        }
        return Make("sweep", data);
    }

    static AudioClip Notes(float[] freqs, float noteLen, float vol)
    {
        int per = (int)(Rate * noteLen);
        var data = new float[per * freqs.Length];
        float phase = 0f;
        for (int n = 0; n < freqs.Length; n++)
            for (int i = 0; i < per; i++)
            {
                phase += freqs[n] / Rate;
                float sq = (phase % 1f < 0.5f) ? 1f : -1f;
                data[n * per + i] = sq * vol * (1f - (i / (float)per) * 0.6f);
            }
        return Make("notes", data);
    }

    static AudioClip Noise(float dur, float vol)
    {
        int n = (int)(Rate * dur);
        var data = new float[n];
        var rnd = new System.Random(1);
        for (int i = 0; i < n; i++)
            data[i] = ((float)rnd.NextDouble() * 2f - 1f) * vol * (1f - i / (float)n);
        return Make("noise", data);
    }

    // A short original 5-second chiptune loop (square-wave melody + triangle bass).
    static AudioClip MakeMusic()
    {
        float[] mel =
        {
            523,0,659,0,784,659,523,0,  587,0,698,0,880,698,587,0,
            659,0,784,0,988,784,659,0,  523,587,659,784,659,587,523,0
        };
        float[] bass = { 131,131,196,196, 147,147,220,220, 165,165,247,247, 131,196,131,196 };
        int per = (int)(Rate * 0.16f);
        var data = new float[per * mel.Length];
        float pm = 0f, pb = 0f;
        for (int s = 0; s < mel.Length; s++)
        {
            float fm = mel[s];
            float fb = bass[(s / 2) % bass.Length];
            for (int i = 0; i < per; i++)
            {
                float t = i / (float)per;
                pm += fm / Rate; pb += fb / Rate;
                float m = fm > 0f ? ((pm % 1f < 0.5f) ? 1f : -1f) * 0.05f * (1f - t * 0.7f) : 0f;
                float b = fb > 0f ? (Mathf.Abs((pb % 1f) * 4f - 2f) - 1f) * 0.10f : 0f;
                data[s * per + i] = m + b;
            }
        }
        return Make("music", data);
    }
}
