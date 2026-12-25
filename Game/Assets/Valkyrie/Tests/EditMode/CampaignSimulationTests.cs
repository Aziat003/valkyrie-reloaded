using System.Collections.Generic;
using NUnit.Framework;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;

namespace Valkyrie.Tests
{
    /// <summary>
    /// Прогон всей кампании «ботом»: проверяет, что срез проходим от старта до финала,
    /// и печатает цифры для балансировки (Window → General → Test Runner, вывод теста).
    /// </summary>
    public class CampaignSimulationTests
    {
        private static readonly string[] Route = { "shore", "camp", "hollow", "camp", "shore", "burnt", "ford", "camp", "hollow", "ford", "wolf", "ford", "ravine", "lair" };

        /// <summary>Та же кампания с героями: каждый третий прогон идёт по первой ветке, по второй или по смешанной.</summary>
        [Test]
        public void Bot_WithChampions_CanFinishCampaign_OnMostSeeds()
        {
            RunCampaigns(true);
        }

        [Test]
        public void Bot_CanFinishCampaign_OnMostSeeds()
        {
            RunCampaigns(false);
        }

        private static void RunCampaigns(bool champions)
        {
            GameContent content = DefaultContent.Create();
            int wins = 0;
            const int runs = 20;
            var lines = new List<string>();
            for (uint seed = 1; seed <= runs; seed++)
            {
                string summary;
                if (PlayCampaign(content, seed, out summary, champions)) wins++;
                lines.Add("seed " + seed + ": " + summary);
            }
            TestContext.WriteLine("Побед бота: " + wins + "/" + runs);
            foreach (string l in lines) TestContext.WriteLine(l);
            Assert.GreaterOrEqual(wins, runs / 2, "Срез слишком сложный для бота: проверьте баланс");
        }

        public static bool PlayCampaign(GameContent content, uint seed, out string summary, bool champions = false)
        {
            GameSession s = GameSession.NewGame(content, seed);
            MarkEvent(s, EventTrigger.NewGame, null);
            int battles = 0, killed = 0, retreats = 0;
            for (int guard = 0; guard < 200 && !s.IsVictory && !s.IsDefeat; guard++)
            {
                string next = NextStep(s);
                if (next == null) break;
                if (!s.Travel(next).Success) { summary = "не смог пройти в " + next; return false; }
                MarkEvent(s, EventTrigger.EnterNode, next);
                if (s.InSettlement) { if (champions) VisitChampions(s); VisitCamp(s); }
                if (champions) PromoteChampions(s, seed);
                if (s.CurrentNodeHasBattle)
                {
                    Battle b = s.CreateBattle(s.CurrentNode.EncounterId);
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

        private static string NextStep(GameSession s)
        {
            // Если слабы — домой; иначе к ближайшей невыигранной цели (BFS по карте)
            int wounded = 0;
            foreach (Squad sq in s.State.Army) wounded += sq.Wounded;
            int strength = s.TotalUnits;
            foreach (ChampionState ch in s.State.Champions) if (!ch.IsDown) strength += 7; // герой занимает лидерство семи копейщиков
            bool weak = strength < 40 || wounded > 8 || s.State.Provisions < 8;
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
