using System;
using System.Collections.Generic;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;

namespace Valkyrie.Core.Campaign
{
    /// <summary>Добыча с врагов. Даёт её только первая победа над стаей: вернувшиеся враги трофеев не несут.</summary>
    public partial class GameSession
    {
        public const int RareTrophyPercent = 20, SpecialTrophyPercent = 12, SuppliesTrophyPercent = 30;
        public const int MoreWoundedPercent = 20;

        /// <summary>Надета ли вещь с таким свойством.</summary>
        public static bool Wears(GameContent content, GameState state, GearPower power)
        {
            foreach (GearDef g in content.Gear)
                if (g.Power == power && (g.Id == state.Hero.ArmorId || g.Id == state.Hero.CharmId)) return true;
            return false;
        }

        /// <summary>Что нашли на поле после победы. В главных боях земли редкое выпадает вдвое чаще. null — ничего.</summary>
        private string TakeTrophy(EncounterDef enc, bool mainBattle)
        {
            foreach (GearDef g in Content.Gear)
            {
                if (g.DropFrom == null || State.Hero.Gear.Contains(g.Id)) continue;
                if (!enc.Enemies.Exists(e => Array.IndexOf(g.DropFrom, e.UnitId) >= 0)) continue;
                int chance = (g.Rarity == GearRarity.Special ? SpecialTrophyPercent : RareTrophyPercent) * (mainBattle ? 2 : 1);
                if (State.Random.Range(1, 100) > chance) continue;
                State.Hero.Gear.Add(g.Id);
                return (g.Rarity == GearRarity.Special ? "Особая добыча: " : "Редкая добыча: ") + g.Name + ". " + g.Description;
            }
            return State.Random.Range(1, 100) <= SuppliesTrophyPercent ? FindSupplies("Добыча") : null;
        }

        /// <summary>Откуда берётся вещь, которую нельзя купить.</summary>
        public string WhereFound(GearDef g)
        {
            if (g.DropFrom == null) return "Находят в сундуках";
            var names = new List<string>();
            foreach (string id in g.DropFrom) names.Add(Content.Unit(id).NamePlural.ToLowerInvariant());
            return "Добыча: " + string.Join(", ", names.ToArray());
        }
    }
}
