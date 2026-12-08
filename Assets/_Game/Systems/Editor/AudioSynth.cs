using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates the game's original audio as WAV files: the size-device sounds and the
/// lullaby theme in every room's style (GDD "Music"). Everything is synthesized from code,
/// so there are no licence questions.
/// Menu: Tools > Shrink & Grow > Generate Audio.
/// </summary>
public static class AudioSynth
{
    const int Rate = 44100;
    const string SfxDir = "Assets/_Game/Audio/SFX/Generated";
    const string MusicDir = "Assets/_Game/Audio/Music";

    // ------------------------------------------------------------ the lullaby
    // Original melody in 3/4, 16 bars. (semitones from the key root, beats)
    static readonly (int note, float beats)[] Melody =
    {
        (7,1),(9,1),(7,1),   (4,2),(2,1),   (0,1),(2,1),(4,1),  (2,3),
        (7,1),(9,1),(7,1),   (12,2),(11,1), (9,1),(7,1),(4,1),  (7,3),
        (9,1),(11,1),(12,1), (14,2),(12,1), (11,1),(9,1),(7,1), (9,3),
        (7,1),(4,1),(2,1),   (4,2),(2,1),   (0,1.5f),(2,0.5f),(-1,1), (0,3),
    };
    // One chord per bar (root offsets from the key; triads built on top).
    static readonly int[] ChordRoots = { 0, 9, 5, 7, 0, 4, 5, 7, 5, 4, 2, 7, 9, 5, 7, 0 };
    static readonly bool[] ChordMinor = { false, true, false, false, false, true, false, false, false, true, true, false, true, false, false, false };

    [MenuItem("Tools/Shrink & Grow/Generate Audio")]
    public static string GenerateAll()
    {
        Directory.CreateDirectory(SfxDir);
        Directory.CreateDirectory(MusicDir);
        var made = new List<string>();

        Save(SfxDir, "Size_Shrink_Zwip", Zwip(), made);
        Save(SfxDir, "Size_Grow_Whomp", Whomp(), made);
        Save(SfxDir, "Size_Blocked_Bonk", Bonk(), made);
        Save(SfxDir, "Size_NoEnergy", NoEnergy(), made);
        Save(SfxDir, "Energy_Pickup", Pickup(), made);
        Save(SfxDir, "Tiny_Pop", Pop(), made);
        Save(SfxDir, "Tiny_Chatter", Chatter(), made);
        Save(SfxDir, "Lullaby_Hum3", Hum3(), made);
        Save(SfxDir, "Portal_Whoosh", Whoosh(), made);

        Save(MusicDir, "Music_Title_Piano", Song(Style.Piano, 60, 76f, 2), made);
        Save(MusicDir, "Music_Room1_Lab_Synth", Song(Style.Synth, 57, 84f, 2), made);
        Save(MusicDir, "Music_Room2_Jungle_Drums", Song(Style.Jungle, 62, 96f, 2), made);
        Save(MusicDir, "Music_Room3_Clocktower_MusicBox", Song(Style.MusicBox, 64, 88f, 2), made);
        Save(MusicDir, "Music_Room3_Boss_Chase", Song(Style.Chase, 64, 132f, 2), made);
        Save(MusicDir, "Music_Room4_Fort_Lullaby", Song(Style.Fort, 60, 70f, 2), made);
        Save(MusicDir, "Music_Room4_Shadow_Minor", Song(Style.MinorOrchestra, 57, 92f, 2), made);
        Save(MusicDir, "Music_Ending_SoloPiano", Song(Style.Piano, 60, 64f, 1), made);
        Save(MusicDir, "Music_RoboAndMom_Chiptune", Song(Style.Chip, 72, 120f, 1), made);

        AssetDatabase.Refresh();
        foreach (var path in made)
        {
            var imp = AssetImporter.GetAtPath(path) as AudioImporter;
            if (imp == null) continue;
            var s = imp.defaultSampleSettings;
            bool music = path.Contains("/Music/");
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? 0.6f : 0.8f;
            imp.defaultSampleSettings = s;
            imp.SaveAndReimport();
        }
        return $"Generated {made.Count} clips";
    }

