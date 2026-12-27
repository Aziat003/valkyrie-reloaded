using System;
using System.Collections.Generic;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Data;

namespace Valkyrie.Core.Campaign
{
    /// <summary>
    /// Устройство войска: одинаковые воины стоят в одном отряде (ветераны с ветеранами, новобранцы
    /// с новобранцами), расстановка перед боем и герой, оставленный управляющим в стойбище.
    /// </summary>
    public partial class GameSession
    {
        // ------------------------------------------------------------------
        // Объединение отрядов
        // ------------------------------------------------------------------

        /// <summary>В сохранениях прежних версий одинаковые отряды стояли порознь, а число обученных не хранилось.</summary>
        private void PrepareArmy()
        {
            foreach (Squad sq in State.Army)
                if (sq.Trained && sq.TrainedCount <= 0) sq.TrainedCount = sq.Count + sq.Wounded;
            MergeSquads(null);
        }

        /// <summary>Свести одинаковые отряды вместе. Ушедшие в поход присоединятся, когда вернутся.</summary>
        private void MergeSquads(List<string> messages)
        {
            for (int i = 0; i < State.Army.Count; i++)
                for (int k = State.Army.Count - 1; k > i; k--)
                {
                    Squad a = State.Army[i], b = State.Army[k];
                    if (a.UnitId != b.UnitId || a.IsVeteran != b.IsVeteran || a.IsAway || b.IsAway) continue;
                    bool keepFirst = a.Count + a.Wounded >= b.Count + b.Wounded;
                    Squad main = keepFirst ? a : b, other = keepFirst ? b : a;
                    if (messages != null && main.IsVeteran) messages.Add(other.VeteranName + " встали в один строй с ветеранами: " + main.VeteranName + ".");
                    Absorb(main, other);
                    State.Army[i] = main;
                    State.Army.RemoveAt(k);
                }
        }

        private static void Absorb(Squad main, Squad other)
        {
            main.Count += other.Count;
            main.Wounded += other.Wounded;
            main.Kills += other.Kills;
            main.BattlesSurvived = Math.Max(main.BattlesSurvived, other.BattlesSurvived);
            main.HasTips |= other.HasTips; // как и новобранцы, влившиеся в вооружённый отряд
            main.HasShields |= other.HasShields;
            if (main.Cell == 0) main.Cell = other.Cell;
            if (main.IsVeteran)
            {
                main.JoinedVeterans.Add(other.VeteranName);
                main.JoinedVeterans.AddRange(other.JoinedVeterans);
            }
            SetTrained(main, main.TrainedCount + other.TrainedCount);
        }

        /// <summary>Отряд считается обученным, когда обучена хотя бы половина воинов.</summary>
        private static void SetTrained(Squad sq, int trained)
        {
            int total = sq.Count + sq.Wounded;
            sq.TrainedCount = Math.Max(0, Math.Min(total, trained));
            sq.Trained = sq.TrainedCount > 0 && sq.TrainedCount * 2 >= total;
        }

        /// <summary>После потерь обученных остаётся та же доля.</summary>
        private static void KeepTrainedShare(Squad sq, int totalBefore)
        {
            if (sq.TrainedCount <= 0 || totalBefore <= 0) return;
            SetTrained(sq, (sq.TrainedCount * (sq.Count + sq.Wounded) + totalBefore - 1) / totalBefore);
        }

        /// <summary>Сколько воинов уйдёт в наставники: один из ветеранских отрядов, что стоят в этом строю.</summary>
        public int MentorCount(Squad sq)
        {
            int total = sq.Count + sq.Wounded, squads = 1 + sq.JoinedVeterans.Count;
            return Math.Min(total, (total + squads - 1) / squads);
        }

        /// <summary>Кто именно останется наставниками.</summary>
        public string MentorName(Squad sq)
        {
            return sq.JoinedVeterans.Count > 0 ? sq.JoinedVeterans[sq.JoinedVeterans.Count - 1] : sq.VeteranName;
        }

        /// <summary>Убрать наставников из армии. Вместе с ними уходит их доля раненых.</summary>
        private void DetachMentors(Squad sq)
        {
            int total = sq.Count + sq.Wounded, leave = MentorCount(sq);
            if (sq.JoinedVeterans.Count == 0 || leave >= total) { State.Army.Remove(sq); return; }
            int wounded = sq.Wounded * leave / total;
            if (leave - wounded > sq.Count) wounded = leave - sq.Count;
            sq.Wounded -= wounded;
            sq.Count -= leave - wounded;
            sq.JoinedVeterans.RemoveAt(sq.JoinedVeterans.Count - 1);
            KeepTrainedShare(sq, total);
        }

        // ------------------------------------------------------------------
        // Расстановка перед боем
        // ------------------------------------------------------------------

