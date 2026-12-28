using System;

namespace Valkyrie.Core.Audio
{
    public enum Sfx
    {
        Click, Hit, HeavyHit, Shot, Swing, Block, Parry, Hurt, Fall, Step, HorseStep,
        Move, Thunder, Bless, Heal, Hex, Wave, Gather, Chop, Coins, YourTurn, Victory, Defeat, LevelUp, Horn, Mine
    }

    public enum Tune { World, Camp, Battle }

    /// <summary>
    /// Все звуки игры, собранные из кода: ни одного чужого файла, ни у кого не нужно просить права.
    /// Когда появятся записанные звуки, достаточно положить их в Resources/Audio под теми же именами (см. GameAudio).
    /// </summary>
    public static class SoundBank
    {
        private const int EffectRate = 32000;
        private const int MusicRate = 24000;

        private static readonly float[] Flute = { 1f, 0.28f, 0.10f, 0.03f };
        private static readonly float[] Bell = { 1f, 0f, 0.35f, 0f, 0.12f };
        private static readonly float[] Horn = { 0.8f, 0.7f, 0.5f, 0.35f, 0.2f, 0.1f };

        public static SoundData Effect(Sfx id)
        {
            Synth s;
            uint seed = 77u + (uint)id * 7919u;
            switch (id)
            {
                case Sfx.Click:
                    s = New(0.07f, seed);
                    s.Drum(0f, 520f, 0.6f, 0.05f, 0.5f);
                    return s.Finish(0.28f, 1);
                case Sfx.Hit:
                    s = New(0.28f, seed);
                    s.Drum(0f, 130f, 0.9f, 0.2f, 1.2f);
                    s.Hiss(0f, 0.9f, 0.002f, 0.01f, 0.07f, 2600f, 900f, 0.8f);
                    return s.Finish(0.7f, 1);
                case Sfx.HeavyHit:
                    s = New(0.55f, seed);
                    s.Drum(0f, 78f, 1f, 0.45f, 1.4f);
                    s.Hiss(0f, 0.9f, 0.002f, 0.02f, 0.16f, 1900f, 400f, 0.8f);
                    return s.Finish(0.85f, 1);
                case Sfx.Shot:
                    s = New(0.4f, seed);
                    s.Pluck(0f, 150f, 0.9f, 0.18f, 0.8f);
                    s.Hiss(0.03f, 1.1f, 0.03f, 0.05f, 0.25f, 4200f, 1500f, 0.35f);
                    return s.Finish(0.5f, 1);
                case Sfx.Swing:
                    s = New(0.26f, seed);
                    s.Hiss(0f, 1f, 0.07f, 0.02f, 0.15f, 700f, 2600f, 0.4f);
                    return s.Finish(0.35f, 1);
                case Sfx.Block:
                    s = New(0.35f, seed);
                    s.Drum(0f, 210f, 0.8f, 0.18f, 1.5f);
                    s.Tone(0f, 940f, 0.25f, 0.001f, 0.01f, 0.2f, Bell);
                    return s.Finish(0.6f, 1);
                case Sfx.Parry:
                    s = New(0.9f, seed);
                    s.Tone(0f, 1320f, 0.5f, 0.001f, 0.02f, 0.8f, Bell);
                    s.Tone(0f, 1987f, 0.35f, 0.001f, 0.02f, 0.6f, Bell);
                    s.Hiss(0f, 0.7f, 0.001f, 0.01f, 0.08f, 5000f, 3500f, 0.5f);
                    return s.Finish(0.55f, 1);
                case Sfx.Hurt:
                    s = New(0.4f, seed);
                    s.Drum(0f, 95f, 1f, 0.3f, 1f);
                    s.Tone(0.01f, 210f, 0.3f, 0.01f, 0.05f, 0.2f, Horn, 0f, 0f, 130f);
                    return s.Finish(0.75f, 1);
                case Sfx.Fall:
                    s = New(0.7f, seed);
                    s.Tone(0f, 260f, 0.35f, 0.01f, 0.05f, 0.35f, Horn, 0f, 0f, 90f);
                    s.Drum(0.22f, 65f, 0.9f, 0.4f, 0.9f);
                    return s.Finish(0.65f, 1);
                case Sfx.Step:
                    s = New(0.14f, seed);
                    s.Drum(0f, 105f, 0.5f, 0.07f, 0.8f);
                    s.Hiss(0.005f, 0.8f, 0.01f, 0.02f, 0.08f, 1500f, 800f, 1f);
                    return s.Finish(0.2f, 1);
                case Sfx.HorseStep:
                    s = New(0.16f, seed);
                    s.Drum(0f, 160f, 1f, 0.09f, 0.9f);
                    return s.Finish(0.3f, 1);
                case Sfx.Move:
                    s = New(0.5f, seed);
                    for (int i = 0; i < 4; i++) s.Drum(i * 0.11f, 95f + 12f * (i % 2), 0.7f, 0.09f, 1.1f);
                    return s.Finish(0.35f, 1);
                case Sfx.Thunder:
                    s = New(2.4f, seed);
                    s.Hiss(0f, 2.2f, 0.002f, 0.04f, 0.25f, 5000f, 700f, 1f);
                    s.Hiss(0.05f, 1.6f, 0.05f, 0.4f, 1.8f, 240f, 60f, 0.9f);
                    s.Drum(0.02f, 48f, 1f, 1.4f, 1f);
                    s.Reverb(0.8f, 1.6f);
                    return s.Finish(0.9f, 1);
                case Sfx.Bless:
                    s = New(1.8f, seed);
                    Chime(s, new[] { 0, 7, 12, 16 }, 0.09f, 0.5f);
                    s.Reverb(0.8f, 1.5f);
                    return s.Finish(0.45f, 1);
                case Sfx.Heal:
                    s = New(1.8f, seed);
                    Chime(s, new[] { 12, 15, 19, 24, 27 }, 0.07f, 0.4f);
                    s.Hiss(0f, 0.3f, 0.4f, 0.2f, 0.8f, 900f, 2200f, 0.2f);
                    s.Reverb(0.9f, 1.6f);
                    return s.Finish(0.42f, 1);
                case Sfx.Hex:
                    s = New(1.7f, seed);
                    s.Tone(0f, 185f, 0.5f, 0.15f, 0.3f, 0.9f, Horn, 0.6f, 0f, 116f);
                    s.Tone(0f, 196f, 0.4f, 0.15f, 0.3f, 0.9f, Horn, 0.6f, 0f, 110f);
                    s.Hiss(0f, 0.7f, 0.3f, 0.2f, 0.9f, 500f, 220f, 0.3f);
                    s.Reverb(0.8f, 1.5f);
                    return s.Finish(0.5f, 1);
                case Sfx.Wave:
                    s = New(1.3f, seed);
                    s.Hiss(0f, 1.5f, 0.06f, 0.1f, 0.9f, 300f, 1800f, 0.6f);
                    s.Drum(0f, 58f, 0.9f, 0.7f, 0.4f);
                    s.Reverb(0.6f, 1.2f);
                    return s.Finish(0.7f, 1);
                case Sfx.Gather:
                    s = New(0.4f, seed);
                    s.Hiss(0f, 0.9f, 0.04f, 0.03f, 0.12f, 2400f, 3600f, 0.6f);
                    s.Pluck(0.12f, Synth.Note(19), 0.5f, 0.25f, 0.5f);
                    return s.Finish(0.32f, 1);
                case Sfx.Chop:
                    s = New(0.3f, seed);
                    s.Drum(0f, 185f, 1f, 0.14f, 2.2f);
                    s.Hiss(0f, 0.8f, 0.001f, 0.01f, 0.06f, 1800f, 1100f, 0.9f);
                    return s.Finish(0.55f, 1);
                case Sfx.Mine:
                    s = New(0.45f, seed);
                    s.Tone(0f, 1710f, 0.35f, 0.001f, 0.01f, 0.25f, Bell);
                    s.Drum(0f, 240f, 0.7f, 0.08f, 1.8f);
                    s.Hiss(0f, 0.9f, 0.001f, 0.01f, 0.12f, 3600f, 1800f, 0.8f);
                    return s.Finish(0.5f, 1);
                case Sfx.Coins:
                    s = New(0.6f, seed);
                    s.Tone(0f, 2350f, 0.4f, 0.001f, 0.01f, 0.22f, Bell);
                    s.Tone(0.07f, 2790f, 0.4f, 0.001f, 0.01f, 0.24f, Bell);
                    s.Tone(0.15f, 2093f, 0.3f, 0.001f, 0.01f, 0.3f, Bell);
                    return s.Finish(0.25f, 1);
                case Sfx.YourTurn:
                    s = New(0.6f, seed);
                    s.Pluck(0f, Synth.Note(12), 0.6f, 0.5f, 0.5f);
                    s.Pluck(0.08f, Synth.Note(19), 0.6f, 0.5f, 0.5f);
                    return s.Finish(0.22f, 1);
                case Sfx.Victory:
                    s = New(4.2f, seed);
                    foreach (float t in new[] { 0f, 0.3f, 0.6f }) s.Drum(t, 82f, 0.9f, 0.5f, 0.8f);
                    s.Tone(0f, Synth.Note(-5), 0.35f, 0.05f, 0.2f, 0.2f, Horn);
                    s.Tone(0.3f, Synth.Note(0), 0.35f, 0.05f, 0.2f, 0.2f, Horn);
                    s.Tone(0.6f, Synth.Note(7), 0.4f, 0.06f, 1.1f, 1.4f, Horn, 0.3f);
                    s.Tone(0.6f, Synth.Note(0), 0.3f, 0.06f, 1.1f, 1.4f, Horn, 0.3f);
                    s.Reverb(0.7f, 1.8f);
                    return s.Finish(0.6f, 1);
                case Sfx.Defeat:
                    s = New(4.2f, seed);
                    s.Drum(0f, 62f, 1f, 1.2f, 0.5f);
                    s.Drum(1.1f, 58f, 0.8f, 1.4f, 0.4f);
                    s.Tone(0.1f, Synth.Note(3), 0.3f, 0.15f, 0.6f, 0.4f, Horn, 0.3f);
                    s.Tone(1.1f, Synth.Note(-2), 0.32f, 0.15f, 1.0f, 1.5f, Horn, 0.4f, 0f, Synth.Note(-5));
                    s.Reverb(0.8f, 2f);
                    return s.Finish(0.55f, 1);
                case Sfx.LevelUp:
                    s = New(2.2f, seed);
                    Chime(s, new[] { 0, 3, 7, 12, 15, 19 }, 0.1f, 0.5f);
                    s.Reverb(0.7f, 1.5f);
                    return s.Finish(0.45f, 1);
                default: // Sfx.Horn: битва начинается
                    s = New(2.6f, seed);
                    s.Tone(0f, Synth.Note(-12), 0.5f, 0.12f, 0.9f, 0.9f, Horn, 0.2f, 0f, Synth.Note(-10));
                    s.Tone(0f, Synth.Note(-5), 0.35f, 0.14f, 0.9f, 0.9f, Horn, 0.2f, 0f, Synth.Note(-3));
                    s.Drum(0f, 70f, 0.9f, 0.7f, 0.7f);
                    s.Reverb(0.8f, 1.8f);
                    return s.Finish(0.6f, 1);
            }
        }

