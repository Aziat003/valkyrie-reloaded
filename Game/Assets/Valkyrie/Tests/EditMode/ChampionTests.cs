using System.Collections.Generic;
using NUnit.Framework;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Core.Hex;
using Valkyrie.Core.Util;

namespace Valkyrie.Tests
{
    public class ChampionTests
    {
        private GameContent _content;
        private GameSession _s;

        [SetUp]
        public void SetUp()
        {
            _content = DefaultContent.Create();
            _s = GameSession.NewGame(_content, 7);
        }

        private ChampionState Recruit(string id)
        {
            string msg;
            _s.NodeState(_content.Champion(id).NodeId).Cleared = true;
            Assert.IsTrue(_s.RecruitChampion(id, out msg), msg);
            return _s.FindChampion(id);
        }

        private BattleUnit Put(Battle b, int id, string unitId, BattleSide side, int count, int speed, int col, int row)
        {
            UnitDef def = _content.Unit(unitId);
            var u = new BattleUnit { Id = id, Def = def, Side = side, DisplayName = def.NamePlural, Count = count, StartCount = count,
                MaxHealth = def.Health, TopHealth = def.Health, Attack = def.Attack, Defense = def.Defense, Speed = speed, Position = HexCoord.FromOffset(col, row) };
            b.Units.Add(u);
            return u;
        }

        [Test]
        public void EveryChampion_HasTwoBranches_EachWithFinalRank()
        {
            Assert.AreEqual(3, _content.Champions.Count);
            foreach (ChampionDef def in _content.Champions)
            {
                ChampionRankDef root = _content.Rank(def.RootRankId);
                Assert.AreEqual(0, root.ExperienceRequired);
                Assert.AreEqual(2, root.Next.Count, def.Name);
                foreach (string id in root.Next)
                {
                    ChampionRankDef second = _content.Rank(id);
                    Assert.AreEqual(1, second.Next.Count, second.Title);
                    ChampionRankDef last = _content.Rank(second.Next[0]);
                    Assert.Greater(last.ExperienceRequired, second.ExperienceRequired);
                    Assert.IsEmpty(last.Next);
                    Assert.IsNotEmpty(_content.Unit(last.Id).AbilityLines(), last.Title);
                }
            }
        }

        [Test]
        public void EveryChampion_HasSkillsForTheWholeCampaign()
        {
            var ids = new HashSet<string>();
            foreach (ChampionDef def in _content.Champions)
            {
                Assert.AreEqual(12, _s.SkillsOf(def.Id).Count, def.Name);
                foreach (ChampionSkillDef k in _s.SkillsOf(def.Id))
                {
                    Assert.IsTrue(ids.Add(k.Id), k.Id);
                    Assert.IsNotEmpty(k.Text(), k.Id);
                }
            }
        }

        [Test]
        public void Skills_NeedLevelAndPreviousTier_AndWorkInBattle()
        {
            ChampionState ch = Recruit(ChampionContent.Warrior);
            string msg, first = ch.Id + "_body_1", second = ch.Id + "_body_2";
            Assert.AreEqual(1, _s.ChampionLevel(ch));
            Assert.IsFalse(_s.LearnSkill(ch, first, out msg), "На первом уровне очков нет");
            ch.Experience = _s.ChampionXpForLevel(2);
            Assert.AreEqual(1, _s.SkillPoints(ch));
            Assert.IsFalse(_s.LearnSkill(ch, second, out msg), "Вторая ступень закрыта без первой");
            Assert.IsFalse(_s.LearnSkill(ch, ChampionContent.Archer + "_body_1", out msg), "Чужое умение");
            int rankHealth = _content.Unit(ch.RankId).Health;
            Assert.IsTrue(_s.LearnSkill(ch, first, out msg), msg);
            Assert.AreEqual(0, _s.SkillPoints(ch));
            BattleUnit unit = _s.CreateBattle("e_shore").Units.Find(u => u.ChampionId == ch.Id);
            Assert.AreEqual(rankHealth + 20, unit.MaxHealth);
            Assert.AreEqual(rankHealth, _content.Unit(ch.RankId).Health, "Описание звания не должно меняться");
        }

