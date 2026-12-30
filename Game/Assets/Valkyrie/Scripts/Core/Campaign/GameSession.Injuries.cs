using Valkyrie.Core.Content;
using Valkyrie.Core.Data;

namespace Valkyrie.Core.Campaign
{
    /// <summary>Рана героя отряда. Числа попадают в сохранения, порядок не менять.</summary>
    public enum ChampionInjury
    {
        None,
        Arm,  // бьёт слабее
        Leg,  // ходит на клетку меньше
        Ribs  // меньше здоровья
    }

    /// <summary>
    /// Цена поражения. Упавший в бою герой получает рану на несколько дней: лечение ставит его на ноги,
    /// но рана остаётся, и нужно решить, ждать или выводить его слабым. Разбитому войску помогают добровольцы.
    /// </summary>
    public partial class GameSession
    {
        public const int InjuryDays = 3, InjuryDaysWithHealer = 2;
        public const int ArmDamagePercent = -20, RibsHealthPercent = -20;
        private const int VolunteersPerCleared = 2, VolunteersBelowPerCleared = 6;

        /// <summary>Сколько людей приходит за день отдыха, если войско разбито, а платить нечем. Больше отбитых земель, больше людей.</summary>
        public int Volunteers { get { return Settings.VolunteersPerRest + VolunteersPerCleared * ClearedBattles; } }

        public bool ArmyIsBroken
        {
            get
            {
                return TotalUnits < Settings.VolunteersBelow + VolunteersBelowPerCleared * ClearedBattles
                       && LeadershipFree >= Content.Unit(DefaultContent.Spearman).LeadershipCost * Volunteers;
            }
        }

        public static string InjuryText(ChampionInjury injury)
        {
            switch (injury)
            {
                case ChampionInjury.Arm: return "ранена рука, урон " + ArmDamagePercent + "%";
                case ChampionInjury.Leg: return "ранена нога, ход на клетку короче";
                case ChampionInjury.Ribs: return "сломаны рёбра, здоровье " + RibsHealthPercent + "%";
                default: return null;
            }
        }

        /// <summary>«ранена рука, урон -25%, ещё 3 дн.» или null.</summary>
        public static string InjuryText(ChampionState ch)
        {
            return ch.Injury == ChampionInjury.None ? null : InjuryText(ch.Injury) + ", ещё " + ch.InjuryDaysLeft + " дн.";
        }

        /// <summary>Герой упал: новая рана сменяет прежнюю.</summary>
        private void Injure(ChampionState ch)
        {
            ch.Injury = (ChampionInjury)(1 + (State.Day + ch.Kills) % 3);
            ch.InjuryDaysLeft = HasBuilding(CampBuildings.Healer) ? InjuryDaysWithHealer : InjuryDays;
        }

        private void InjuriesHeal()
        {
            foreach (ChampionState ch in State.Champions)
                if (ch.Injury != ChampionInjury.None && --ch.InjuryDaysLeft <= 0) { ch.Injury = ChampionInjury.None; ch.InjuryDaysLeft = 0; }
        }

        private static void ApplyInjury(UnitDef unit, ChampionInjury injury)
        {
            if (injury == ChampionInjury.Leg && unit.Move > 1) unit.Move--;
            if (injury == ChampionInjury.Ribs) unit.Health += unit.Health * RibsHealthPercent / 100;
            if (injury != ChampionInjury.Arm) return;
            unit.DamageMin = System.Math.Max(1, unit.DamageMin + unit.DamageMin * ArmDamagePercent / 100);
            unit.DamageMax = System.Math.Max(unit.DamageMin, unit.DamageMax + unit.DamageMax * ArmDamagePercent / 100);
        }
    }
}