        private static Synth New(float seconds, uint seed) { return new Synth(seconds, EffectRate, false, seed); }

        private static void Chime(Synth s, int[] notes, float step, float volume)
        {
            for (int i = 0; i < notes.Length; i++)
            {
                s.Tone(i * step, Synth.Note(notes[i] + 12), volume * 0.6f, 0.005f, 0.05f, 1f, Bell);
                s.Pluck(i * step, Synth.Note(notes[i]), volume, 1.1f, 0.6f);
            }
        }

        // ==================================================================
        // Музыка. Лад один на всю игру: пятиступенный минор от ля, как у степной лютни
        // ==================================================================

        private static readonly int[] Scale = { 0, 3, 5, 7, 10 };

        private static float Degree(int d)
        {
            int octave = (int)Math.Floor(d / 5.0);
            return Synth.Note(Scale[d - octave * 5] + octave * 12);
        }

        public static SoundData Music(Tune tune)
        {
            switch (tune)
            {
                case Tune.Battle: return BattleTune();
                case Tune.Camp: return CampTune();
                default: return WorldTune();
            }
        }

        /// <summary>Берег: редкая лютня, далёкая флейта, ветер над водой.</summary>
        private static SoundData WorldTune()
        {
            const float beat = 0.75f, bar = beat * 4;
            var s = new Synth(bar * 24, MusicRate, true, 4021);
            int[] roots = { -5, -5, -3, -5, -2, -3, -5, -5 };
            int[][] phrases =
            {
                new[] { 0, 2, 3, 2 }, new[] { 4, 3, 2, 0 }, new[] { 2, 3, 5, 4 }, new[] { 3, 2, 0, -1 }
            };
            for (int b = 0; b < 24; b++)
            {
                float at = b * bar;
                float root = Degree(roots[b % 8]);
                s.Pluck(at, root, 0.5f, 3.2f, 0.25f, -0.15f);
                s.Pluck(at + beat * 2.5f, root * 1.5f, 0.24f, 2.6f, 0.3f, 0.1f);
                s.Tone(at - bar * 0.25f + bar, root * 0.5f, 0.07f, 1.2f, 1.2f, 1.6f, new[] { 1f, 0.4f, 0.15f });
                if (b % 6 == 5) continue; // музыка дышит: в каждом шестом такте лютня молчит
                int[] phrase = phrases[(b * 5 + b / 8) % phrases.Length];
                for (int i = 0; i < 4; i++)
                {
                    if ((b + i) % 3 == 2) continue;
                    float late = (i % 2) * 0.03f;
                    s.Pluck(at + i * beat + late, Degree(phrase[i]), 0.34f, 2.2f, 0.45f, 0.3f);
                }
            }
            // Флейта вступает дважды за круг
            int[] song = { 5, 7, 6, 5, 3, 5, 2 };
            float[] lengths = { 2f, 1f, 1f, 3f, 1f, 2f, 5f };
            foreach (int startBar in new[] { 8, 18 })
            {
                float t = startBar * bar;
                for (int i = 0; i < song.Length; i++)
                {
                    float hold = lengths[i] * beat;
                    s.Tone(t, Degree(song[i]), 0.15f, 0.14f, hold * 0.6f, hold * 0.6f, Flute, 0.35f, -0.35f);
                    s.Hiss(t, 0.05f, 0.05f, hold * 0.5f, hold * 0.4f, Degree(song[i]) * 2f, Degree(song[i]) * 2f, 0.2f, -0.35f);
                    t += hold;
                }
            }
            for (int i = 0; i < 9; i++)
                s.Hiss(i * 8f, 0.22f, 3f, 1.5f, 5f, 260f + 60f * (i % 3), 420f - 50f * (i % 2), 0.25f, i % 2 == 0 ? 0.5f : -0.5f);
            s.Reverb(0.9f, 2.4f);
            return s.Finish(0.5f, 2);
        }

