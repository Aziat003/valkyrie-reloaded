using System;
using System.Collections.Generic;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Data;

namespace Valkyrie.Core.Campaign
{
    /// <summary>Что случилось с героем отряда в бою.</summary>
    public class ChampionReport
    {
        public string Name;
        public int Experience;
        public int Kills;
        public bool Fell;
        public bool CanPromote;
        public int LevelsGained;
    }

    /// <summary>Как звание соотносится с текущим развитием героя.</summary>
    public enum ChampionRankStatus
    {
        Current,   // носит сейчас
        Passed,    // уже пройдено
        Available, // можно получить прямо сейчас
        Locked,    // впереди, не хватает опыта или предыдущего звания
        Closed     // выбрана другая ветка
    }

    /// <summary>Правила героев отряда: приход в армию, опыт, выбор ветки, лечение.</summary>
    public partial class GameSession
    {
        public ChampionState FindChampion(string championId)
        {
            foreach (ChampionState ch in State.Champions) if (ch.Id == championId) return ch;
            return null;
        }

        public string ChampionName(ChampionState ch) { return Content.Champion(ch.Id).Name; }

        /// <summary>Имя и звание: «Варгат, рубака».</summary>
        public string ChampionTitle(ChampionState ch)
        {
            return ChampionName(ch) + ", " + Content.Rank(ch.RankId).Title.ToLowerInvariant();
        }

        /// <summary>Есть ли герой, который может выйти в бой. Управляющий остаётся в стойбище и не считается.</summary>
        public bool HasStandingChampion
        {
            get
            {
                foreach (ChampionState ch in State.MarchingChampions()) if (!ch.IsDown) return true;
                return false;
            }
        }

        public int ChampionLeadershipUsed
        {
            get
            {
                int n = 0;
                foreach (ChampionState ch in State.MarchingChampions()) n += Content.Champion(ch.Id).LeadershipCost;
                return n;
            }
        }

        // ------------------------------------------------------------------
        // Приход в армию
        // ------------------------------------------------------------------

        /// <summary>Герой уже встретился: бой там, где он ждал, выигран.</summary>
        public bool ChampionMet(ChampionDef def) { return FindChampion(def.Id) != null || NodeState(def.NodeId).Cleared; }

        /// <summary>Герой встретился, но в войско ещё не вступил: не хватило лидерства или бой был до появления сцены.</summary>
        public bool ChampionWaits(ChampionDef def) { return FindChampion(def.Id) == null && ChampionMet(def); }

        public bool HasChampionRoom { get { return State.MarchingChampions().Count < Settings.MaxChampions; } }

        public bool CanRecruitChampion(string championId, out string reason)
        {
            ChampionDef def = Content.Champion(championId);
            reason = null;
            if (FindChampion(championId) != null) reason = "Уже в армии.";
            else if (!ChampionMet(def)) reason = "Этот герой ещё не встретился.";
            else if (!InSettlement) reason = "Ждёт в стойбище.";
            else if (!HasChampionRoom) reason = "Героев в войске уже " + Settings.MaxChampions + ". Оставьте кого-то управляющим.";
            else if (LeadershipFree < def.LeadershipCost) reason = "Не хватает лидерства: нужно " + def.LeadershipCost + ", свободно " + LeadershipFree + ".";
            return reason == null;
        }

        public bool RecruitChampion(string championId, out string message)
        {
            if (!CanRecruitChampion(championId, out message)) return false;
            message = AddChampion(Content.Champion(championId));
            return true;
        }

        /// <summary>Вступление по сюжету, прямо на месте встречи. Если лидерства мало, герой ждёт у костров.</summary>
        private string JoinChampion(string championId)
        {
            ChampionDef def = Content.Champion(championId);
            if (FindChampion(championId) != null) return def.Name + " уже в войске.";
            if (!HasChampionRoom) return def.Name + " ждёт в стойбище: в войске нет места для ещё одного героя.";
            if (LeadershipFree < def.LeadershipCost) return def.Name + " ждёт в стойбище: сейчас не хватает лидерства.";
            return AddChampion(def);
        }

        private string AddChampion(ChampionDef def)
        {
            State.Champions.Add(new ChampionState { Id = def.Id, RankId = def.RootRankId });
            string message = def.Name + " теперь в войске.";
            Log(message);
            return message;
        }