        [Test]
        public void AllSkills_CanBeLearned_ThenPointsStop()
        {
            ChampionState ch = Recruit(ChampionContent.Warrior);
            string msg;
            ch.Experience = _s.ChampionXpForLevel(20);
            foreach (ChampionSkillDef k in _s.SkillsOf(ch.Id)) Assert.IsTrue(_s.LearnSkill(ch, k.Id, out msg), msg);
            Assert.AreEqual(0, _s.SkillPoints(ch));
            Assert.IsFalse(_s.AnyChampionCanLearn);
        }

        [Test]
        public void Recruit_CostsOnlyLeadership_OnlyOnce()
        {
            int gold = _s.State.Gold, used = _s.LeadershipUsed;
            Recruit(ChampionContent.Warrior);
            ChampionDef def = _content.Champion(ChampionContent.Warrior);
            Assert.AreEqual(gold, _s.State.Gold);
            Assert.AreEqual(used + def.LeadershipCost, _s.LeadershipUsed);
            string msg;
            Assert.IsFalse(_s.RecruitChampion(ChampionContent.Warrior, out msg));
            Assert.IsFalse(_s.RecruitChampion(ChampionContent.Healer, out msg), "Лекарка ещё в плену у брода");
        }

        [Test]
        public void OldSave_WithoutTheScene_CanStillTakeTheHero()
        {
            string reason;
            Assert.IsFalse(_s.CanRecruitChampion(ChampionContent.Archer, out reason));
            _s.State.BattlesWon = 5; // одних побед мало, герой ждёт в своём месте
            Assert.IsFalse(_s.CanRecruitChampion(ChampionContent.Archer, out reason));
            _s.NodeState("hollow").Cleared = true;
            Assert.IsTrue(_s.CanRecruitChampion(ChampionContent.Archer, out reason), reason);
        }

        /// <summary>Каждого героя встречают после его боя, и он вступает при любом ответе.</summary>
        [TestCase(ChampionContent.Warrior)]
        [TestCase(ChampionContent.Archer)]
        [TestCase(ChampionContent.Healer)]
        public void Champion_JoinsAfterHisBattle_WhateverTheAnswer(string id)
        {
            string encounter = _content.Node(_content.Champion(id).NodeId).EncounterId;
            for (int answer = 0; answer < 2; answer++)
            {
                GameSession s = GameSession.NewGame(_content, 7);
                int gold = s.State.Gold;
                s.ApplyChoice(s.NextEvent(EventTrigger.AfterBattle, encounter), answer);
                Assert.NotNull(s.FindChampion(id));
                Assert.AreEqual(gold, s.State.Gold);
                Assert.IsNull(s.NextEvent(EventTrigger.AfterBattle, encounter));
            }
        }

        [Test]
        public void OldSave_WithHiredHero_SkipsTheMeeting()
        {
            Recruit(ChampionContent.Warrior);
            Assert.IsNull(_s.NextEvent(EventTrigger.AfterBattle, "e_shore"));
        }

        [Test]
        public void Champion_WaitsInCamp_WhenLeadershipIsShort()
        {
            _s.State.Hero.Leadership = _s.LeadershipUsed;
            _s.NodeState("shore").Cleared = true;
            _s.ApplyChoice(_s.NextEvent(EventTrigger.AfterBattle, "e_shore"), 0);
            ChampionDef def = _content.Champion(ChampionContent.Warrior);
            Assert.IsTrue(_s.ChampionWaits(def));
            _s.State.Hero.Leadership += def.LeadershipCost;
            string msg;
            Assert.IsTrue(_s.RecruitChampion(def.Id, out msg), msg);
        }

