using System;
using System.Collections.Generic;
using Valkyrie.Core.Content;
using Valkyrie.Core.Crafting;
using Valkyrie.Core.Data;

namespace Valkyrie.Core.Campaign
{
    /// <summary>Сундуки: золото себе или войску и шанс найти снаряжение.</summary>
    public partial class GameSession
    {
        public const int ChestWeaponPercent = 20, ChestGearPercent = 10, ChestSuppliesPercent = 35;

        /// <summary>Сколько морали прибавит войску золото из сундука.</summary>
        public static int ShareMorale(int gold) { return Math.Max(4, Math.Min(12, gold / 6)); }

        /// <summary>Открыть сундук. share — раздать золото войску. Возвращает, что в нём было.</summary>
        public string OpenChest(int gold, bool share)
        {
            string text;
            if (share)
            {
                int before = State.Morale;
                ChangeMorale(ShareMorale(gold));
                text = "Золото роздано войску: мораль +" + (State.Morale - before) + ".";
            }
            else
            {
                State.Gold += gold;
                text = "Найдено золото: +" + gold + ".";
            }
            string found = ChestFind();
            if (found != null) text += " " + found;
            Log("Сундук. " + text);
            return text;
        }

        private string ChestFind()
        {
            int roll = State.Random.Range(1, 100);
            if (roll <= ChestWeaponPercent)
            {
                WeaponDef w = Pick(NewWeapons());
                if (w != null)
                {
                    Crafting.Store.Add(w.Id);
                    return "На дне оружие: " + w.Name + ". Оно ждёт в снаряжении.";
                }
            }
            else if (roll <= ChestWeaponPercent + ChestGearPercent)
            {
                GearDef g = Pick(Content.Gear.FindAll(x => x.DropFrom == null && !State.Hero.Gear.Contains(x.Id) && State.BattlesWon >= x.MinBattlesWon));
                if (g != null)
                {
                    State.Hero.Gear.Add(g.Id);
                    return "На дне " + (g.Slot == GearSlot.Armor ? "доспех: " : "оберег: ") + g.Name + ". Наденьте его в снаряжении.";
                }
            }
            else if (roll > ChestWeaponPercent + ChestGearPercent + ChestSuppliesPercent) return null;

            return FindSupplies("Рядом припасы"); // сюда же попадают, когда всё оружие или вещи уже собраны
        }

        private string FindSupplies(string title)
        {
            string item = Pick(new List<string> { ItemContent.Arrow, ItemContent.HealthPotion, ItemContent.ManaPotion, ItemContent.Salve });
            int count = item == ItemContent.Arrow ? 10 : 1;
            AddItem(item, count);
            return title + ": " + Content.Item(item).Name + " +" + count + ".";
        }

        /// <summary>Оружие из мастерской, которого нет ни у кого и которое уже по силам войску.</summary>
        private List<WeaponDef> NewWeapons()
        {
            var list = new List<WeaponDef>();
            foreach (WeaponDef w in Content.Weapons.Values)
                if (w.Tier > 0 && State.BattlesWon >= w.MinBattlesWon && State.Hero.WeaponId != w.Id && !Crafting.Store.Contains(w.Id)
                    && !State.Champions.Exists(ch => ch.WeaponId == w.Id)) list.Add(w);
            return list;
        }

        private T Pick<T>(List<T> list) where T : class { return list.Count == 0 ? null : list[State.Random.Range(0, list.Count - 1)]; }
    }
}
