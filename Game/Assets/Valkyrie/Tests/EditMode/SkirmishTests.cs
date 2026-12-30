using System;
using System.Collections.Generic;
using NUnit.Framework;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Crafting;
using Valkyrie.Core.Data;
using Valkyrie.Core.Skirmish;
using Valkyrie.Core.World;

namespace Valkyrie.Tests
{
    public class SkirmishTests
    {
        private const float Dt = 1f / 60f;
        private GameContent _content;
        private GameSession _s;

        [SetUp]
        public void SetUp()
        {
            _content = DefaultContent.Create();
            _s = GameSession.NewGame(_content, 1);
        }

        private Skirmish Start(string encounter = "e_shore") { return _s.CreateSkirmish(encounter, new WorldPoint(0, 0), 0f, null); }

        private static SkirmishInput Toward(WorldPoint from, WorldPoint to)
        {
            float d = Math.Max(0.01f, from.DistanceTo(to));
            return new SkirmishInput { MoveX = (to.X - from.X) / d, MoveZ = (to.Z - from.Z) / d, AimX = (to.X - from.X) / d, AimZ = (to.Z - from.Z) / d };
        }

        private static SkirmishFoe Nearest(Skirmish k)
        {
            SkirmishFoe best = null;
            foreach (SkirmishFoe f in k.Foes)
                if (f.IsAlive && (best == null || f.Position.DistanceTo(k.HeroPosition) < best.Position.DistanceTo(k.HeroPosition))) best = f;
            return best;
        }

        /// <summary>Игрок-бот. careful: уворачивается от замахов, но замечает их не сразу и не всегда.</summary>
        private static void Play(Skirmish k, bool careful, uint seed)
        {
            var rnd = new Valkyrie.Core.Util.GameRandom(seed);
            var noticed = new Dictionary<int, bool>();
            for (int i = 0; i < 60 * 240 && k.Outcome == SkirmishOutcome.InProgress; i++)
            {
                SkirmishFoe f = Nearest(k);
                var input = new SkirmishInput();
                if (f != null)
                {
                    input = Toward(k.HeroPosition, f.Position);
                    if (f.Position.DistanceTo(k.HeroPosition) < (k.Style.IsRanged ? k.Style.Reach - 3f : k.Style.Reach - 0.4f))
                    {
                        input.MoveX = input.MoveZ = 0f;
                        input.Attack = i % 8 == 0;
                    }
                }
                if (careful)
                    foreach (SkirmishFoe t in k.Foes)
                    {
                        if (t.Action != FoeAction.Windup) { noticed.Remove(t.Id); continue; }
                        if (!noticed.ContainsKey(t.Id)) noticed[t.Id] = rnd.Chance(0.7);
                        if (!noticed[t.Id] || t.WindupTime - t.ActionTime > 0.15f || t.Position.DistanceTo(k.HeroPosition) > 3f) continue;
                        // Вбок и к центру, чтобы не выскочить за край
                        input = Toward(k.HeroPosition, k.Center);
                        input.Dodge = true;
                    }
                k.Step(Dt, input);
            }
        }

        [Test]
        public void Vanguard_IsUpToThirtyPercent_WithoutBosses()
        {
            foreach (EncounterDef enc in _content.Encounters.Values)
            {
                int total = 0, sum = 0;
                int[] v = _s.SkirmishVanguard(enc);
                for (int i = 0; i < v.Length; i++)
                {
                    total += enc.Enemies[i].Count;
                    sum += v[i];
                    if (_content.Unit(enc.Enemies[i].UnitId).Has(UnitTags.Boss)) Assert.AreEqual(0, v[i], enc.Id);
                    else Assert.Less(v[i], enc.Enemies[i].Count, enc.Id);
                }
                Assert.Greater(sum, 0, enc.Id);
                Assert.LessOrEqual(sum, total * 0.34, enc.Id);
            }
        }