        // ------------------------------------------------------------------
        // Развитие
        // ------------------------------------------------------------------

        /// <summary>Звания, которые герой может получить прямо сейчас.</summary>
        public List<ChampionRankDef> AvailablePromotions(ChampionState ch)
        {
            var list = new List<ChampionRankDef>();
            foreach (string id in Content.Rank(ch.RankId).Next)
            {
                ChampionRankDef rank = Content.Rank(id);
                if (ch.Experience >= rank.ExperienceRequired) list.Add(rank);
            }
            return list;
        }

        /// <summary>Состояние звания в дереве героя. ch = null, если героя ещё нет в армии.</summary>
        public ChampionRankStatus RankStatus(ChampionDef def, ChampionState ch, string rankId)
        {
            string current = ch != null ? ch.RankId : def.RootRankId;
            if (rankId == current) return ChampionRankStatus.Current;
            if (LeadsTo(rankId, current)) return ChampionRankStatus.Passed;
            if (!LeadsTo(current, rankId)) return ChampionRankStatus.Closed;
            if (ch != null && AvailablePromotions(ch).Exists(r => r.Id == rankId)) return ChampionRankStatus.Available;
            return ChampionRankStatus.Locked;
        }

        private bool LeadsTo(string from, string to)
        {
            foreach (string next in Content.Rank(from).Next)
                if (next == to || LeadsTo(next, to)) return true;
            return false;
        }

        public bool AnyChampionCanPromote
        {
            get
            {
                foreach (ChampionState ch in State.Champions) if (AvailablePromotions(ch).Count > 0) return true;
                return false;
            }
        }

        /// <summary>Получить звание. Выбор навсегда: соседняя ветка для этого героя закрывается.</summary>
        public bool PromoteChampion(ChampionState ch, string rankId, out string message)
        {
            foreach (ChampionRankDef rank in AvailablePromotions(ch))
            {
                if (rank.Id != rankId) continue;
                ch.RankId = rankId;
                DropUnfitWeapon(ch);
                message = ChampionName(ch) + ": новое звание «" + rank.Title + "».";
                Log(message);
                return true;
            }
            message = "Это звание сейчас недоступно.";
            return false;
        }

        // ------------------------------------------------------------------
        // Лечение и итоги боя
        // ------------------------------------------------------------------

        public int ChampionHealCost(ChampionState ch)
        {
            return WithHealDiscount(Settings.ChampionHealCostPerRank * Content.Unit(ch.RankId).Level);
        }

        public bool HealChampion(ChampionState ch, out string message)
        {
            if (!InSettlement) { message = "Лечить можно только в стойбище."; return false; }
            if (!ch.IsDown) { message = "Лечение не требуется."; return false; }
            int cost = ChampionHealCost(ch);
            if (State.Gold < cost) { message = "Не хватает золота на лечение."; return false; }
            State.Gold -= cost;
            ch.IsDown = false;
            message = ChampionName(ch) + (State.IsGovernor(ch) ? ": снова на ногах." : " снова в строю.") + (ch.Injury != ChampionInjury.None ? " Рана ещё болит: " + InjuryText(ch) : "");
            return true;
        }

        /// <summary>
        /// Итоги боя для героя. Павший герой не погибает, а выбывает до лечения и получает половину опыта.
        /// </summary>
        private void FinishChampion(BattleUnit unit, bool won, int battleExperience, BattleReport report)
        {
            ChampionState ch = FindChampion(unit.ChampionId);
            if (ch == null) return;
            var cr = new ChampionReport { Kills = unit.Kills, Fell = !unit.IsAlive };
            ch.Kills += unit.Kills;
            ch.IsDown = cr.Fell;
            if (cr.Fell)
            {
                Injure(ch);
                report.Messages.Add(ChampionName(ch) + ": " + InjuryText(ch) + " Рана пройдёт сама, лечение только ставит на ноги.");
            }
            if (won)
            {
                cr.Experience = cr.Fell ? battleExperience / 2 : battleExperience;
                int level = ChampionLevel(ch);
                ch.Experience += cr.Experience;
                cr.LevelsGained = ChampionLevel(ch) - level;
            }
            cr.Name = ChampionTitle(ch);
            cr.CanPromote = AvailablePromotions(ch).Count > 0;
            report.Champions.Add(cr);
        }
    }
}
