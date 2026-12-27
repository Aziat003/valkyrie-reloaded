using System;

namespace Valkyrie.Core.Audio
{
    /// <summary>Готовый звук: отсчёты −1..1, каналы вперемежку.</summary>
    public class SoundData
    {
        public readonly float[] Samples;
        public readonly int Channels;
        public readonly int Rate;

        public SoundData(float[] samples, int channels, int rate)
        {
            Samples = samples;
            Channels = channels;
            Rate = rate;
        }

        public float Seconds { get { return Samples.Length / (float)(Channels * Rate); } }
    }

    /// <summary>
    /// Холст, на который кладут ноты и шумы. Время в секундах. У кольцевого холста хвост ноты,
    /// не уместившийся в конце, звучит в начале, поэтому повтор идёт без щелчка и паузы.
    /// Чистый C#: звуки собираются в фоне и проверяются тестами без Unity.
    /// </summary>
    public class Synth
    {
        public readonly int Rate;
        public readonly int Length;       // отсчётов на канал
        public readonly bool Loop;
        private readonly float[] _left, _right;
        private uint _noise;

        public Synth(float seconds, int rate, bool loop, uint seed)
        {
            Rate = rate;
            Length = (int)(seconds * rate);
            Loop = loop;
            _left = new float[Length];
            _right = new float[Length];
            _noise = seed == 0 ? 1u : seed;
        }

        public float Noise()
        {
            _noise ^= _noise << 13;
            _noise ^= _noise >> 17;
            _noise ^= _noise << 5;
            return _noise / 2147483648f - 1f;
        }

        /// <summary>Частота ноты: 0 — ля малой октавы, шаг — полутон.</summary>
        public static float Note(int semitones) { return 220f * (float)Math.Pow(2.0, semitones / 12.0); }

        private void Put(int i, float v, float pan)
        {
            if (i < 0) return;
            if (i >= Length)
            {
                if (!Loop) return;
                i %= Length;
            }
            _left[i] += v * (1f - Math.Max(0f, pan));
            _right[i] += v * (1f + Math.Min(0f, pan));
        }

        /// <summary>Щипок струны (Карплус — Стронг). bright 0..1 — звонкость.</summary>
        public void Pluck(float at, float freq, float volume, float seconds, float bright, float pan = 0f)
        {
            // Дробная длина струны, иначе высокие ноты фальшивят
            float period = Rate / freq - 0.5f;
            int n = Math.Max(2, (int)period + 2);
            var line = new float[n];
            float smooth = 0f, mean = 0f;
            for (int i = 0; i < n; i++)
            {
                smooth += (Noise() - smooth) * (0.15f + 0.85f * bright);
                line[i] = smooth;
                mean += smooth / n;
            }
            for (int i = 0; i < n; i++) line[i] -= mean;
            int start = (int)(at * Rate), count = (int)(seconds * Rate), write = 0;
            float loss = (float)Math.Pow(0.001, 1.0 / (freq * seconds)), last = 0f;
            for (int i = 0; i < count; i++)
            {
                float read = write - period;
                if (read < 0) read += n;
                int a = (int)read, b = (a + 1) % n;
                float v = line[a % n] + (line[b] - line[a % n]) * (read - a);
                float next = (v + last) * 0.5f * loss;
                last = v;
                line[write] = next;
                write = (write + 1) % n;
                Put(start + i, v * volume * Math.Min(1f, (count - i) / (0.02f * Rate)), pan);
            }
        }

        /// <summary>Тон с плавным началом и концом. harmonics — сила обертонов, vibrato — в долях полутона.</summary>
        public void Tone(float at, float freq, float volume, float attack, float hold, float release, float[] harmonics, float vibrato = 0f, float pan = 0f, float slideTo = 0f)
        {
            int start = (int)(at * Rate), count = (int)((attack + hold + release) * Rate);
            double phase = 0;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate, k = i / (float)count;
                float f = slideTo > 0f ? freq * (float)Math.Pow(slideTo / freq, k) : freq;
                if (vibrato > 0f) f *= 1f + vibrato * 0.0595f * Math.Min(1f, t / 0.5f) * (float)Math.Sin(2 * Math.PI * 5.1 * t);
                phase += f / Rate;
                float v = 0f;
                for (int h = 0; h < harmonics.Length; h++)
                    if (f * (h + 1) < Rate * 0.45f) v += harmonics[h] * (float)Math.Sin(2 * Math.PI * phase * (h + 1));
                Put(start + i, v * volume * Envelope(t, attack, hold, release), pan);
            }
        }