        [Test]
        public void ClearedVanguard_WeakensEnemyArmy_AndGivesExperienceOnVictory()
        {
            Skirmish k = Start();
            k.HeroDamage = 1000;
            k.HeroHealth = k.HeroMaxHealth = 100000;
            int morale = _s.State.Morale;
            Play(k, false, 1);
            Assert.AreEqual(SkirmishOutcome.Cleared, k.Outcome);
            SkirmishResult r = _s.FinishSkirmish(k);
            Assert.AreEqual(k.VanguardSize, r.TotalLosses);
            Assert.AreEqual(morale + _s.SkirmishSettings.MoraleCleared, _s.State.Morale);

            Battle b = _s.CreateBattle("e_shore");
            int left = 0;
            foreach (BattleUnit u in b.Alive(BattleSide.Enemy)) left += u.Count;
            Assert.AreEqual(16 - r.TotalLosses, left);
            Assert.IsFalse(b.HeroIsDown);
            foreach (BattleUnit u in b.Units) if (u.Side == BattleSide.Enemy) u.Count = 0;
            b.Outcome = BattleOutcome.PlayerWon;
            Assert.AreEqual(16 * _content.Unit(DefaultContent.Darkling).ExperienceValue, _s.FinishBattle(b).Experience);

            // Следующая битва уже без ослабления
            left = 0;
            foreach (BattleUnit u in _s.CreateBattle("e_shore").Alive(BattleSide.Enemy)) left += u.Count;
            Assert.AreEqual(16, left);
        }

        [Test]
        public void Fallen_InjuresHero_SilencesSpells_AndHeartensEnemy()
        {
            Skirmish k = Start();
            for (int i = 0; i < 60 * 300 && k.Outcome == SkirmishOutcome.InProgress; i++) k.Step(Dt, new SkirmishInput());
            Assert.AreEqual(SkirmishOutcome.Fallen, k.Outcome, "Кто стоит столбом, должен упасть");
            int morale = _s.State.Morale;
            _s.FinishSkirmish(k);
            Assert.AreEqual(morale + _s.SkirmishSettings.MoraleFallen, _s.State.Morale);
            Assert.IsTrue(_s.HeroIsInjured);
            string reason;
            Assert.IsFalse(_s.CanSkirmish("e_shore", out reason));

            Battle b = _s.CreateBattle("e_shore");
            Assert.IsTrue(b.HeroIsDown);
            foreach (SpellDef sp in b.HeroSpells) Assert.IsFalse(b.CanCast(sp));
            BattleUnit foe = b.Units.Find(u => u.Side == BattleSide.Enemy);
            Assert.AreEqual(foe.Def.Attack + _s.SkirmishSettings.FallenEnemyAttackBonus, foe.Attack);

            _s.State.Day += _s.SkirmishSettings.InjuryDays;
            Assert.IsTrue(_s.CanSkirmish("e_shore", out reason), reason);
        }

        [Test]
        public void Fallen_KeepsOnlyPartOfKills()
        {
            Skirmish k = Start("e_ravine");
            k.HeroDamage = 1000;
            k.HeroHealth = k.HeroMaxHealth = 100000;
            for (int i = 0; i < 60 * 120 && k.Slain < 6; i++)
            {
                SkirmishFoe f = Nearest(k);
                SkirmishInput input = f == null ? new SkirmishInput() : Toward(k.HeroPosition, f.Position);
                input.Attack = i % 8 == 0;
                k.Step(Dt, input);
            }
            k.HeroHealth = 1;
            for (int i = 0; i < 60 * 60 && k.Outcome == SkirmishOutcome.InProgress; i++) k.Step(Dt, new SkirmishInput());
            Assert.AreEqual(SkirmishOutcome.Fallen, k.Outcome);
            SkirmishResult r = _s.FinishSkirmish(k);
            Assert.AreEqual(r.Slain * _s.SkirmishSettings.FallenKillsPercent / 100, r.TotalLosses);
        }

        [Test]
        public void LeavingArena_Withdraws_AndKeepsMana()
        {
            Skirmish k = Start();
            for (int i = 0; i < 60 * 30 && k.Outcome == SkirmishOutcome.InProgress; i++) k.Step(Dt, new SkirmishInput { MoveZ = -1f, AimZ = -1f, Run = true });
            Assert.AreEqual(SkirmishOutcome.Withdrawn, k.Outcome);
            int mana = _s.State.Hero.Mana;
            _s.FinishSkirmish(k);
            Assert.AreEqual(mana, _s.State.Hero.Mana);
            Assert.IsFalse(_s.HeroIsInjured);
        }