        /// <summary>Настороженный герой позже сам говорит, поверил ли он, а доверившийся сразу молчит.</summary>
        [TestCase(0, false)]
        [TestCase(1, true)]
        public void WaryChampion_SpeaksAgain_AfterTheColumnIsFreed(int answer, bool speaks)
        {
            _s.ApplyChoice(_s.NextEvent(EventTrigger.AfterBattle, "e_shore"), answer);
            _s.NodeState("ravine").Cleared = true;
            StoryEventDef trust = _content.Events.Find(e => e.Id == "trust_warrior");
            _s.State.Day = _s.State.LastEventDay + 1;
            Assert.AreEqual(speaks, _s.Meets(trust.Requirement));
        }

        [Test]
        public void Promotion_NeedsExperience_AndClosesOtherBranch()
        {
            ChampionState ch = Recruit(ChampionContent.Warrior);
            string msg;
            Assert.IsFalse(_s.PromoteChampion(ch, ChampionContent.Slasher, out msg));
            ch.Experience = 100;
            Assert.AreEqual(2, _s.AvailablePromotions(ch).Count);
            Assert.IsFalse(_s.PromoteChampion(ch, ChampionContent.LivingWall, out msg), "Через звание перескочить нельзя");
            Assert.IsTrue(_s.PromoteChampion(ch, ChampionContent.Slasher, out msg), msg);
            ch.Experience = 10000;
            Assert.IsFalse(_s.PromoteChampion(ch, ChampionContent.Shieldbearer, out msg));
            Assert.IsFalse(_s.PromoteChampion(ch, ChampionContent.LivingWall, out msg));
            Assert.IsTrue(_s.PromoteChampion(ch, ChampionContent.BattleStorm, out msg), msg);
            Assert.IsEmpty(_s.AvailablePromotions(ch));
        }

        [Test]
        public void RankStatus_FollowsChosenBranch()
        {
            ChampionDef def = _content.Champion(ChampionContent.Warrior);
            Assert.AreEqual(ChampionRankStatus.Current, _s.RankStatus(def, null, ChampionContent.Duelist));
            Assert.AreEqual(ChampionRankStatus.Locked, _s.RankStatus(def, null, ChampionContent.Slasher));
            ChampionState ch = Recruit(ChampionContent.Warrior);
            ch.Experience = 100;
            Assert.AreEqual(ChampionRankStatus.Available, _s.RankStatus(def, ch, ChampionContent.Slasher));
            string msg;
            _s.PromoteChampion(ch, ChampionContent.Slasher, out msg);
            Assert.AreEqual(ChampionRankStatus.Passed, _s.RankStatus(def, ch, ChampionContent.Duelist));
            Assert.AreEqual(ChampionRankStatus.Closed, _s.RankStatus(def, ch, ChampionContent.Shieldbearer));
            Assert.AreEqual(ChampionRankStatus.Closed, _s.RankStatus(def, ch, ChampionContent.LivingWall));
            Assert.AreEqual(ChampionRankStatus.Locked, _s.RankStatus(def, ch, ChampionContent.BattleStorm));
        }

        [Test]
        public void ChampionStandsOnField_AsSingleUnit_WithRankStats()
        {
            ChampionState ch = Recruit(ChampionContent.Warrior);
            ch.RankId = ChampionContent.Shieldbearer;
            Battle b = _s.CreateBattle("e_shore");
            BattleUnit u = b.Units.Find(x => x.ChampionId == ch.Id);
            Assert.IsNotNull(u);
            Assert.AreEqual(1, u.Count);
            Assert.AreEqual(_content.Unit(ChampionContent.Shieldbearer).Health, u.TotalHealth);
        }

        [Test]
        public void EachHeroHasOneSexSetByStory()
        {
            Assert.IsFalse(_content.Champion(ChampionContent.Warrior).IsFemale);
            Assert.IsTrue(_content.Champion(ChampionContent.Archer).IsFemale);
            Assert.IsTrue(_content.Champion(ChampionContent.Healer).IsFemale);

            // Облик не хранится в сохранении, поэтому старое сохранение с другим обликом откроется с правильным
            Assert.IsNull(typeof(ChampionState).GetField("IsFemale"));

            ChampionState ch = Recruit(ChampionContent.Warrior);
            BattleUnit u = _s.CreateBattle("e_shore").Units.Find(x => x.ChampionId == ch.Id);
            Assert.AreEqual(Names.ChampionWarrior, u.DisplayName);
            Assert.AreEqual(Names.RankDuelist, u.ChampionRank);
        }

