using System.Collections.Generic;
using NUnit.Framework;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Core.Skirmish;

namespace Valkyrie.Tests
{
    /// <summary>
    /// Прогон всей кампании «ботом»: проверяет, что срез проходим от старта до финала,
    /// и печатает цифры для балансировки (Window → General → Test Runner, вывод теста).
    /// </summary>
    public class CampaignSimulationTests
    {
        private static readonly string[] Route = { "shore", "camp", "hollow", "camp", "shore", "burnt", "ford", "camp", "hollow", "ford", "wolf", "ford", "ravine", "lair" };

        /// <summary>Герои отряда приходят сами и без платы, поэтому бот берёт их всегда: каждый третий прогон идёт по первой ветке, по второй или по смешанной.</summary>
        [Test]
        public void Bot_WithChampions_CanFinishCampaign_OnMostSeeds()
        {
            RunCampaigns(false);
        }

        /// <summary>То же, но перед каждой битвой предводитель выходит один и перебивает передовой отряд.</summary>
        [Test]
        public void Bot_WithTheLeadersDuels_CanFinishCampaign_OnMostSeeds()
        {
            RunCampaigns(true);
        }

        /// <summary>С постройками легче, но ни один набор не должен решать кампанию за игрока.</summary>
        [Test]
        public void Bot_WithCampBuildings_IsNotWorse_ButStillPaysInBlood()
        {
            GameContent content = DefaultContent.Create();
            string[][] sets = { null, new[] { CampBuildings.Healer, CampBuildings.Circle, CampBuildings.Stable }, new[] { CampBuildings.Drill, CampBuildings.Watch, CampBuildings.Memory } };
            var wins = new int[sets.Length];
            var killed = new int[sets.Length];
            for (int i = 0; i < sets.Length; i++)
            {
                for (uint seed = 1; seed <= 20; seed++)
                {
                    string summary;
                    if (PlayCampaign(content, seed, out summary, false, sets[i])) wins[i]++;
                    killed[i] += int.Parse(summary.Split(new[] { "погибло воинов " }, System.StringSplitOptions.None)[1].Split(',')[0]);
                }
                TestContext.WriteLine((sets[i] == null ? "без построек" : string.Join("+", sets[i])) + ": побед " + wins[i] + "/20, погибло в среднем " + killed[i] / 20);
            }
            for (int i = 1; i < sets.Length; i++)
            {
                Assert.GreaterOrEqual(wins[i], wins[0] - 1);
                Assert.Greater(killed[i], killed[0] / 3, "Набор построек почти убирает потери: игра станет пустой");
            }
        }

        private static void RunCampaigns(bool duels)
        {
            GameContent content = DefaultContent.Create();
            int wins = 0;
            const int runs = 20;
            var lines = new List<string>();
            for (uint seed = 1; seed <= runs; seed++)
            {
                string summary;
                if (PlayCampaign(content, seed, out summary, duels)) wins++;
                lines.Add("seed " + seed + ": " + summary);
            }
            TestContext.WriteLine("Побед бота: " + wins + "/" + runs);
            foreach (string l in lines) TestContext.WriteLine(l);
            Assert.GreaterOrEqual(wins, runs / 2, "Срез слишком сложный для бота: проверьте баланс");
        }