        [Test]
        public void Wave_SpendsCampaignMana_AndHitsAround()
        {
            Skirmish k = Start();
            foreach (SkirmishFoe f in k.Foes) f.Position = new WorldPoint(k.HeroPosition.X + 2f + f.Id * 0.5f, k.HeroPosition.Z + 1f);
            k.Step(Dt, new SkirmishInput { Wave = true });
            for (int i = 0; i < 30; i++) k.Step(Dt, new SkirmishInput());
            foreach (SkirmishFoe f in k.Foes) Assert.Less(f.Health, f.MaxHealth);
            Assert.AreEqual(_s.State.Hero.Mana - _s.SkirmishSettings.WaveManaCost, k.Mana);
        }

        /// <summary>Один враг вплотную перед героем замахнулся, остальные не мешают.</summary>
        private static SkirmishFoe Duel(Skirmish k)
        {
            SkirmishFoe f = k.Foes[0];
            foreach (SkirmishFoe o in k.Foes) if (o != f) { o.Action = FoeAction.Stagger; o.StaggerTime = 999f; o.Position = new WorldPoint(k.HeroPosition.X, k.HeroPosition.Z - 12f - o.Id); }
            f.Position = new WorldPoint(k.HeroPosition.X, k.HeroPosition.Z + 1.6f);
            f.Heading = 180f;
            f.Action = FoeAction.Windup;
            f.ActionTime = 0f;
            return f;
        }

        [Test]
        public void BlockPressedByCue_Parries_WithHumanReaction()
        {
            foreach (WeaponStyle style in new[] { WeaponStyle.Spear, WeaponStyle.Sword, WeaponStyle.Axe })
                foreach (float reaction in new[] { 0.13f, 0.2f, 0.27f })
                {
                    Skirmish k = Start();
                    k.Style = style;
                    SkirmishFoe f = Duel(k);
                    float seen = -1f;
                    for (int i = 0; i < 90 && f.Action == FoeAction.Windup; i++)
                    {
                        if (seen < 0f && k.ParryCue(f)) seen = k.Elapsed;
                        k.Step(Dt, new SkirmishInput { AimZ = 1f, Block = seen >= 0f && k.Elapsed - seen >= reaction - 0.001f });
                    }
                    Assert.IsTrue(k.Events.Exists(e => e.Type == SkirmishEventType.Parried), style.Kind + ", реакция " + reaction);
                    Assert.IsTrue(Skirmish.IsOpen(f));
                }
        }

        [Test]
        public void Block_CutsSwingAfterHit_ButDoesNotSpeedUpAttacks()
        {
            Skirmish k = Start();
            SkirmishFoe f = Duel(k);
            f.Health = f.MaxHealth = 100000f;
            k.Step(Dt, new SkirmishInput { AimZ = 1f, Attack = true });
            while (k.ActionTime < k.SwingHitAt + 0.1f && k.Action == HeroAction.Attack) k.Step(Dt, new SkirmishInput { AimZ = 1f, Block = true });
            Assert.IsTrue(k.Blocking, "После попадания можно закрыться, не дожидаясь конца удара");

            Func<bool, int> swings = guard =>
            {
                Skirmish s = Start();
                Duel(s);
                s.HeroHealth = s.HeroMaxHealth = 100000f;
                foreach (SkirmishFoe o in s.Foes) { o.Health = 100000f; o.Action = FoeAction.Stagger; o.StaggerTime = 999f; }
                for (int i = 0; i < 180; i++)
                {
                    s.HeroStamina = Skirmish.MaxStamina;
                    s.Step(Dt, new SkirmishInput { AimZ = 1f, Attack = i % 3 == 0, Block = guard });
                }
                return s.Events.FindAll(e => e.Type == SkirmishEventType.HeroSwing).Count;
            };
            Assert.LessOrEqual(swings(true), swings(false));
        }

        [Test]
        public void TiredHero_GetsEventInsteadOfSilence()
        {
            Skirmish k = Start();
            k.HeroStamina = 1f;
            k.Step(Dt, new SkirmishInput { AimZ = 1f, Attack = true });
            Assert.AreEqual(HeroAction.Free, k.Action);
            Assert.IsTrue(k.Events.Exists(e => e.Type == SkirmishEventType.Tired));
        }