        [Test]
        public void FallenChampion_SkipsBattles_UntilHealed()
        {
            ChampionState ch = Recruit(ChampionContent.Warrior);
            Battle b = _s.CreateBattle("e_shore");
            foreach (BattleUnit u in b.Units) if (u.Side == BattleSide.Enemy || u.ChampionId != null) u.Count = 0;
            b.Defend();
            Assert.AreEqual(BattleOutcome.PlayerWon, b.Outcome);
            BattleReport rep = _s.FinishBattle(b);
            Assert.IsTrue(ch.IsDown);
            Assert.AreEqual(rep.Experience / 2, ch.Experience);
            Assert.IsTrue(rep.Champions[0].Fell);
            Assert.IsNull(_s.CreateBattle("e_hollow").Units.Find(x => x.ChampionId != null));
            string msg;
            Assert.IsTrue(_s.HealChampion(ch, out msg), msg);
            Assert.IsNotNull(_s.CreateBattle("e_hollow").Units.Find(x => x.ChampionId != null));
        }

        [Test]
        public void Injury_StaysAfterHealing_AndPassesWithDays()
        {
            ChampionState ch = Recruit(ChampionContent.Warrior);
            UnitDef healthy = _s.ChampionUnit(ch);
            Battle b = _s.CreateBattle("e_shore");
            foreach (BattleUnit u in b.Units) if (u.Side == BattleSide.Enemy || u.ChampionId != null) u.Count = 0;
            b.Defend();
            BattleReport rep = _s.FinishBattle(b);
            Assert.AreNotEqual(ChampionInjury.None, ch.Injury);
            Assert.IsTrue(rep.Messages.Exists(m => m.Contains(GameSession.InjuryText(ch.Injury))));
            string msg;
            _s.ReturnToSettlement();
            Assert.IsTrue(_s.HealChampion(ch, out msg), msg);
            UnitDef hurt = _s.ChampionUnit(ch);
            Assert.IsTrue(hurt.Health < healthy.Health || hurt.Move < healthy.Move || hurt.DamageMax < healthy.DamageMax);
            for (int day = 0; day < GameSession.InjuryDays; day++) _s.Rest(out msg);
            Assert.AreEqual(ChampionInjury.None, ch.Injury);
            Assert.AreEqual(healthy.Health, _s.ChampionUnit(ch).Health);
            Assert.AreEqual(healthy.Move, _s.ChampionUnit(ch).Move);
        }

        [Test]
        public void EveryInjury_WeakensInItsOwnWay()
        {
            ChampionState ch = Recruit(ChampionContent.Warrior);
            UnitDef healthy = _s.ChampionUnit(ch);
            ch.Injury = ChampionInjury.Arm;
            Assert.Less(_s.ChampionUnit(ch).DamageMax, healthy.DamageMax);
            ch.Injury = ChampionInjury.Leg;
            Assert.AreEqual(healthy.Move - 1, _s.ChampionUnit(ch).Move);
            ch.Injury = ChampionInjury.Ribs;
            Assert.Less(_s.ChampionUnit(ch).Health, healthy.Health);
        }

        [Test]
        public void Retreat_DoesNotKillChampion()
        {
            ChampionState ch = Recruit(ChampionContent.Warrior);
            Battle b = _s.CreateBattle("e_shore");
            Assert.IsTrue(b.Retreat());
            _s.FinishBattle(b);
            Assert.IsFalse(ch.IsDown);
            Assert.AreEqual(0, ch.Experience);
        }

