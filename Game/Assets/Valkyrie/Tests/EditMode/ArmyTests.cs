using System.Collections.Generic;
using NUnit.Framework;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Core.Hex;

namespace Valkyrie.Tests
{
    /// <summary>Устройство войска: объединение отрядов, места, расстановка вне боя, управляющий.</summary>
    public class ArmyTests
    {
        private GameContent _content;
        private GameSession _s;
        private string _msg;

        [SetUp]
        public void SetUp()
        {
            _content = DefaultContent.Create();
            _s = GameSession.NewGame(_content, 11);
            _s.State.Hero.Leadership = 2000;
            _s.State.Gold = 5000;
        }

        private Squad Veterans(string unit, int count, string name)
        {
            var sq = new Squad { Uid = _s.State.NextSquadUid++, UnitId = unit, Count = count, IsVeteran = true, VeteranName = name, BattlesSurvived = 3 };
            _s.State.Army.Add(sq);
            return sq;
        }

        private ChampionState Join(string id)
        {
            var ch = new ChampionState { Id = id, RankId = _content.Champion(id).RootRankId };
            _s.State.Champions.Add(ch);
            return ch;
        }

        private void JoinAll() { foreach (ChampionDef d in _content.Champions) Join(d.Id); }

        private void Win(Battle b)
        {
            foreach (BattleUnit u in b.Units) if (u.Side == BattleSide.Enemy) u.Count = 0;
            b.Outcome = BattleOutcome.PlayerWon;
            _s.FinishBattle(b);
        }

        // --- Объединение ---

        [Test]
        public void OldSave_EqualSquadsAreMerged_VeteransApartFromRecruits()
        {
            _s.State.Army.Clear();
            Squad a = Veterans(DefaultContent.Spearman, 10, "Первые");
            a.Wounded = 3;
            Veterans(DefaultContent.Spearman, 6, "Вторые").HasShields = true;
            _s.State.Army.Add(new Squad { Uid = 90, UnitId = DefaultContent.Spearman, Count = 5, Trained = true });
            _s.State.Army.Add(new Squad { Uid = 91, UnitId = DefaultContent.Spearman, Count = 12 });
            _s.State.Army.Add(new Squad { Uid = 92, UnitId = DefaultContent.Archer, Count = 7 });

            var opened = new GameSession(_content, _s.State);
            Assert.AreEqual(3, opened.State.Army.Count);
            Squad vets = opened.State.Army.Find(q => q.IsVeteran);
            Assert.AreEqual(16, vets.Count);
            Assert.AreEqual(3, vets.Wounded);
            Assert.AreEqual("Первые", vets.VeteranName);
            CollectionAssert.AreEqual(new[] { "Вторые" }, vets.JoinedVeterans);
            Assert.IsTrue(vets.HasShields);
            Squad fresh = opened.State.Army.Find(q => !q.IsVeteran && q.UnitId == DefaultContent.Spearman);
            Assert.AreEqual(17, fresh.Count);
            Assert.AreEqual(5, fresh.TrainedCount);
            Assert.IsFalse(fresh.Trained, "обучено меньше половины");

            _s.AddSquad(DefaultContent.Spearman, 10, true);
            Assert.IsTrue(fresh.Trained, "обучено больше половины");
            Assert.AreEqual(3, new GameSession(_content, _s.State).State.Army.Count, "повторное открытие ничего не меняет");
            Assert.AreEqual(1, vets.JoinedVeterans.Count);
        }

        [Test]
        public void NewVeterans_JoinTheVeterans_AfterBattle()
        {
            Squad old = Veterans(DefaultContent.Spearman, 40, "Старые");
            Squad young = _s.State.Army.Find(q => q.UnitId == DefaultContent.Spearman && !q.IsVeteran);
            int count = young.Count, slots = _s.State.Army.Count;
            young.BattlesSurvived = _s.Settings.BattlesToVeteran - 1;
            Win(_s.CreateBattle("e_shore"));
            Assert.AreEqual(slots - 1, _s.State.Army.FindAll(q => q.UnitId != DefaultContent.Shieldman).Count);
            Assert.AreEqual(40 + count, old.Count);
            Assert.AreEqual(1, old.JoinedVeterans.Count);
        }