        [Test]
        public void Dodge_AvoidsHit_And_Block_ReducesIt()
        {
            Func<bool, bool, float> hurt = (dodge, block) =>
            {
                Skirmish k = Start();
                SkirmishFoe f = k.Foes[0];
                foreach (SkirmishFoe o in k.Foes) if (o != f) { o.Action = FoeAction.Stagger; o.StaggerTime = 999f; }
                f.Position = new WorldPoint(k.HeroPosition.X, k.HeroPosition.Z + 1.6f);
                f.Heading = 180f;
                f.Action = FoeAction.Windup;
                f.ActionTime = 0f;
                for (int i = 0; i < 60; i++)
                {
                    bool now = f.Action == FoeAction.Windup && f.WindupTime - f.ActionTime < 0.12f;
                    k.Step(Dt, new SkirmishInput { AimZ = 1f, Block = block, Dodge = dodge && now });
                    if (f.Action == FoeAction.Recover) break;
                }
                return k.HeroMaxHealth - k.HeroHealth;
            };
            float open = hurt(false, false);
            Assert.Greater(open, 3f);
            Assert.AreEqual(0f, hurt(true, false));
            float blocked = hurt(false, true);
            Assert.Greater(blocked, 0f);
            Assert.Less(blocked, open * 0.4f);
        }

        [Test]
        public void Stage_IsMostlyWalkable_ForEveryEncounter()
        {
            foreach (WorldDef def in WorldCatalog.CreateAll()) CheckStages(new WorldMap(def));
        }

        private void CheckStages(WorldMap map)
        {
            foreach (string enc in _content.Encounters.Keys)
            {
                WorldPoint c = SkirmishStage.Find(map, SkirmishStage.Anchor(map.Def, enc));
                Assert.IsTrue(map.CanStand(c.X, c.Z), enc);
                Assert.Greater(SkirmishStage.Openness(map, c), 0.7f, enc);
                Skirmish k = _s.CreateSkirmish(enc, c, 1f, (p, dx, dz) => map.Move(p, dx, dz));
                Assert.IsTrue(map.CanStand(k.HeroPosition.X, k.HeroPosition.Z), enc);
                Play(k, true, 3);
                Assert.AreNotEqual(SkirmishOutcome.InProgress, k.Outcome, enc + ": бой не должен застревать");
            }
        }

        /// <summary>Ни одно походное оружие не должно быть заведомо лучшим или бесполезным.</summary>
        [Test]
        public void Balance_StarterWeaponsAreComparable()
        {
            foreach (string enc in new[] { "e_shore", "e_hollow", "e_burnt", "e_ford" })
                foreach (string weapon in new[] { WeaponContent.Spear0, WeaponContent.Sword0, WeaponContent.Staff0, WeaponContent.Bow0, WeaponContent.Axe1, WeaponContent.Spear2 })
                {
                    int n = 0;
                    float time = 0, share = 0;
                    const int runs = 40;
                    int level = enc == "e_shore" ? 1 : enc == "e_hollow" ? 3 : enc == "e_burnt" ? 5 : 6; // каким герой сюда приходит
                    for (uint seed = 1; seed <= runs; seed++)
                    {
                        _s = GameSession.NewGame(_content, seed);
                        while (_s.State.Hero.Level < level) _s.AddHeroExperience(_s.XpToNextLevel - _s.State.Hero.Experience);
                        _s.State.Hero.WeaponId = weapon;
                        Skirmish k = Start(enc);
                        Play(k, true, seed);
                        if (k.Outcome == SkirmishOutcome.Cleared) n++;
                        time += k.Elapsed;
                        share += k.Slain / (float)k.VanguardSize;
                    }
                    TestContext.WriteLine("оружие " + enc + " " + weapon + ": побед " + n + "/" + runs + ", сражено " + (100 * share / runs).ToString("0") + "%, " + (time / runs).ToString("0") + " с");
                    Assert.Greater(share / runs, 0.55f, enc + " " + weapon);
                    if (enc == "e_shore") Assert.Greater(n, runs / 2, weapon);
                }
        }