        [Test]
        public void Cleave_HitsOtherAdjacentEnemies()
        {
            var b = new Battle(new HexGrid(7, 5), new GameRandom(3));
            BattleUnit hero = Put(b, 1, ChampionContent.Slasher, BattleSide.Player, 1, 20, 2, 2);
            List<HexCoord> around = new List<HexCoord>(hero.Position.Neighbors());
            BattleUnit a = Put(b, 2, DefaultContent.Darkling, BattleSide.Enemy, 20, 1, 0, 0);
            BattleUnit c = Put(b, 3, DefaultContent.Darkling, BattleSide.Enemy, 20, 1, 0, 0);
            BattleUnit far = Put(b, 4, DefaultContent.Darkling, BattleSide.Enemy, 20, 1, 6, 4);
            a.Position = around[0];
            c.Position = around[1];
            b.Start();
            int full = c.TotalHealth;
            Assert.IsTrue(b.MeleeAttack(a.Id, hero.Position));
            Assert.Less(c.TotalHealth, full);
            Assert.Less(a.TotalHealth, c.TotalHealth, "Основная цель получает больше");
            Assert.AreEqual(full, far.TotalHealth);
        }

        [Test]
        public void Aura_ProtectsOnlyNeighbours()
        {
            var b = new Battle(new HexGrid(9, 5), new GameRandom(3));
            BattleUnit hero = Put(b, 1, ChampionContent.LivingWall, BattleSide.Player, 1, 20, 2, 2);
            BattleUnit near = Put(b, 2, DefaultContent.Spearman, BattleSide.Player, 10, 5, 3, 2);
            BattleUnit away = Put(b, 3, DefaultContent.Spearman, BattleSide.Player, 10, 5, 0, 0);
            Put(b, 4, DefaultContent.Darkling, BattleSide.Enemy, 20, 1, 8, 4);
            b.Start();
            Assert.AreEqual(near.Defense + hero.Def.AuraDefense, near.EffectiveDefense);
            Assert.AreEqual(away.Defense, away.EffectiveDefense);
            Assert.AreEqual(hero.Defense, hero.EffectiveDefense, "На себя аура не действует");
        }

        [Test]
        public void Mending_RaisesFallen_LimitedPerBattle()
        {
            var b = new Battle(new HexGrid(11, 8), new GameRandom(3));
            BattleUnit healer = Put(b, 1, ChampionContent.Herbalist, BattleSide.Player, 1, 20, 0, 0);
            BattleUnit spear = Put(b, 2, DefaultContent.Spearman, BattleSide.Player, 50, 5, 0, 4);
            Put(b, 3, DefaultContent.Darkling, BattleSide.Enemy, 20, 1, 10, 7);
            spear.TakeDamage(400);
            int before = spear.TotalHealth;
            b.Start();
            Assert.AreEqual(before + healer.Def.Mending, spear.TotalHealth);
            for (int i = 0; i < 60 && b.Outcome == BattleOutcome.InProgress; i++) b.Defend();
            Assert.AreEqual(before + healer.Def.Mending * UnitDef.MendingPerBattle, spear.TotalHealth);
        }

        [Test]
        public void DoubleShotAndSplash_Work()
        {
            var b = new Battle(new HexGrid(11, 8), new GameRandom(3));
            Put(b, 1, ChampionContent.FalconEye, BattleSide.Player, 1, 20, 0, 0);
            Put(b, 2, ChampionContent.StormVoice, BattleSide.Player, 1, 19, 0, 4);
            BattleUnit target = Put(b, 3, DefaultContent.Darkling, BattleSide.Enemy, 50, 1, 8, 4);
            BattleUnit beside = Put(b, 4, DefaultContent.Darkling, BattleSide.Enemy, 50, 1, 9, 4);
            b.Start();
            Assert.IsTrue(b.Shoot(target.Id));
            Assert.AreEqual(2, b.Events.FindAll(e => e.Type == BattleEventType.Shoot).Count);
            int full = beside.TotalHealth;
            Assert.IsTrue(b.Shoot(target.Id));
            Assert.Less(beside.TotalHealth, full);
        }
    }
}