        public static bool PlayCampaign(GameContent content, uint seed, out string summary, bool duels = false, string[] camp = null)
        {
            GameSession s = GameSession.NewGame(content, seed);
            MarkEvent(s, EventTrigger.NewGame, null);
            var packs = new HashSet<string>();
            int battles = 0, killed = 0, retreats = 0;
            for (int guard = 0; guard < 200 && !s.IsVictory && !s.IsDefeat; guard++)
            {
                string next = NextStep(s);
                if (next == null) break;
                if (!s.Travel(next).Success) { summary = "не смог пройти в " + next; return false; }
                MarkEvent(s, EventTrigger.EnterNode, next);
                if (s.InSettlement) { VisitChampions(s); VisitCamp(s); WaitForRecruits(s); BuildCamp(s, camp); }
                PromoteChampions(s, seed);
                if (s.CurrentNodeHasBattle)
                {
                    // Сначала стаи этой земли, как в открытом мире: с них золото и опыт
                    foreach (string pack in DifficultyTests.PacksAround(s.CurrentNode.EncounterId))
                    {
                        if (!packs.Add(pack)) continue;
                        Battle p = Fight(s, pack, duels);
                        AutoPlay(p);
                        battles++;
                        foreach (SquadReport sr in s.FinishBattle(p).Squads) killed += sr.Killed;
                        string node = s.State.CurrentNodeId;
                        s.ReturnToSettlement();
                        Resupply(s, seed);
                        BuildCamp(s, camp);
                        s.State.CurrentNodeId = node;
                    }
                    Battle b = Fight(s, s.CurrentNode.EncounterId, duels);
                    AutoPlay(b);
                    battles++;
                    BattleReport rep = s.FinishBattle(b);
                    foreach (SquadReport sr in rep.Squads) killed += sr.Killed;
                    if (b.Outcome == BattleOutcome.PlayerRetreated) { retreats++; s.ReturnToSettlement(); }
                }
            }
            summary = (s.IsVictory ? "ПОБЕДА" : "поражение") + ", день " + s.State.Day + ", боёв " + battles + ", погибло воинов " + killed
                      + ", уровень " + s.State.Hero.Level + ", воинов " + s.TotalUnits + ", ветеранов пало " + s.State.FallenVeterans.Count
                      + ", мораль " + s.State.Morale + ", золото " + s.State.Gold;
            foreach (ChampionState ch in s.State.Champions)
                summary += ", " + s.ChampionTitle(ch) + " (опыт " + ch.Experience + ", убито " + ch.Kills + (ch.IsDown ? ", пал" : "") + ")";
            return s.IsVictory;
        }

        private static void BuildCamp(GameSession s, string[] camp)
        {
            string msg;
            if (camp != null) foreach (string id in camp) s.Build(id, out msg);
        }

        /// <summary>Полная остановка в стойбище: герои, лечение, отдых, найм.</summary>
        public static void Resupply(GameSession s, uint seed)
        {
            VisitChampions(s);
            VisitCamp(s);
            WaitForRecruits(s);
            PromoteChampions(s, seed);
        }

        private static void WaitForRecruits(GameSession s)
        {
            for (int day = 0; day < 3 && s.LeadershipFree >= 40 && s.State.Gold >= 100; day++) VisitCamp(s);
        }

        private static void VisitChampions(GameSession s)
        {
            string msg;
            foreach (ChampionState ch in s.State.Champions) if (ch.IsDown) s.HealChampion(ch, out msg);
            foreach (ChampionDef def in s.Content.Champions) s.RecruitChampion(def.Id, out msg);
        }

        private static void PromoteChampions(GameSession s, uint seed)
        {
            for (int i = 0; i < s.State.Champions.Count; i++)
            {
                List<ChampionRankDef> options = s.AvailablePromotions(s.State.Champions[i]);
                string msg;
                int branch = seed % 3 == 2 ? i % 2 : (int)(seed % 3);
                if (options.Count > 0) s.PromoteChampion(s.State.Champions[i], options[branch % options.Count].Id, out msg);
            }
        }

        /// <summary>Битва; duel — предводитель до неё вышел один и перебил передовой отряд.</summary>
        public static Battle Fight(GameSession s, string encounter, bool duel)
        {
            if (!duel) return s.CreateBattle(encounter);
            EncounterDef enc = s.Content.Encounter(encounter);
            var first = new SkirmishResult { EncounterId = encounter, Outcome = SkirmishOutcome.Cleared, LossesByStack = s.SkirmishVanguard(enc) };
            Battle b = BattleSetup.Create(s.Content, s.State, enc, s.SpiritBlessingActiveHere, first);
            b.Start();
            return b;
        }

