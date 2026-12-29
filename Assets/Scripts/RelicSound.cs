using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class RelicSound : MonoBehaviour
{
    const int Rate = 22050;
    const double Tau = Math.PI * 2.0;
    // Semitones from D4. A rest lets the preceding note ring out.
    const int Rest = 99;
    static readonly int[][] Phrases =
    {
        new[] { 0, 7, 9, Rest, 4, 2, 0, Rest, -5, 2, 4, 7, 2, Rest },
        new[] { 0, 4, 7, 9, Rest, 7, 2, Rest, 4, 0, -5, 2, Rest },
        new[] { -5, 2, 4, Rest, 0, 7, 4, 2, Rest, -3, 2, 0, 4, Rest },
        new[] { -12, -5, 0, 2, Rest, -3, 2, 7, 4, Rest, 2, 0, -5, Rest },
        new[] { 0, 7, 12, Rest, 9, 7, 4, 2, Rest, -2, 2, 7, 5, Rest },
        new[] { -12, -5, 0, Rest, -2, 2, -5, 0, 7, Rest, 5, 2, -2, 0, Rest }
    };
    static readonly float[] Spacing = { 2.7f, 2.55f, 2.25f, 2.05f, 1.97f, 1.84f };
    readonly Dictionary<string, AudioClip> cues = new Dictionary<string, AudioClip>();
    readonly List<AudioClip> owned = new List<AudioClip>();
    readonly System.Random random = new System.Random(8731);
    AudioSource air, effects, feet;
    readonly AudioSource[] strings = new AudioSource[3];
    AudioClip pluck;
    int stage, phraseIndex, voice;
    float nextNote, nextFoot, nextBump;
    bool ready, muted, appPaused, suspended;

    public bool Muted
    {
        get => muted;
        set { muted = value; SyncPause(); }
    }

    void Awake()
    {
        try
        {
            if (AudioSettings.outputSampleRate <= 0) return;
            air = Source(0f, 160);
            effects = Source(0.78f, 48);
            feet = Source(0.64f, 128);
            for (int i = 0; i < strings.Length; ++i)
                strings[i] = Source(0.46f, 112);

            MakeCues();
            var notes = Buffer(4.4f);
            Ring(notes, 0, 293.665, 0.18, 0.84, 0.012);
            Ring(notes, 0.023, 294.4, 0.046, 0.72, 0.018);
            Ring(notes, 0.34, 293.665, 0.033, 0.89, 0.06);
            pluck = Clip("Silk", notes);
            air.clip = Ambience();
            air.loop = true;
            air.Play();
            ready = true;
            SyncPause();
        }
        catch (Exception ex)
        {
            ready = false;
            Debug.LogWarning("RelicSound unavailable: " + ex.Message);
        }
    }

    AudioSource Source(float level, int priority)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0;
        source.volume = level;
        source.priority = priority;
        return source;
    }

    public void SetStage(int index)
    {
        stage = Mathf.Clamp(index + 1, 0, Phrases.Length-1);
        phraseIndex = 0;
        // Preserve ringing notes while bringing in the new melody.
        nextNote = Time.unscaledTime + 1.5f;
    }

    void Update()
    {
        if (!ready) return;
        SyncPause();
        if (suspended || AudioListener.pause) return;
        float now = Time.unscaledTime;
        air.volume = Mathf.MoveTowards(air.volume, 0.38f + 0.035f * stage,
            Time.unscaledDeltaTime * 0.22f);
        if (now < nextNote) return;
        int[] melody = Phrases[stage];
        int semitones = melody[phraseIndex];
        phraseIndex = (phraseIndex + 1) % melody.Length;
        nextNote = now + Spacing[stage] * (phraseIndex % 4 == 0 ? 1.35f : 1f);
        if (semitones == Rest) return;
        AudioSource s = strings[voice];
        voice = (voice + 1) % strings.Length;
        s.clip = pluck;
        s.pitch = Mathf.Pow(2f, semitones / 12f);
        s.panStereo = (float)(random.NextDouble() - 0.5) * 0.52f;
        s.volume = 0.33f + 0.09f * (float)random.NextDouble();
        s.Play();
    }

    public void Play(string cue)
    {
        if (!ready || !isActiveAndEnabled || muted || appPaused || AudioListener.pause ||
            string.IsNullOrEmpty(cue) || !cues.TryGetValue(cue, out AudioClip clip)) return;
        SyncPause();
        if (suspended) return;
        float now = Time.unscaledTime;
        if (cue == "step" || cue == "wait" || cue == "wall")
        {
            if (now < nextFoot || (cue == "wall" && now < nextBump)) return;
            nextFoot = now + 0.085f;
            if (cue == "wall") nextBump = now + 0.28f;
            feet.pitch = 0.92f + (float)random.NextDouble() * 0.16f;
            feet.PlayOneShot(clip);
            return;
        }
        if (cue == "win") nextNote = now + 3.8f;
        effects.PlayOneShot(clip);
    }

    void OnApplicationPause(bool pause) { appPaused = pause; SyncPause(); }
    void OnEnable() { SyncPause(); }
    void OnDisable() { SyncPause(); }

    void SyncPause()
    {
        if (!ready) return;
        bool hold = muted || appPaused || !isActiveAndEnabled || Time.timeScale <= 0f;
        if (hold == suspended) return;
        suspended = hold;
        if (hold)
        {
            air.Pause();
            foreach (AudioSource s in strings) s.Pause();
            feet.Stop();
            effects.Stop();
        }
        else
        {
            air.UnPause();
            foreach (AudioSource s in strings) s.UnPause();
            nextNote = Mathf.Max(nextNote, Time.unscaledTime + 0.65f);
        }
    }

    static float[] Buffer(float seconds) => new float[(int)(Rate * seconds)];

    AudioClip Clip(string label, float[] data)
    {
        AudioClip clip = AudioClip.Create(label, data.Length, 1, Rate, false);
        if (!clip) throw new InvalidOperationException("Cannot create " + label);
        owned.Add(clip);
        if (!clip.SetData(data, 0)) throw new InvalidOperationException("Cannot fill " + label);
        return clip;
    }

    // Short attack, a decaying fundamental, and softer partials for stone / jade.
    static void Ring(float[] data, double start, double hz, double gain, double decay, double attack = 0.005)
    {
        int offset = (int)(Rate * start);
        double omega = Tau * hz / Rate;
        double amp = gain, fall = Math.Exp(-1.0 / (Rate * decay));
        for (int i = offset; i < data.Length; ++i)
        {
            int n = i - offset;
            double edge = Math.Min(1.0, Math.Min(n / (Rate * attack), (data.Length - 1 - i) / 900.0));
            double phase = n * omega;
            data[i] += (float)(amp * edge * (Math.Sin(phase) +
                (amp / gain) * (0.23 * Math.Sin(phase * 2.006) + 0.08 * Math.Sin(phase * 3.01))));
            amp *= fall;
        }
    }

    void Breath(float[] data, double gain, double decay)
    {
        double fast = 0, slow = 0;
        for (int i = 0; i < data.Length; ++i)
        {
            fast += 0.23 * (random.NextDouble() * 2 - 1 - fast);
            slow += 0.055 * (fast - slow);
            double edge = Math.Min(1, Math.Min(i, data.Length - 1 - i) / 100.0);
            data[i] += (float)(gain * edge * (fast - slow) * Math.Exp(-i / (Rate * decay)));
        }
    }

    AudioClip Ambience()
    {
        // Whole cycles in a twelve-second loop keep the boundary continuous.
        float[] data = Buffer(12);
        double wind = 0, low = 0;
        for (int i = 0; i < data.Length; ++i)
        {
            double phase = Tau * i / data.Length;
            wind += 0.064 * (random.NextDouble() * 2 - 1 - wind);
            low += 0.013 * (wind - low);
            double fade = Math.Min(1, Math.Min(i, data.Length - 1 - i) / (Rate * 0.26));
            data[i] = (float)(0.048 * Math.Sin(phase * 1762) * (0.78 + 0.22 * Math.Sin(phase)) +
                0.022 * Math.Sin(phase * 2640) * (0.6 + 0.4 * Math.Cos(phase * 2)) +
                fade * (wind - low) * (0.092 + 0.043 * Math.Sin(phase * 3)));
        }
        return Clip("Ruins air", data);
    }

    void MakeCues()
    {
        Sound("tap", 0.19f, 0.12, 0.048, 0, 0, 588);
        Sound("step", 0.105f, 0.044, 0.023, 0.11, 0, 152);
        Sound("wait", 0.16f, 0.065, 0.037, 0.01, 0, 330);
        Sound("wall", 0.21f, 0.115, 0.045, 0.09, 0, 106);
        Sound("compass", 1.8f, 0.16, 0.39, 0.024, 0.14, 294, 440, 587);
        Sound("dust", 1.3f, 0.105, 0.29, 0.084, 0.084, 440, 659, 880);
        Sound("badge", 1.5f, 0.18, 0.32, 0, 0.12, 494, 587, 880);
        Sound("plate", 0.42f, 0.19, 0.079, 0.18, 0.075, 147, 220);
        Sound("door", 1.27f, 0.144, 0.23, 0.225, 0.26, 98, 147, 294);
        Sound("hit", 0.81f, 0.21, 0.14, 0.14, 0.113, 247, 196, 123);
        Sound("shift", 0.9f, 0.14, 0.19, 0, 0.11, 370, 554, 740);
        Sound("warp", 1.07f, 0.14, 0.32, 0.09, 0.071, 330, 494, 660, 988, 1320);
        Sound("stone", 0.28f, 0.11, 0.092, 0.36, 0.061, 98, 82);
        Sound("undo", 0.37f, 0.12, 0.125, 0, 0.063, 659, 494);
        Sound("win", 3.45f, 0.19, 0.52, 0, 0.225, 294, 370, 440, 587, 740, 880);
    }

    void Sound(string name, float length, double gain, double decay,
        double breath, double interval, params double[] notes)
    {
        float[] data = Buffer(length);
        for (int i = 0; i < notes.Length; ++i)
            Ring(data, interval * i, notes[i], gain, decay);
        if (breath > 0) Breath(data, breath, decay * 1.6);
        cues[name] = Clip(name, data);
    }

    void OnDestroy()
    {
        ready = false;
        foreach (AudioClip clip in owned) if (clip) Destroy(clip);
        foreach (AudioSource s in strings) if (s) Destroy(s);
        if (air) Destroy(air);
        if (effects) Destroy(effects);
        if (feet) Destroy(feet);
    }
}