        [Test]
        public void Foes_DoNotStandInsideEachOther()
        {
            Skirmish k = Start("e_hollow");
            k.HeroMaxHealth = k.HeroHealth = 100000;
            int close = 0, pairs = 0;
            for (int i = 0; i < 60 * 20; i++)
            {
                k.Step(Dt, new SkirmishInput());
                if (i < 120) continue; // пока подходят
                for (int a = 0; a < k.Foes.Count; a++)
                    for (int b = a + 1; b < k.Foes.Count; b++)
                    {
                        pairs++;
                        if (k.Foes[a].Position.DistanceTo(k.Foes[b].Position) < (k.Foes[a].Girth + k.Foes[b].Girth) * 0.85f) close++;
                    }
            }
            Assert.Greater(pairs, 0);
            Assert.Less(close / (float)pairs, 0.02f);
        }

        [Test]
        public void Staff_ShootsWhereCameraLooks_WhileRetreating()
        {
            _s.State.Hero.WeaponId = WeaponContent.Staff0;
            Skirmish k = Start();
            SkirmishFoe f = Nearest(k);
            float before = f.Position.DistanceTo(k.HeroPosition);
            SkirmishInput input = Toward(k.HeroPosition, f.Position);
            input.MoveX = -input.MoveX;
            input.MoveZ = -input.MoveZ;
            input.Attack = true;
            WorldPoint from = k.HeroPosition;
            k.Step(Dt, input);
            for (int i = 0; i < 14; i++) k.Step(Dt, input);
            Assert.AreEqual(1, k.Bolts.Count);
            Assert.Less(Math.Abs(Skirmish.DeltaAngle(k.Bolts[0].Heading, Skirmish.HeadingTo(from, f.Position))), 45f);
            Assert.Greater(from.DistanceTo(k.HeroPosition), 0.2f, "Отступает, не прекращая стрелять");
            Assert.Greater(before, 0f);
        }

        [Test]
        public void Staff_HitsFromAfar()
        {
            _s.State.Hero.WeaponId = WeaponContent.Staff0;
            Skirmish k = Start();
            SkirmishFoe f = Nearest(k);
            float d = f.Position.DistanceTo(k.HeroPosition);
            Assert.Greater(d, 5f);
            SkirmishInput input = Toward(k.HeroPosition, f.Position);
            input.MoveX = input.MoveZ = 0f;
            input.Attack = true;
            k.Step(Dt, input);
            for (int i = 0; i < 90; i++) k.Step(Dt, new SkirmishInput());
            Assert.IsTrue(k.Events.Exists(e => e.Type == SkirmishEventType.BoltHit));
        }

        /// <summary>Баланс: умелая игра на первой стае чаще приносит победу, а к броду новичку одному рано.</summary>
        [Test]
        public void Balance_SkillAndLevelMatter()
        {
            const int runs = 40;
            Func<string, int, bool, int> wins = (enc, level, careful) =>
            {
                int n = 0;
                float time = 0, health = 0, slain = 0, size = 0;
                for (uint seed = 1; seed <= runs; seed++)
                {
                    _s = GameSession.NewGame(_content, seed);
                    while (_s.State.Hero.Level < level) _s.AddHeroExperience(_s.XpToNextLevel - _s.State.Hero.Experience);
                    Skirmish k = Start(enc);
                    Play(k, careful, seed);
                    if (k.Outcome == SkirmishOutcome.Cleared) { n++; health += k.HeroHealth / k.HeroMaxHealth; }
                    time += k.Elapsed;
                    slain += k.Slain;
                    size = k.VanguardSize;
                }
                TestContext.WriteLine(enc + ", ур. " + level + (careful ? ", осторожно" : ", напролом") + ": побед " + n + "/" + runs + ", сражено " + (slain / runs).ToString("0.0") + "/" + size
                    + ", " + (time / runs).ToString("0") + " с, здоровья при победе " + (n > 0 ? (100 * health / n).ToString("0") : "-") + "%");
                return n;
            };
            foreach (string enc in new[] { "e_shore", "e_hollow", "e_burnt", "e_ford", "e_ravine", "e_boss", "e_spirit" })
                foreach (int level in new[] { 1, 3, 5, 7 })
                {
                    wins(enc, level, false);
                    wins(enc, level, true);
                }
            Assert.Greater(wins("e_shore", 1, true), runs / 2);
            Assert.Less(wins("e_ford", 1, false), runs / 2);
            Assert.Greater(wins("e_ravine", 5, true), wins("e_ravine", 1, true));
        }
    }
}