        /// <summary>Стойбище: тёплый перебор и треск костра.</summary>
        private static SoundData CampTune()
        {
            const float beat = 0.6f, bar = beat * 4;
            var s = new Synth(bar * 20, MusicRate, true, 9311);
            int[] roots = { -5, -3, -2, -3 };
            int[] pattern = { 0, 2, 4, 2, 5, 4, 2, 4 };
            for (int b = 0; b < 20; b++)
            {
                float at = b * bar;
                int root = roots[b % 4];
                s.Pluck(at, Degree(root), 0.5f, 2.6f, 0.25f, -0.1f);
                for (int i = 0; i < 8; i++)
                    if ((b * 3 + i) % 5 != 4) s.Pluck(at + i * beat * 0.5f, Degree(root + pattern[i] + 2), 0.24f, 1.5f, 0.35f, i % 2 == 0 ? 0.25f : -0.25f);
                if (b % 4 == 2)
                {
                    s.Tone(at, Degree(root + 7), 0.11f, 0.2f, beat * 2f, beat * 2f, Flute, 0.3f, 0.3f);
                    s.Tone(at + beat * 3f, Degree(root + 6), 0.11f, 0.2f, beat * 2f, beat * 2f, Flute, 0.3f, 0.3f);
                }
            }
            for (int i = 0; i < 150; i++) // костёр
            {
                float at = (s.Noise() * 0.5f + 0.5f) * bar * 20f;
                s.Hiss(at, 0.10f + 0.16f * Math.Abs(s.Noise()), 0.001f, 0.002f, 0.02f, 2600f, 1500f, 0.8f, s.Noise() * 0.4f);
            }
            s.Hiss(0f, 0.12f, 4f, bar * 20f - 8f, 4f, 170f, 170f, 0.5f);
            s.Reverb(0.5f, 1.4f);
            return s.Finish(0.45f, 2);
        }