        [Test]
        public void SquadOnTheRoad_JoinsWhenItReturns()
        {
            Squad sq = _s.State.Army.Find(q => q.UnitId == DefaultContent.Spearman);
            int was = sq.Count;
            _s.State.Provisions = 500;
            Assert.IsTrue(_s.SendSquad(_content.Expeditions.Find(x => x.Id == "near_wood"), sq, out _msg), _msg);
            Assert.IsTrue(_s.Recruit(DefaultContent.Spearman, 5, out _msg), _msg);
            Assert.AreEqual(2, _s.State.Army.FindAll(q => q.UnitId == DefaultContent.Spearman).Count);
            for (int i = 0; i < 6; i++) _s.Rest(out _msg);
            List<Squad> now = _s.State.Army.FindAll(q => q.UnitId == DefaultContent.Spearman);
            Assert.AreEqual(1, now.Count);
            Assert.AreEqual(was + 5, now[0].Count + now[0].Wounded);
        }

        [Test]
        public void Mentors_TakeOneSquadOutOfTheStack()
        {
            _s.State.Army.Clear();
            Veterans(DefaultContent.Spearman, 20, "Первые").Wounded = 1;
            Veterans(DefaultContent.Spearman, 9, "Вторые");
            _s = new GameSession(_content, _s.State);
            Squad sq = _s.State.Army[0];
            Assert.IsTrue(_s.LeaveAsMentor(sq, out _msg), _msg);
            Assert.AreEqual("Вторые", _s.State.Settlement.Mentors[0].Name);
            Assert.AreEqual(30, _s.State.Settlement.Mentors[0].Count + sq.Count + sq.Wounded);
            Assert.AreEqual(15, sq.Count + sq.Wounded);
            Assert.IsEmpty(sq.JoinedVeterans);
            Assert.IsTrue(_s.LeaveAsMentor(sq, out _msg), _msg);
            Assert.IsEmpty(_s.State.Army);
        }

        [Test]
        public void SevenSquadSlots()
        {
            _s.State.Army.Clear();
            string[] units = { DefaultContent.Spearman, DefaultContent.Archer, DefaultContent.Rider, DefaultContent.Shieldman };
            foreach (string u in units) Assert.IsNotNull(_s.AddSquad(u, 5, false));
            for (int i = 0; i < 3; i++) Veterans(units[i], 5, "В" + i);
            Assert.IsNull(_s.AddSquad(DefaultContent.Herbalist, 5, false), "восьмого места нет");
            Assert.IsNotNull(_s.AddSquad(DefaultContent.Archer, 5, false), "к своим можно всегда");
        }

        // --- Расстановка ---

        [Test]
        public void FullArmy_StandsOnDifferentCells()
        {
            _s.State.Army.Clear();
            string[] units = { DefaultContent.Spearman, DefaultContent.Rider, DefaultContent.Shieldman, DefaultContent.Archer };
            foreach (string u in units) _s.AddSquad(u, 5, false);
            for (int i = 0; i < 3; i++) Veterans(units[i], 5, "В" + i);
            JoinAll();
            Battle b = _s.CreateBattle("e_shore");
            var cells = new HashSet<HexCoord>();
            foreach (BattleUnit u in b.Units) Assert.IsTrue(cells.Add(u.Position), u.DisplayName);
            Assert.AreEqual(10, b.Units.FindAll(u => u.Side == BattleSide.Player).Count);
        }

        [Test]
        public void Formation_IsUsedInBattle_AndSwaps()
        {
            JoinAll();
            List<FormationSlot> before = _s.Formation();
            FormationSlot archers = before.Find(x => x.Squad != null && x.Squad.UnitId == DefaultContent.Archer), hero = before.Find(x => x.Champion != null);
            Assert.IsTrue(_s.PlaceInFormation(archers, 2, 7));
            Assert.IsTrue(_s.PlaceInFormation(hero, 2, 7), "занятая клетка: меняются местами");
            Assert.IsFalse(_s.PlaceInFormation(hero, FormationPlan.Depth, 0), "дальше стоят не мы");
            Assert.IsFalse(_s.PlaceInFormation(hero, 0, BattleSetup.Rows));

            foreach (string encounter in new[] { "e_shore", "e_boss" })
            {
                Battle b = _s.CreateBattle(encounter);
                Assert.AreEqual(HexCoord.FromOffset(2, 7), b.Units.Find(u => u.ChampionId == hero.Champion.Id).Position);
                Assert.AreEqual(HexCoord.FromOffset(hero.Col, hero.Row), b.Units.Find(u => u.SquadUid == archers.Squad.Uid).Position);
                foreach (FormationSlot x in before)
                    if (x != archers && x != hero && x.Squad != null)
                        Assert.AreEqual(HexCoord.FromOffset(x.Col, x.Row), b.Units.Find(u => u.SquadUid == x.Squad.Uid).Position, "остальные не сдвинулись");
            }

            _s.ResetFormation();
            List<FormationSlot> after = _s.Formation();
            for (int i = 0; i < before.Count; i++) Assert.AreEqual(FormationPlan.CellId(before[i].Col, before[i].Row), FormationPlan.CellId(after[i].Col, after[i].Row));
        }

