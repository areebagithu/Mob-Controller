using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace EcoSwarm.EditorTools
{
    /// <summary>
    /// Generates warm, musical, royalty-free PCM WAV sound assets in Assets/Audio/UI/ and Assets/Audio/Music/
    /// so every button press, release, panel transition, coin count, star pop, fanfare, and BGM uses real audio clips.
    /// </summary>
    public static class UIAudioLibraryGenerator
    {
        private const int SampleRate = 44100;
        private const string UiAudioDir = "Assets/Audio/UI";
        private const string MusicAudioDir = "Assets/Audio/Music";

        [MenuItem("EcoSwarm/Audio/Generate Full UI & Music Audio Library")]
        public static string GenerateAllAudioAssets()
        {
            LowPolyEnvFactory.EnsureFolder("Assets/Audio");
            LowPolyEnvFactory.EnsureFolder(UiAudioDir);
            LowPolyEnvFactory.EnsureFolder(MusicAudioDir);

            // 1. UI Interaction Sounds
            WriteWav($"{UiAudioDir}/UI_Button_Press.wav", SynthesizeTap(290f, 180f, 0.045f, 0.42f));
            WriteWav($"{UiAudioDir}/UI_Button_Release.wav", SynthesizeTap(540f, 820f, 0.055f, 0.38f));
            WriteWav($"{UiAudioDir}/UI_Button_Click.wav", SynthesizeChord(new[] { 587.33f, 880f }, 0.085f, 0.46f, 0.004f));
            WriteWav($"{UiAudioDir}/UI_Button_Back.wav", SynthesizeNotes(new[] { 659.25f, 440f }, 0.06f, 0.05f, 0.40f));
            WriteWav($"{UiAudioDir}/UI_Panel_Open.wav", SynthesizeSwoosh(320f, 920f, 0.19f, 0.34f, true));
            WriteWav($"{UiAudioDir}/UI_Panel_Close.wav", SynthesizeSwoosh(780f, 260f, 0.15f, 0.30f, false));
            WriteWav($"{UiAudioDir}/UI_Nav_Tab.wav", SynthesizeNotes(new[] { 523.25f, 783.99f }, 0.045f, 0.04f, 0.38f));
            WriteWav($"{UiAudioDir}/UI_Level_Select.wav", SynthesizeNotes(new[] { 523.25f, 659.25f, 783.99f }, 0.055f, 0.045f, 0.45f));

            // 2. Currency, Progression & Reward Sounds
            WriteWav($"{UiAudioDir}/UI_Coin_Tick.wav", SynthesizeBell(1318.5f, 0.042f, 0.30f));
            WriteWav($"{UiAudioDir}/UI_Coin_Collect.wav", SynthesizeNotes(new[] { 1046.5f, 1318.5f, 1567.98f }, 0.05f, 0.042f, 0.46f));
            WriteWav($"{UiAudioDir}/UI_Upgrade_Success.wav", SynthesizeNotes(new[] { 440f, 554.37f, 659.25f, 880f }, 0.065f, 0.055f, 0.52f));
            WriteWav($"{UiAudioDir}/UI_Milestone_Reached.wav", SynthesizeNotes(new[] { 659.25f, 987.77f }, 0.08f, 0.07f, 0.46f));
            WriteWav($"{UiAudioDir}/UI_Star_Pop.wav", SynthesizeBell(987.77f, 0.15f, 0.52f));
            WriteWav($"{UiAudioDir}/UI_Reward_Reveal.wav", SynthesizeNotes(new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f }, 0.065f, 0.055f, 0.50f));
            WriteWav($"{UiAudioDir}/UI_Reward_Confirm.wav", SynthesizeChord(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.28f, 0.52f, 0.008f));

            // 3. Game State Sounds
            WriteWav($"{UiAudioDir}/State_Level_Start.wav", SynthesizeNotes(new[] { 392f, 523.25f, 659.25f, 783.99f }, 0.075f, 0.065f, 0.54f));
            WriteWav($"{UiAudioDir}/State_Level_Complete.wav", SynthesizeNotes(new[] { 523.25f, 783.99f, 1046.5f }, 0.09f, 0.08f, 0.52f));
            WriteWav($"{UiAudioDir}/State_Victory_Fanfare.wav", SynthesizeVictoryFanfare());
            WriteWav($"{UiAudioDir}/State_Defeat_Stinger.wav", SynthesizeDefeatStinger());
            WriteWav($"{UiAudioDir}/UI_Error_Locked.wav", SynthesizeTap(175f, 115f, 0.095f, 0.44f));

            // 4. Seamless Casual Adventure Music Loop (12 seconds)
            WriteWav($"{MusicAudioDir}/BGM_MainTheme.wav", SynthesizeMainThemeMusic());

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureAudioImporters();
            return "OK: Generated 20 UI/State WAVs and BGM_MainTheme.wav cleanly in Assets/Audio/.";
        }

        private static void ConfigureAudioImporters()
        {
            string[] allGuids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" });
            foreach (string guid in allGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is AudioImporter ai)
                {
                    var settings = ai.defaultSampleSettings;
                    bool isMusic = path.Contains("/Music/");
                    settings.loadType = isMusic ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                    settings.compressionFormat = isMusic ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
                    settings.quality = 0.85f;
                    ai.defaultSampleSettings = settings;
                    ai.forceToMono = !isMusic;
                    ai.SaveAndReimport();
                }
            }
        }

        private static float[] SynthesizeTap(float fStart, float fEnd, float duration, float amp)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            float[] buf = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float freq = Mathf.Lerp(fStart, fEnd, t);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = Mathf.Clamp01(t * 60f) * Mathf.Pow(1f - t, 1.8f);
                buf[i] = (Mathf.Sin(phase) + 0.25f * Mathf.Sin(phase * 2.1f)) * env * amp;
            }
            return buf;
        }

        private static float[] SynthesizeBell(float freq, float duration, float amp)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float sec = (float)i / SampleRate;
                float t = (float)i / n;
                float attack = Mathf.Clamp01(sec / 0.004f);
                float decay = Mathf.Exp(-t * 4.5f) * (1f - t);
                float wave = Mathf.Sin(2f * Mathf.PI * freq * sec) * 0.65f
                           + Mathf.Sin(2f * Mathf.PI * freq * 2f * sec) * 0.25f
                           + Mathf.Sin(2f * Mathf.PI * freq * 3.01f * sec) * 0.12f;
                buf[i] = wave * attack * decay * amp;
            }
            return buf;
        }

        private static float[] SynthesizeChord(float[] freqs, float duration, float amp, float attackSec)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            float[] buf = new float[n];
            float invCount = 1f / Mathf.Max(1, freqs.Length);
            for (int i = 0; i < n; i++)
            {
                float sec = (float)i / SampleRate;
                float t = (float)i / n;
                float attack = Mathf.Clamp01(sec / Mathf.Max(0.002f, attackSec));
                float decay = Mathf.Exp(-t * 3.2f) * (1f - t * 0.6f);
                float sum = 0f;
                for (int k = 0; k < freqs.Length; k++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[k] * sec) + 0.25f * Mathf.Sin(4f * Mathf.PI * freqs[k] * sec);
                }
                buf[i] = sum * invCount * attack * decay * amp;
            }
            return buf;
        }

        private static float[] SynthesizeNotes(float[] freqs, float stepSec, float noteDur, float amp)
        {
            float totalDur = (freqs.Length - 1) * stepSec + noteDur + 0.06f;
            int n = Mathf.Max(1, Mathf.RoundToInt(SampleRate * totalDur));
            float[] buf = new float[n];
            for (int k = 0; k < freqs.Length; k++)
            {
                int offset = Mathf.RoundToInt(k * stepSec * SampleRate);
                float[] single = SynthesizeBell(freqs[k], noteDur + 0.04f, amp);
                for (int i = 0; i < single.Length && offset + i < n; i++)
                {
                    buf[offset + i] = Mathf.Clamp(buf[offset + i] + single[i] * 0.72f, -0.95f, 0.95f);
                }
            }
            return buf;
        }

        private static float[] SynthesizeSwoosh(float fStart, float fEnd, float duration, float amp, bool riseShimmer)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            float[] buf = new float[n];
            var rng = new System.Random(riseShimmer ? 101 : 202);
            float phase = 0f;
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float env = Mathf.Sin(t * Mathf.PI);
                float freq = Mathf.Lerp(fStart, fEnd, t);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float tone = Mathf.Sin(phase) * 0.55f + Mathf.Sin(phase * 1.5f) * 0.25f;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, noise, riseShimmer ? 0.14f : 0.08f);
                buf[i] = (tone * 0.55f + lp * 0.35f) * env * amp;
            }
            return buf;
        }

        private static float[] SynthesizeVictoryFanfare()
        {
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f };
            float[] startTimes = { 0f, 0.10f, 0.20f, 0.31f };
            float[] lengths = { 0.14f, 0.14f, 0.14f, 0.55f };
            float totalDur = 0.92f;
            int n = Mathf.RoundToInt(SampleRate * totalDur);
            float[] buf = new float[n];

            for (int k = 0; k < notes.Length; k++)
            {
                int off = Mathf.RoundToInt(startTimes[k] * SampleRate);
                float[] chord = k == notes.Length - 1
                    ? SynthesizeChord(new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, lengths[k], 0.58f, 0.01f)
                    : SynthesizeBell(notes[k], lengths[k], 0.48f);
                for (int i = 0; i < chord.Length && off + i < n; i++)
                {
                    buf[off + i] = Mathf.Clamp(buf[off + i] + chord[i], -0.95f, 0.95f);
                }
            }
            return buf;
        }

        private static float[] SynthesizeDefeatStinger()
        {
            float[] notes = { 392.00f, 349.23f, 293.66f, 220.00f };
            float[] startTimes = { 0f, 0.13f, 0.26f, 0.40f };
            float[] lengths = { 0.16f, 0.16f, 0.18f, 0.48f };
            int n = Mathf.RoundToInt(SampleRate * 0.92f);
            float[] buf = new float[n];

            for (int k = 0; k < notes.Length; k++)
            {
                int off = Mathf.RoundToInt(startTimes[k] * SampleRate);
                float[] tone = SynthesizeChord(new[] { notes[k], notes[k] * 0.5f }, lengths[k], 0.42f, 0.01f);
                for (int i = 0; i < tone.Length && off + i < n; i++)
                {
                    buf[off + i] = Mathf.Clamp(buf[off + i] + tone[i], -0.95f, 0.95f);
                }
            }
            return buf;
        }

        private static float[] SynthesizeMainThemeMusic()
        {
            // 16-second warm uplifting loop (120 BPM = 8 bars of 2s, C - G - Am - F - C - G - F - G)
            const float loopDur = 16f;
            int n = Mathf.RoundToInt(SampleRate * loopDur);
            float[] buf = new float[n];

            float[] roots = { 130.81f, 98.00f, 110.00f, 87.31f, 130.81f, 98.00f, 87.31f, 98.00f };
            float[] thirds = { 164.81f, 123.47f, 130.81f, 110.00f, 164.81f, 123.47f, 110.00f, 123.47f };
            float[] melody =
            {
                523.25f, 659.25f, 783.99f, 659.25f,
                587.33f, 783.99f, 659.25f, 587.33f,
                523.25f, 587.33f, 659.25f, 523.25f,
                440.00f, 523.25f, 587.33f, 523.25f,
                523.25f, 659.25f, 783.99f, 880.00f,
                783.99f, 659.25f, 587.33f, 659.25f,
                698.46f, 659.25f, 587.33f, 523.25f,
                587.33f, 659.25f, 783.99f, 587.33f
            };

            const float stepDur = 0.5f; // eighth/quarter groove per step
            for (int i = 0; i < n; i++)
            {
                float sec = (float)i / SampleRate;
                int bar = Mathf.Min(roots.Length - 1, Mathf.FloorToInt(sec / 2f));
                float barT = (sec - bar * 2f) / 2f;
                float padEnv = Mathf.Sin(barT * Mathf.PI) * 0.45f + 0.55f;

                float r = roots[bar];
                float th = thirds[bar];
                float pad = (Mathf.Sin(2f * Mathf.PI * r * 2f * sec) * 0.11f
                           + Mathf.Sin(2f * Mathf.PI * th * 2f * sec) * 0.08f
                           + Mathf.Sin(2f * Mathf.PI * r * 3f * sec) * 0.06f) * padEnv;

                float bassBeat = (sec % 1f);
                float bassEnv = Mathf.Exp(-bassBeat * 4.0f);
                float bass = Mathf.Sin(2f * Mathf.PI * r * sec) * bassEnv * 0.14f;

                int melIdx = Mathf.Min(melody.Length - 1, Mathf.FloorToInt(sec / stepDur));
                float melT = (sec - melIdx * stepDur) / stepDur;
                float melEnv = Mathf.Clamp01(melT * 18f) * Mathf.Exp(-melT * 3.8f);
                float mf = melody[melIdx];
                float pluck = (Mathf.Sin(2f * Mathf.PI * mf * sec) * 0.7f
                             + Mathf.Sin(2f * Mathf.PI * mf * 2f * sec) * 0.2f) * melEnv * 0.11f;

                // Fade ends slightly (20ms) for zero loop click
                float loopEdge = Mathf.Clamp01(sec / 0.02f) * Mathf.Clamp01((loopDur - sec) / 0.02f);
                buf[i] = Mathf.Clamp((pad + bass + pluck) * loopEdge, -0.8f, 0.8f);
            }
            return buf;
        }

        private static void WriteWav(string path, float[] samples)
        {
            using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
            using var bw = new BinaryWriter(fs);

            int byteCount = samples.Length * 2;
            bw.Write(new[] { 'R', 'I', 'F', 'F' });
            bw.Write(36 + byteCount);
            bw.Write(new[] { 'W', 'A', 'V', 'E' });
            bw.Write(new[] { 'f', 'm', 't', ' ' });
            bw.Write(16);
            bw.Write((short)1); // PCM
            bw.Write((short)1); // Mono
            bw.Write(SampleRate);
            bw.Write(SampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(new[] { 'd', 'a', 't', 'a' });
            bw.Write(byteCount);

            for (int i = 0; i < samples.Length; i++)
            {
                short s = (short)Mathf.Clamp(Mathf.RoundToInt(samples[i] * 32767f), -32768, 32767);
                bw.Write(s);
            }
        }
    }
}