        /// <summary>Битва: бубны, гудящий низ и упрямая лютня.</summary>
        private static SoundData BattleTune()
        {
            const float beat = 60f / 104f, bar = beat * 4;
            var s = new Synth(bar * 16, MusicRate, true, 1733);
            int[] roots = { -5, -5, -3, -5, -5, -5, -2, -3 };
            int[] riff = { 0, 0, 2, 0, 3, 2, 0, 1 };
            for (int b = 0; b < 16; b++)
            {
                float at = b * bar;
                bool quiet = b % 8 == 7;
                s.Drum(at, 62f, 0.95f, 0.5f, 0.5f);
                s.Drum(at + beat * 1.5f, 66f, 0.6f, 0.4f, 0.5f);
                s.Drum(at + beat * 2f, 62f, 0.8f, 0.5f, 0.5f);
                if (!quiet)
                    foreach (float t in new[] { 1f, 2.5f, 3f, 3.5f }) s.Drum(at + beat * t, 150f, 0.34f, 0.16f, 1.6f, 0.35f);
                else
                    for (int i = 0; i < 8; i++) s.Drum(at + beat * (2f + i * 0.25f), 120f + 6f * i, 0.22f + 0.05f * i, 0.18f, 1.2f, -0.2f); // дробь перед новым кругом
                int root = roots[b % 8];
                s.Tone(at, Degree(root) * 0.5f, 0.17f, 0.06f, bar * 0.75f, bar * 0.3f, new[] { 1f, 0.75f, 0.35f, 0.5f, 0.2f, 0.28f, 0.1f }, 0.12f);
                for (int i = 0; i < 8; i++)
                    if (!quiet || i < 4) s.Pluck(at + i * beat * 0.5f, Degree(root + riff[i]), i % 4 == 0 ? 0.36f : 0.24f, 0.55f, 0.6f, -0.3f);
                if (b >= 8 && b % 2 == 0)
                {
                    s.Tone(at, Degree(root + 5 + b % 3), 0.13f, 0.08f, beat * 2.2f, beat * 1.2f, Horn, 0.25f, 0.25f);
                    s.Tone(at + bar, Degree(root + 4), 0.13f, 0.08f, beat * 2.2f, beat * 1.2f, Horn, 0.25f, 0.25f);
                }
            }
            s.Reverb(0.35f, 1.1f);
            return s.Finish(0.55f, 2);
        }
    }
}
