using System;
using NUnit.Framework;
using Valkyrie.Core.Audio;

namespace Valkyrie.Tests
{
    public class AudioTests
    {
        private static void Check(SoundData d, string name, out double rms)
        {
            double sum = 0, mean = 0;
            foreach (float v in d.Samples)
            {
                Assert.IsFalse(float.IsNaN(v) || float.IsInfinity(v), name);
                Assert.LessOrEqual(Math.Abs(v), 1f, name);
                sum += v * v;
                mean += v;
            }
            rms = Math.Sqrt(sum / d.Samples.Length);
            Assert.Greater(rms, 0.005, name + " не слышно");
            Assert.Less(Math.Abs(mean / d.Samples.Length), 0.01, name);
        }

        [Test]
        public void EveryEffect_IsAudible_AndEndsInSilence()
        {
            foreach (Sfx id in Enum.GetValues(typeof(Sfx)))
            {
                SoundData d = SoundBank.Effect(id);
                double rms;
                Check(d, id.ToString(), out rms);
                Assert.Less(Math.Abs(d.Samples[d.Samples.Length - 1]), 0.01f, id + " обрывается щелчком");
                Assert.Less(d.Seconds, 5f, id.ToString());
            }
        }

        [Test]
        public void Music_LoopsWithoutAClick()
        {
            foreach (Tune id in Enum.GetValues(typeof(Tune)))
            {
                SoundData d = SoundBank.Music(id);
                double rms;
                Check(d, id.ToString(), out rms);
                TestContext.WriteLine(id + ": " + d.Seconds.ToString("0.0") + " с, средняя громкость " + rms.ToString("0.000"));
                Assert.Greater(d.Seconds, 30f, id.ToString());
                int n = d.Samples.Length;
                float biggest = 0f;
                for (int i = 2; i < n; i += 2) biggest = Math.Max(biggest, Math.Abs(d.Samples[i] - d.Samples[i - 2]));
                Assert.LessOrEqual(Math.Abs(d.Samples[0] - d.Samples[n - 2]), biggest, id + ": стык громче, чем сама музыка");
            }
        }
    }
}