        /// <summary>Полоса шума: ветер, свист клинка, шаг. Центр плавно едет от from к to.</summary>
        public void Hiss(float at, float volume, float attack, float hold, float release, float from, float to, float width, float pan = 0f)
        {
            int start = (int)(at * Rate), count = (int)((attack + hold + release) * Rate);
            float low = 0f, band = 0f, q = Math.Max(0.05f, width);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate, k = i / (float)Math.Max(1, count);
                float centre = Math.Min(Rate * 0.16f, from * (float)Math.Pow(to / from, k));
                float f = 2f * (float)Math.Sin(Math.PI * centre / Rate);
                low += f * band;
                float high = Noise() - low - q * band;
                band += f * high;
                Put(start + i, band * q * volume * Envelope(t, attack, hold, release), pan);
            }
        }

        /// <summary>Удар в бубен или по телу: тон падает, сверху короткий шум.</summary>
        public void Drum(float at, float freq, float volume, float seconds, float slap, float pan = 0f)
        {
            int start = (int)(at * Rate), count = (int)(seconds * Rate);
            double phase = 0;
            float soft = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                phase += freq * (1f + 1.2f * (float)Math.Exp(-t * 45f)) / Rate;
                float body = (float)(Math.Sin(2 * Math.PI * phase) + 0.35 * Math.Sin(2 * Math.PI * phase * 1.59));
                soft += (Noise() - soft) * 0.35f;
                float v = body * (float)Math.Exp(-t * 6f / seconds) + soft * slap * (float)Math.Exp(-t * 70f);
                Put(start + i, v * volume * Math.Min(1f, i / (0.0015f * Rate)) * Math.Min(1f, (count - i) / (0.01f * Rate)), pan);
            }
        }

        private static float Envelope(float t, float attack, float hold, float release)
        {
            if (t < attack) return t / Math.Max(1e-4f, attack);
            t -= attack + hold;
            if (t <= 0f) return 1f;
            float k = Math.Max(0f, 1f - t / Math.Max(1e-4f, release));
            return k * k;
        }

        /// <summary>Простор вокруг звука: четыре гребёнки на канал.</summary>
        public void Reverb(float amount, float decay)
        {
            Reverb(_left, amount, decay, new[] { 0.0297f, 0.0371f, 0.0411f, 0.0437f });
            Reverb(_right, amount, decay, new[] { 0.0313f, 0.0353f, 0.0427f, 0.0451f });
        }

        private void Reverb(float[] x, float amount, float decay, float[] delays)
        {
            var wet = new float[Length];
            foreach (float d in delays)
            {
                int n = Math.Max(1, (int)(d * Rate));
                var line = new float[n];
                float soft = 0f, gain = (float)Math.Pow(0.001, d / decay);
                int w = 0;
                for (int pass = Loop ? 0 : 1; pass < 2; pass++) // у кольца первый проход только разгоняет хвост
                    for (int i = 0; i < Length; i++)
                    {
                        float v = line[w];
                        soft += (v - soft) * 0.45f;
                        line[w] = x[i] + soft * gain;
                        w = w + 1 == n ? 0 : w + 1;
                        if (pass == 1) wet[i] += v * 0.25f;
                    }
            }
            for (int i = 0; i < Length; i++) x[i] += wet[i] * amount;
        }

        /// <summary>Убрать постоянную составляющую, привести громкость к peak и отдать отсчёты.</summary>
        public SoundData Finish(float peak, int channels)
        {
            double meanL = 0, meanR = 0;
            for (int i = 0; i < Length; i++) { meanL += _left[i]; meanR += _right[i]; }
            meanL /= Length;
            meanR /= Length;
            float top = 1e-6f;
            var result = new float[Length * channels];
            for (int i = 0; i < Length; i++)
            {
                float l = _left[i] - (float)meanL, r = _right[i] - (float)meanR;
                if (channels == 1) result[i] = (l + r) * 0.5f;
                else { result[i * 2] = l; result[i * 2 + 1] = r; }
            }
            foreach (float v in result) top = Math.Max(top, Math.Abs(v));
            for (int i = 0; i < result.Length; i++) result[i] *= peak / top;
            if (!Loop) // короткий звук кончается тишиной, а не щелчком
            {
                int fade = Math.Min(Length, Rate / 200);
                for (int i = 0; i < fade; i++)
                    for (int c = 0; c < channels; c++) result[(Length - 1 - i) * channels + c] *= i / (float)fade;
            }
            return new SoundData(result, channels, Rate);
        }
    }
}