    // ------------------------------------------------------------ SFX
    static float[] Zwip()
    {
        var b = Buf(0.35f);
        double ph = 0;
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate, k = t / 0.35f;
            float f = Mathf.Lerp(220f, 1900f, k * k);
            ph += 2 * Math.PI * f / Rate;
            float env = Mathf.Sin(Mathf.PI * Mathf.Min(1f, k * 1.1f));
            b[i] = (float)(Math.Sin(ph) * 0.6 + Math.Sin(ph * 2.01) * 0.2) * env * 0.7f;
        }
        return Echo(b, 0.06f, 0.25f);
    }

    static float[] Whomp()
    {
        var b = Buf(0.6f);
        double ph = 0;
        var rng = new System.Random(3);
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate;
            float f = Mathf.Lerp(160f, 38f, Mathf.Sqrt(t / 0.6f));
            ph += 2 * Math.PI * f / Rate;
            float env = Mathf.Exp(-t * 6f) * Mathf.Min(1f, t * 200f);
            float noise = (float)(rng.NextDouble() * 2 - 1) * Mathf.Exp(-t * 30f) * 0.3f;
            b[i] = ((float)Math.Sin(ph) + (float)Math.Sin(ph * 0.5) * 0.5f) * env * 0.8f + noise;
        }
        return b;
    }

    static float[] Bonk()
    {
        var b = Buf(0.3f);
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate;
            float f = 330f - t * 400f;
            b[i] = Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-t * 18f) * 0.8f
                 + Mathf.Sin(2 * Mathf.PI * 3.1f * f * t) * Mathf.Exp(-t * 35f) * 0.25f;
        }
        return b;
    }

    static float[] NoEnergy()
    {
        var b = Buf(0.35f);
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate;
            float f = t < 0.15f ? 220f : 165f;
            float gate = (t < 0.13f || t > 0.17f) ? 1f : 0f;
            b[i] = Mathf.Sign(Mathf.Sin(2 * Mathf.PI * f * t)) * 0.18f * gate * Mathf.Exp(-t * 4f);
        }
        return b;
    }

    static float[] Pickup()
    {
        var b = Buf(0.45f);
        float[] notes = { 76, 79, 84 };
        for (int n = 0; n < notes.Length; n++)
            AddTone(b, 0.07f * n, 0.35f, Midi(notes[n]), 0.35f, Voice.Bell);
        return b;
    }

    static float[] Pop()
    {
        var b = Buf(0.18f);
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate;
            float f = Mathf.Lerp(900f, 180f, t / 0.18f);
            b[i] = Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-t * 28f) * 0.9f;
        }
        return b;
    }

    // Squeaky chatter built from fast formant blips; played backwards it hints at words (GDD clue).
    static float[] Chatter()
    {
        var b = Buf(1.4f);
        var rng = new System.Random(9);
        float time = 0f;
        while (time < 1.25f)
        {
            float len = 0.05f + (float)rng.NextDouble() * 0.08f;
            float f = 900f + (float)rng.NextDouble() * 900f;
            int start = (int)(time * Rate), n = (int)(len * Rate);
            for (int i = 0; i < n && start + i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Sin(Mathf.PI * t / len);
                float vib = 1f + 0.08f * Mathf.Sin(2 * Mathf.PI * 30f * t);
                b[start + i] += (Mathf.Sin(2 * Mathf.PI * f * vib * t) + 0.4f * Mathf.Sin(2 * Mathf.PI * f * 2.5f * t)) * env * 0.25f;
            }
            time += len + 0.02f + (float)rng.NextDouble() * 0.06f;
        }
        Array.Reverse(b);
        return b;
    }

    // The red-scarf Tiny hums the first three notes of the lullaby (GDD clue).
    static float[] Hum3()
    {
        var b = Buf(1.4f);
        AddTone(b, 0f, 0.4f, Midi(79), 0.4f, Voice.Hum);
        AddTone(b, 0.4f, 0.4f, Midi(81), 0.4f, Voice.Hum);
        AddTone(b, 0.8f, 0.55f, Midi(79), 0.4f, Voice.Hum);
        return b;
    }

    static float[] Whoosh()
    {
        var b = Buf(1.4f);
        var rng = new System.Random(5);
        float lp = 0f;
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate, k = t / 1.4f;
            float cutoff = Mathf.Lerp(0.02f, 0.35f, Mathf.Sin(Mathf.PI * k));
            lp += ((float)(rng.NextDouble() * 2 - 1) - lp) * cutoff;
            b[i] = lp * Mathf.Sin(Mathf.PI * k) * 0.9f + Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(80, 400, k) * t) * 0.1f * Mathf.Sin(Mathf.PI * k);
        }
        return b;
    }

    // ------------------------------------------------------------ music
    enum Style { Piano, Synth, Jungle, MusicBox, Chase, Fort, MinorOrchestra, Chip }
    enum Voice { Piano, Pad, Bell, MusicBox, Marimba, Strings, Brass, Square, Hum, Bass }

    static float[] Song(Style style, int key, float bpm, int loops)
    {
        float beat = 60f / bpm;
        float barLen = beat * 3f;
        int bars = ChordRoots.Length;
        float total = bars * barLen * loops;
        var b = Buf(total + 2.5f);
        bool minor = style == Style.MinorOrchestra || style == Style.Chase;
        var rng = new System.Random(42);

        for (int loop = 0; loop < loops; loop++)
        {
            float offset = loop * bars * barLen;

            // Melody
            float t = offset;
            foreach (var (note, beats) in Melody)
            {
                int n = key + 12 + (minor ? ToMinor(note) : note);
                float dur = beats * beat;
                switch (style)
                {
                    case Style.Piano: AddTone(b, t, dur * 1.6f, Midi(n), 0.32f, Voice.Piano); break;
                    case Style.Synth: AddTone(b, t, dur * 1.1f, Midi(n), 0.22f, Voice.Bell); break;
                    case Style.Jungle: AddTone(b, t, dur, Midi(n), 0.3f, Voice.Marimba); break;
                    case Style.MusicBox: AddTone(b, t, dur * 2f, Midi(n + 12), 0.25f, Voice.MusicBox); break;
                    case Style.Chase: AddTone(b, t, dur * 0.9f, Midi(n), 0.2f, Voice.Strings); AddTone(b, t, dur * 0.8f, Midi(n + 12), 0.12f, Voice.Bell); break;
                    case Style.Fort: AddTone(b, t, dur * 1.8f, Midi(n), 0.26f, Voice.Piano); AddTone(b, t, dur * 2f, Midi(n + 12), 0.08f, Voice.MusicBox); break;
                    case Style.MinorOrchestra: AddTone(b, t, dur * 1.2f, Midi(n), 0.2f, Voice.Strings); AddTone(b, t, dur, Midi(n - 12), 0.14f, Voice.Brass); break;
                    case Style.Chip: AddTone(b, t, dur * 0.85f, Midi(n), 0.16f, Voice.Square); break;
                }
                t += dur;
            }

            // Harmony and rhythm per bar
            for (int bar = 0; bar < bars; bar++)
            {
                float bt = offset + bar * barLen;
                int root = key - 12 + (minor ? ToMinor(ChordRoots[bar]) : ChordRoots[bar]);
                bool chordMinor = minor ? !ChordMinor[bar] && ChordRoots[bar] == 0 || ChordMinor[bar] : ChordMinor[bar];
                int third = chordMinor ? 3 : 4;
                int[] chord = { root, root + third, root + 7 };

                switch (style)
                {
                    case Style.Piano:
                    case Style.Fort:
                        AddTone(b, bt, barLen * 1.2f, Midi(root - 12), 0.2f, Voice.Piano);
                        AddTone(b, bt + beat, barLen, Midi(chord[1]), 0.12f, Voice.Piano);
                        AddTone(b, bt + beat * 2, barLen, Midi(chord[2]), 0.12f, Voice.Piano);
                        if (style == Style.Fort) foreach (var c in chord) AddTone(b, bt, barLen * 1.1f, Midi(c), 0.05f, Voice.Pad);
                        break;
                    case Style.Synth:
                        foreach (var c in chord) AddTone(b, bt, barLen * 1.15f, Midi(c), 0.08f, Voice.Pad);
                        for (int s = 0; s < 6; s++) AddTone(b, bt + s * beat * 0.5f, beat * 0.45f, Midi(chord[s % 3] + 12), 0.05f, Voice.Square);
                        AddTone(b, bt, barLen, Midi(root - 12), 0.18f, Voice.Bass);
                        break;
                    case Style.Jungle:
                        AddTone(b, bt, barLen, Midi(root - 12), 0.22f, Voice.Bass);
                        for (int s = 0; s < 6; s++) Drum(b, bt + s * beat * 0.5f, s % 3 == 0 ? 70f : 140f, s % 3 == 0 ? 0.5f : 0.22f, rng);
                        Shaker(b, bt, barLen, beat * 0.25f, rng);
                        break;
                    case Style.MusicBox:
                        foreach (var c in chord) AddTone(b, bt, barLen * 1.1f, Midi(c), 0.06f, Voice.Strings);
                        for (int s = 0; s < 3; s++) Tick(b, bt + s * beat, s == 0 ? 0.12f : 0.07f);
                        break;
                    case Style.Chase:
                        foreach (var c in chord) AddTone(b, bt, barLen, Midi(c), 0.07f, Voice.Strings);
                        for (int s = 0; s < 6; s++) AddTone(b, bt + s * beat * 0.5f, beat * 0.4f, Midi(root - 12 + (s % 2) * 7), 0.16f, Voice.Bass);
                        for (int s = 0; s < 3; s++) Drum(b, bt + s * beat, 60f, s == 0 ? 0.55f : 0.3f, rng);
                        Tick(b, bt + beat * 1.5f, 0.08f);
                        break;
                    case Style.MinorOrchestra:
                        foreach (var c in chord) AddTone(b, bt, barLen * 1.1f, Midi(c), 0.09f, Voice.Strings);
                        AddTone(b, bt, barLen, Midi(root - 24), 0.2f, Voice.Bass);
                        Drum(b, bt, 50f, 0.6f, rng);
                        if (bar % 2 == 1) Drum(b, bt + beat * 2, 55f, 0.35f, rng);
                        break;
                    case Style.Chip:
                        for (int s = 0; s < 3; s++) AddTone(b, bt + s * beat, beat * 0.5f, Midi(root + (s == 0 ? 0 : 7)), 0.1f, Voice.Square);
                        Drum(b, bt, 90f, 0.25f, rng);
                        break;
                }
            }
        }

        b = Reverb(b, style == Style.Chip ? 0.08f : 0.28f);
        Normalize(b, 0.85f);
        FadeOut(b, 2.2f);
        return b;
    }

    static int ToMinor(int semis)
    {
        int octave = Mathf.FloorToInt(semis / 12f);
        int deg = semis - octave * 12;
        if (deg == 4) deg = 3;       // major third -> minor third
        else if (deg == 9) deg = 8;  // sixth
        else if (deg == 11) deg = 10; // seventh
        return octave * 12 + deg;
    }

    static void AddTone(float[] b, float start, float dur, float freq, float amp, Voice v)
    {
        int s0 = (int)(start * Rate);
        int n = (int)((dur + 0.6f) * Rate);
        double ph = 0;
        for (int i = 0; i < n && s0 + i < b.Length; i++)
        {
            float t = i / (float)Rate;
            ph += 2 * Math.PI * freq / Rate;
            float x, env;
            switch (v)
            {
                case Voice.Piano:
                    env = Mathf.Min(1f, t * 300f) * Mathf.Exp(-t * 2.2f) * Release(t, dur);
                    x = (float)(Math.Sin(ph) + 0.45 * Math.Sin(2 * ph) * Math.Exp(-t * 3) + 0.2 * Math.Sin(3 * ph) * Math.Exp(-t * 5) + 0.08 * Math.Sin(5 * ph) * Math.Exp(-t * 8));
                    break;
                case Voice.Pad:
                    env = Mathf.Min(1f, t / 0.5f) * Release(t, dur);
                    x = (float)(Math.Sin(ph) + 0.5 * Math.Sin(ph * 1.005) + 0.3 * Math.Sin(2 * ph * 0.998));
                    break;
                case Voice.Bell:
                    env = Mathf.Min(1f, t * 400f) * Mathf.Exp(-t * 3f) * Release(t, dur);
                    x = (float)(Math.Sin(ph) + 0.4 * Math.Sin(2.76 * ph) * Math.Exp(-t * 4) + 0.2 * Math.Sin(5.4 * ph) * Math.Exp(-t * 7));
                    break;
                case Voice.MusicBox:
                    env = Mathf.Min(1f, t * 800f) * Mathf.Exp(-t * 4f);
                    x = (float)(Math.Sin(ph) + 0.3 * Math.Sin(4.2 * ph) * Math.Exp(-t * 10) + 0.15 * Math.Sin(9.1 * ph) * Math.Exp(-t * 18));
                    break;
                case Voice.Marimba:
                    env = Mathf.Min(1f, t * 600f) * Mathf.Exp(-t * 7f);
                    x = (float)(Math.Sin(ph) + 0.25 * Math.Sin(4 * ph) * Math.Exp(-t * 20));
                    break;
                case Voice.Strings:
                    env = Mathf.Min(1f, t / 0.12f) * Release(t, dur);
                    double vib = 1 + 0.004 * Math.Sin(2 * Math.PI * 5.5 * t);
                    x = (float)(Saw(ph * vib) * 0.5 + Saw(ph * 1.003) * 0.3 + Math.Sin(ph) * 0.4) * 0.8f;
                    break;
                case Voice.Brass:
                    env = Mathf.Min(1f, t / 0.06f) * Release(t, dur);
                    x = (float)(Saw(ph) * 0.6 + Math.Sin(ph) * 0.4);
                    break;
                case Voice.Square:
                    env = Mathf.Min(1f, t * 500f) * Mathf.Exp(-t * 1.5f) * Release(t, dur);
                    x = Math.Sin(ph) >= 0 ? 0.6f : -0.6f;
                    break;
                case Voice.Hum:
                    env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / dur)) ;
                    x = (float)(Math.Sin(ph) + 0.3 * Math.Sin(2 * ph) + 0.1 * Math.Sin(3 * ph));
                    break;
                default: // Bass
                    env = Mathf.Min(1f, t * 300f) * Mathf.Exp(-t * 1.5f) * Release(t, dur);
                    x = (float)(Math.Sin(ph) + 0.3 * Math.Sin(2 * ph));
                    break;
            }
            b[s0 + i] += x * env * amp;
        }
    }

    static float Release(float t, float dur) => t < dur ? 1f : Mathf.Exp(-(t - dur) * 10f);
    static double Saw(double ph) => 2 * (ph / (2 * Math.PI) - Math.Floor(ph / (2 * Math.PI) + 0.5));

    static void Drum(float[] b, float start, float freq, float amp, System.Random rng)
    {
        int s0 = (int)(start * Rate);
        for (int i = 0; i < Rate * 0.4f && s0 + i < b.Length; i++)
        {
            float t = i / (float)Rate;
            float f = freq * (1f + 2f * Mathf.Exp(-t * 40f));
            b[s0 + i] += (Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-t * 9f) + (float)(rng.NextDouble() * 2 - 1) * Mathf.Exp(-t * 60f) * 0.3f) * amp;
        }
    }

    static void Shaker(float[] b, float start, float len, float step, System.Random rng)
    {
        for (float t0 = 0; t0 < len; t0 += step)
        {
            int s0 = (int)((start + t0) * Rate);
            for (int i = 0; i < Rate * 0.05f && s0 + i < b.Length; i++)
                b[s0 + i] += (float)(rng.NextDouble() * 2 - 1) * Mathf.Exp(-i / (float)Rate * 80f) * 0.05f;
        }
    }

    static void Tick(float[] b, float start, float amp)
    {
        int s0 = (int)(start * Rate);
        for (int i = 0; i < Rate * 0.03f && s0 + i < b.Length; i++)
        {
            float t = i / (float)Rate;
            b[s0 + i] += Mathf.Sin(2 * Mathf.PI * 2400f * t) * Mathf.Exp(-t * 200f) * amp;
        }
    }

    // ------------------------------------------------------------ helpers
    static float Midi(float n) => 440f * Mathf.Pow(2f, (n - 69f) / 12f);
    static float[] Buf(float seconds) => new float[(int)(seconds * Rate)];

    static float[] Echo(float[] b, float delay, float gain)
    {
        int d = (int)(delay * Rate);
        var o = new float[b.Length + d * 3];
        for (int i = 0; i < b.Length; i++) { o[i] += b[i]; o[i + d] += b[i] * gain; o[i + 2 * d] += b[i] * gain * gain; }
        return o;
    }

    // Small Schroeder-style reverb: parallel combs then allpass.
    static float[] Reverb(float[] b, float mix)
    {
        int[] combs = { 1557, 1617, 1491, 1422 };
        var wet = new float[b.Length];
        foreach (int c in combs)
        {
            var buf = new float[c];
            int idx = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float y = buf[idx];
                buf[idx] = b[i] + y * 0.82f;
                wet[i] += y * 0.25f;
                idx = (idx + 1) % c;
            }
        }
        int[] aps = { 225, 556 };
        foreach (int a in aps)
        {
            var buf = new float[a];
            int idx = 0;
            for (int i = 0; i < wet.Length; i++)
            {
                float y = buf[idx];
                float x = wet[i];
                buf[idx] = x + y * 0.5f;
                wet[i] = y - x * 0.5f;
                idx = (idx + 1) % a;
            }
        }
        for (int i = 0; i < b.Length; i++) b[i] = b[i] * (1f - mix * 0.5f) + wet[i] * mix;
        return b;
    }

    static void Normalize(float[] b, float peak)
    {
        float m = 0.0001f;
        foreach (var x in b) m = Mathf.Max(m, Mathf.Abs(x));
        float g = peak / m;
        for (int i = 0; i < b.Length; i++) b[i] = (float)Math.Tanh(b[i] * g * 1.1f) * 0.95f;
    }

    static void FadeOut(float[] b, float seconds)
    {
        int n = Mathf.Min(b.Length, (int)(seconds * Rate));
        for (int i = 0; i < n; i++) b[b.Length - 1 - i] *= i / (float)n;
    }

    static void Save(string dir, string name, float[] samples, List<string> made)
    {
        float m = 0.0001f;
        foreach (var x in samples) m = Mathf.Max(m, Mathf.Abs(x));
        if (m > 1f) for (int i = 0; i < samples.Length; i++) samples[i] /= m;
        string path = $"{dir}/{name}.wav";
        using (var fs = new FileStream(path, FileMode.Create))
        using (var w = new BinaryWriter(fs))
        {
            int bytes = samples.Length * 2;
            w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + bytes);
            w.Write(new[] { 'W', 'A', 'V', 'E' }); w.Write(new[] { 'f', 'm', 't', ' ' });
            w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(bytes);
            foreach (var x in samples) w.Write((short)(Mathf.Clamp(x, -1f, 1f) * 32000));
        }
        made.Add(path);
    }
}