        [Test]
        public void Newcomer_FindsAFreeCell()
        {
            FormationSlot first = _s.Formation()[0];
            _s.PlaceInFormation(first, 1, 0);
            Join(ChampionContent.Warrior);
            var cells = new HashSet<int>();
            foreach (FormationSlot x in _s.Formation()) Assert.IsTrue(cells.Add(FormationPlan.CellId(x.Col, x.Row)));
            Assert.IsTrue(first.Squad.Cell == FormationPlan.CellId(1, 0));
        }

        // --- Управляющий ---

        [Test]
        public void Governor_StaysHome_AndCanBeReplaced()
        {
            JoinAll();
            _s.State.ActiveChampionId = ChampionContent.Warrior;
            int used = _s.LeadershipUsed, price = _s.RecruitPrice(DefaultContent.Rider);
            Assert.IsTrue(_s.SetGovernor(ChampionContent.Warrior, out _msg), _msg);
            Assert.IsNull(_s.ActiveChampion);
            Assert.IsFalse(_s.SetActive(ChampionContent.Warrior, out _msg));
            Assert.Less(_s.LeadershipUsed, used);
            Assert.Less(_s.RecruitPrice(DefaultContent.Rider), price);
            Assert.IsNull(_s.CreateBattle("e_shore").Units.Find(u => u.ChampionId == ChampionContent.Warrior));
            Assert.IsFalse(_s.SetGovernor(ChampionContent.Warrior, out _msg), "уже управляет");

            Assert.IsTrue(_s.SetGovernor(ChampionContent.Archer, out _msg), _msg);
            Assert.AreEqual(price, _s.RecruitPrice(DefaultContent.Rider));
            Assert.IsNotNull(_s.CreateBattle("e_shore").Units.Find(u => u.ChampionId == ChampionContent.Warrior));
            int food = _s.State.Provisions;
            _s.Rest(out _msg);
            Assert.AreEqual(food + _content.Champion(ChampionContent.Archer).GovernorFoodPerDay, _s.State.Provisions);

            Squad hurt = _s.State.Army[0];
            hurt.Wounded = 10;
            int heal = _s.HealCost(hurt);
            Assert.IsTrue(_s.SetGovernor(ChampionContent.Healer, out _msg), _msg);
            Assert.AreEqual(heal / 2, _s.HealCost(hurt));
            hurt.Wounded = 0;

            _s.State.CurrentNodeId = "shore";
            Assert.IsFalse(_s.SetGovernor("", out _msg), "только в стойбище");
            _s.ReturnToSettlement();
            Assert.IsTrue(_s.SetGovernor("", out _msg), _msg);
            Assert.IsNull(_s.Governor);
            Assert.AreEqual(used, _s.LeadershipUsed);
        }

        [Test]
        public void Governor_NeedsRoomAndLeadershipToReturn()
        {
            JoinAll();
            Assert.IsTrue(_s.SetGovernor(ChampionContent.Warrior, out _msg), _msg);
            _s.State.Hero.Leadership = _s.LeadershipUsed;
            Assert.IsFalse(_s.SetGovernor("", out _msg));
            Assert.IsTrue(_s.SetGovernor(ChampionContent.Archer, out _msg), "обмен один на одного: " + _msg);
            _s.State.Hero.Leadership = 2000;
            _s.Settings.MaxChampions = 2;
            Assert.IsFalse(_s.SetGovernor("", out _msg), "оба места заняты");
        }

        [Test]
        public void HeroSlots_AreLimited_GovernorFreesOne()
        {
            _s.Settings.MaxChampions = 2;
            Join(ChampionContent.Warrior);
            Join(ChampionContent.Archer);
            _s.NodeState(_content.Champion(ChampionContent.Healer).NodeId).Cleared = true;
            Assert.IsFalse(_s.RecruitChampion(ChampionContent.Healer, out _msg));
            Assert.IsTrue(_s.SetGovernor(ChampionContent.Warrior, out _msg), _msg);
            Assert.IsTrue(_s.RecruitChampion(ChampionContent.Healer, out _msg), _msg);
        }

        [Test]
        public void LostArmy_WithGovernorAtHome_IsNotTheEnd()
        {
            Join(ChampionContent.Warrior);
            Assert.IsTrue(_s.SetGovernor(ChampionContent.Warrior, out _msg), _msg);
            _s.State.Army.Clear();
            Assert.IsFalse(_s.CanFight);
            Assert.IsFalse(_s.IsDefeat);
            Assert.IsTrue(_s.SetGovernor("", out _msg), _msg);
            Assert.IsTrue(_s.CanFight);
        }
    }
}
