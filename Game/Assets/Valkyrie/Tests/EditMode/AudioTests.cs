using System;
using NUnit.Framework;
using Valkyrie.Core.Audio;
using Valkyrie.Core.Content;
using Valkyrie.Core.World;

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

        [Test]
        public void Ambience_StaysInRange_EverywhereOnEveryMap()
        {
            foreach (WorldDef def in WorldCatalog.CreateAll())
            {
                var map = new WorldMap(def);
                foreach (Ambient id in Enum.GetValues(typeof(Ambient)))
                    for (float x = 0f; x <= 400f; x += 40f)
                        for (float z = 0f; z <= 400f; z += 40f)
                            Assert.That(Ambience.Level(id, map, new WorldPoint(x, z)), Is.InRange(0f, 1f), def.Id + " " + id);
                foreach (StructureDef s in def.Structures)
                    if (s.Kind == StructureKind.Campfire) Assert.AreEqual(1f, Ambience.Level(Ambient.Fire, map, s.Position), 0.001f, def.Id);
            }
        }

        [Test]
        public void Ambience_HearsCampBuildingFires()
        {
            var map = new WorldMap(WorldCatalog.CreateAll()[0]);
            WorldPoint at = new WorldPoint(-500f, -500f);
            var camp = new[] { new StructureDef { Kind = StructureKind.Campfire, Position = at } };
            Assert.AreEqual(0f, Ambience.Level(Ambient.Fire, map, at));
            Assert.AreEqual(1f, Ambience.Level(Ambient.Fire, map, at, camp), 0.001f);
        }

        [Test]
        public void Ambience_FadesWithDistance()
        {
            Assert.AreEqual(1f, Ambience.Near(0f, 10f), 0.001f);
            Assert.Greater(Ambience.Near(3f, 10f), Ambience.Near(6f, 10f));
            Assert.AreEqual(0f, Ambience.Near(10f, 10f));
            Assert.AreEqual(0f, Ambience.Near(float.MaxValue, 10f));
        }
    }
}