        private static string NextStep(GameSession s)
        {
            // Если слабы — домой; иначе к ближайшей невыигранной цели (BFS по карте)
            int wounded = 0;
            foreach (Squad sq in s.State.Army) wounded += sq.Wounded;
            int strength = s.TotalUnits;
            foreach (ChampionState ch in s.State.Champions) if (!ch.IsDown) strength += 7; // герой занимает лидерство семи копейщиков
            bool weak = (strength < 40 || wounded > 8 || s.State.Provisions < 8) && s.State.Gold >= 60; // без денег в стойбище делать нечего
            if (weak && !s.InSettlement) return PathFirstStep(s, n => n.Id == "camp");
            if (weak && s.InSettlement) return PathFirstStep(s, n => n.Type == NodeType.Battle && !s.NodeState(n.Id).Cleared);
            return PathFirstStep(s, n => (n.Type == NodeType.Battle || n.Type == NodeType.BossLair) && !s.NodeState(n.Id).Cleared
                                         && s.Meets(n.Requirement) && s.NodeState(n.Id).Revealed)
                   ?? PathFirstStep(s, n => n.Id == "camp" && !s.InSettlement);
        }

        private static string PathFirstStep(GameSession s, System.Func<MapNodeDef, bool> goal)
        {
            var prev = new Dictionary<string, string>();
            var q = new Queue<string>();
            q.Enqueue(s.State.CurrentNodeId);
            prev[s.State.CurrentNodeId] = null;
            while (q.Count > 0)
            {
                string cur = q.Dequeue();
                if (cur != s.State.CurrentNodeId && goal(s.Content.Node(cur)))
                {
                    string step = cur;
                    while (prev[step] != s.State.CurrentNodeId) step = prev[step];
                    return step;
                }
                foreach (MapNodeDef n in s.Neighbors(cur))
                {
                    if (prev.ContainsKey(n.Id)) continue;
                    if (!s.Meets(n.Requirement)) continue;
                    prev[n.Id] = cur;
                    q.Enqueue(n.Id);
                }
            }
            return null;
        }

        private static void VisitCamp(GameSession s)
        {
            string msg;
            for (StoryEventDef ev = s.NextEvent(EventTrigger.VisitSettlement, "camp"); ev != null; ev = s.NextEvent(EventTrigger.VisitSettlement, "camp"))
            {
                int pick = 0;
                while (pick < ev.Choices.Count && !s.IsChoiceAvailable(ev.Choices[pick])) pick++;
                if (ev.Choices.Count == 0) s.MarkEventFired(ev); else s.ApplyChoice(ev, pick < ev.Choices.Count ? pick : ev.Choices.Count - 1);
            }
            foreach (Squad sq in s.State.Army.ToArray()) if (sq.Wounded > 0) s.Heal(sq, out msg);
            s.Rest(out msg);
            foreach (string unit in new[] { DefaultContent.Rider, DefaultContent.Archer, DefaultContent.Spearman })
            {
                int n = s.MaxRecruitable(unit);
                if (n > 0) s.Recruit(unit, n, out msg);
            }
            int need = 40 - s.State.Provisions;
            if (need > 0) s.BuyProvisions(System.Math.Min(need, s.State.Gold / s.Settings.ProvisionPrice), out msg);
        }

        private static void MarkEvent(GameSession s, EventTrigger t, string id)
        {
            StoryEventDef ev = s.NextEvent(t, id);
            if (ev == null) return;
            if (ev.Choices.Count == 0) s.MarkEventFired(ev); else s.ApplyChoice(ev, ev.Choices.Count - 1);
        }

        public static void AutoPlay(Battle b)
        {
            int guard = 0;
            while (b.Outcome == BattleOutcome.InProgress && guard++ < 3000)
            {
                if (b.IsPlayerTurn && !b.HeroCastThisRound)
                {
                    SpellDef wrath = b.HeroSpells.Find(sp => sp.Effect == SpellEffect.Damage);
                    BattleUnit target = null;
                    foreach (BattleUnit u in b.Alive(BattleSide.Enemy)) if (target == null || u.TotalHealth > target.TotalHealth) target = u;
                    if (wrath != null && target != null && b.CanCast(wrath)) b.CastSpell(wrath.Id, target.Id);
                    if (b.Outcome != BattleOutcome.InProgress) break;
                }
                BattleAI.TakeTurn(b);
            }
        }
    }
}