        /// <summary>Кто где встанет в следующем бою.</summary>
        public List<FormationSlot> Formation() { return FormationPlan.Build(Content, State); }

        /// <summary>Поставить отряд или героя на клетку. Занятая клетка — воины меняются местами.</summary>
        public bool PlaceInFormation(FormationSlot who, int col, int row)
        {
            if (!FormationPlan.InZone(col, row)) return false;
            List<FormationSlot> all = Formation();
            FormationSlot mover = all.Find(x => x.Squad == who.Squad && x.Champion == who.Champion);
            if (mover == null) return false;
            FormationSlot other = all.Find(x => x != mover && x.Col == col && x.Row == row);
            if (other != null)
            {
                other.Col = mover.Col;
                other.Row = mover.Row;
            }
            mover.Col = col;
            mover.Row = row;
            // Запоминаем места всех, чтобы остальные не сдвинулись, когда кто-то придёт или уйдёт
            foreach (FormationSlot x in all) x.SavedCell = FormationPlan.CellId(x.Col, x.Row);
            return true;
        }

        /// <summary>Вернуть обычный порядок: стрелки сзади, остальные впереди.</summary>
        public void ResetFormation()
        {
            foreach (Squad sq in State.Army) sq.Cell = 0;
            foreach (ChampionState ch in State.Champions) ch.Cell = 0;
        }

        // ------------------------------------------------------------------
        // Управляющий в стойбище
        // ------------------------------------------------------------------

        /// <summary>Герой, оставленный управляющим, или null.</summary>
        public ChampionState Governor { get { return State.Champions.Find(State.IsGovernor); } }

        private ChampionDef GovernorDef { get { ChampionState g = Governor; return g != null ? Content.Champion(g.Id) : null; } }

        public int GovernorRecruitDiscount { get { ChampionDef g = GovernorDef; return g != null ? g.GovernorRecruitDiscount : 0; } }
        public int GovernorHealDiscount { get { ChampionDef g = GovernorDef; return g != null ? g.GovernorHealDiscount : 0; } }
        public int GovernorFoodPerDay { get { ChampionDef g = GovernorDef; return g != null ? g.GovernorFoodPerDay : 0; } }

        /// <summary>Что даёт герой, если оставить его управляющим.</summary>
        public static string GovernorBenefit(ChampionDef def)
        {
            var parts = new List<string>();
            if (def.GovernorRecruitDiscount > 0) parts.Add("найм дешевле на " + def.GovernorRecruitDiscount + "%");
            if (def.GovernorFoodPerDay > 0) parts.Add("+" + def.GovernorFoodPerDay + " провизии каждый день");
            if (def.GovernorHealDiscount > 0) parts.Add("лечение дешевле на " + def.GovernorHealDiscount + "%");
            return string.Join(", ", parts.ToArray());
        }

        /// <summary>Можно ли назначить героя управляющим. Пустой id — вернуть нынешнего в войско.</summary>
        public bool CanSetGovernor(string championId, out string reason)
        {
            ChampionState now = Governor, next = string.IsNullOrEmpty(championId) ? null : FindChampion(championId);
            reason = null;
            if (!InSettlement) reason = "Управляющего меняют только в стойбище.";
            else if (next == null && !string.IsNullOrEmpty(championId)) reason = "Этого героя нет в войске.";
            else if (now == next) reason = now == null ? "Управляющего и так нет." : "Уже управляет стойбищем.";
            else if (now != null)
            {
                // Прежний управляющий возвращается в войско: нужны место и лидерство
                int free = State.Hero.Leadership - LeadershipUsed + (next != null ? Content.Champion(next.Id).LeadershipCost : 0);
                int need = Content.Champion(now.Id).LeadershipCost;
                int marching = State.MarchingChampions().Count + 1 - (next != null ? 1 : 0);
                if (marching > Settings.MaxChampions) reason = "В войске нет места: героев уже " + Settings.MaxChampions + ".";
                else if (free < need) reason = ChampionName(now) + " не может вернуться: нужно лидерства " + need + ", свободно " + Math.Max(0, free) + ".";
            }
            return reason == null;
        }

        /// <summary>Назначить, сменить или отозвать (пустой id) управляющего.</summary>
        public bool SetGovernor(string championId, out string message)
        {
            if (!CanSetGovernor(championId, out message)) return false;
            ChampionState was = Governor;
            State.Settlement.GovernorId = championId ?? "";
            ChampionState now = Governor;
            if (now != null && State.ActiveChampionId == now.Id) State.ActiveChampionId = "";
            message = now == null ? ChampionName(was) + " снова в войске."
                    : ChampionName(now) + " управляет стойбищем: " + GovernorBenefit(Content.Champion(now.Id)) + "."
                      + (was != null ? " " + ChampionName(was) + " снова в войске." : "");
            Log(message);
            return true;
        }
    }
}
