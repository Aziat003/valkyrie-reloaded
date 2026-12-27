using System;
using System.Collections.Generic;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;

namespace Valkyrie.Core.Campaign
{
    /// <summary>Рюкзак, зелья, стрелы и вооружение отрядов. Оружие героев — в GameSession.Crafting.</summary>
    public partial class GameSession
    {
        /// <summary>
        /// Рядом ли юрты. Задаёт открытый мир: на карте региона весь берег — одна точка со стойбищем.
        /// Не задано — хватает того, что армия стоит в точке стойбища.
        /// </summary>
        public Func<bool> CampIsNear;

        public bool AtCamp { get { return InSettlement && (CampIsNear == null || CampIsNear()); } }

        /// <summary>Старые сохранения не знают о рюкзаке: выдаём стрелы, один раз. Дерево и камень из рюкзака уходят в общие запасы.</summary>
        private void PrepareBag()
        {
            foreach (ItemAmount a in State.Bag)
                if (a.Id == ItemContent.OldWood) Crafting.Wood += a.Count;
                else if (a.Id == ItemContent.OldStone) Crafting.Stone += a.Count;
            State.Bag.RemoveAll(a => a.Id == ItemContent.OldWood || a.Id == ItemContent.OldStone);
            if (State.BagReady) return;
            State.BagReady = true;
            AddItem(ItemContent.Arrow, ItemContent.StartingArrows);
        }

        // ------------------------------------------------------------------
        // Рюкзак
        // ------------------------------------------------------------------

        public int ItemCount(string itemId)
        {
            foreach (ItemAmount a in State.Bag) if (a.Id == itemId) return a.Count;
            return 0;
        }

        public void AddItem(string itemId, int count)
        {
            if (count <= 0) return;
            Content.Item(itemId); // неизвестный предмет — ошибка сразу, а не при показе
            foreach (ItemAmount a in State.Bag) if (a.Id == itemId) { a.Count += count; return; }
            State.Bag.Add(new ItemAmount(itemId, count));
        }

        /// <summary>Забрать из рюкзака. Если столько нет, не берёт ничего.</summary>
        public bool TakeItem(string itemId, int count)
        {
            if (count <= 0) return true;
            foreach (ItemAmount a in State.Bag)
            {
                if (a.Id != itemId) continue;
                if (a.Count < count) return false;
                a.Count -= count;
                if (a.Count == 0) State.Bag.Remove(a);
                return true;
            }
            return false;
        }

        /// <summary>Поможет ли зелье прямо сейчас, вне боя.</summary>
        public bool CanUseItem(ItemDef item, out string reason)
        {
            reason = null;
            if (ItemCount(item.Id) <= 0) reason = "Этого нет в рюкзаке.";
            else if (item.HealPercent > 0) reason = "Пьют в личном бою: клавиша E.";
            else if (item.Mana > 0) { if (State.Hero.Mana >= State.Hero.MaxMana) reason = "Мана и так полна."; }
            else if (item.HealsWounded > 0) { if (!State.Army.Exists(s => s.Wounded > 0)) reason = "Раненых нет."; }
            else reason = "Это материал.";
            return reason == null;
        }

        public bool UseItem(string itemId, out string message)
        {
            ItemDef item = Content.Item(itemId);
            if (!CanUseItem(item, out message)) return false;
            TakeItem(itemId, 1);
            if (item.Mana > 0)
            {
                int gain = Math.Min(item.Mana, State.Hero.MaxMana - State.Hero.Mana);
                State.Hero.Mana += gain;
                message = item.Name + ": мана +" + gain + ".";
                return true;
            }
            int left = item.HealsWounded;
            foreach (Squad sq in State.Army)
            {
                int n = Math.Min(left, sq.Wounded);
                sq.Wounded -= n;
                sq.Count += n;
                left -= n;
            }
            message = item.Name + ": вернулись в строй " + (item.HealsWounded - left) + ".";
            return true;
        }

        // ------------------------------------------------------------------
        // Зелья, стрелы, вооружение отрядов
        // ------------------------------------------------------------------

        /// <summary>squad нужен только рецептам для отряда.</summary>
        public bool CanMake(RecipeDef r, Squad squad, out string reason)
        {
            reason = null;
            switch (r.Kind)
            {
                case RecipeKind.SquadAttack:
                case RecipeKind.SquadDefense:
                    if (squad == null) reason = "Выберите отряд";
                    else if (squad.IsAway) reason = "Отряд в походе";
                    else if (r.Kind == RecipeKind.SquadAttack ? squad.HasTips : squad.HasShields) reason = "Уже есть";
                    break;
            }
            if (reason != null) return false;
            if (r.CampOnly && !AtCamp) { reason = "Только в стойбище"; return false; }
            bool enough = Crafting.Wood >= r.Wood && Crafting.Stone >= r.Stone && State.Gold >= r.Gold;
            foreach (ItemAmount a in r.Cost) enough &= ItemCount(a.Id) >= a.Count;
            if (!enough) reason = "Не хватает припасов";
            return enough;
        }

        public bool Make(string recipeId, Squad squad, out string message)
        {
            RecipeDef r = Content.Recipe(recipeId);
            if (!CanMake(r, squad, out message)) return false;
            foreach (ItemAmount a in r.Cost) TakeItem(a.Id, a.Count);
            Crafting.Wood -= r.Wood;
            Crafting.Stone -= r.Stone;
            State.Gold -= r.Gold;
            switch (r.Kind)
            {
                case RecipeKind.SquadAttack:
                case RecipeKind.SquadDefense:
                    if (r.Kind == RecipeKind.SquadAttack) squad.HasTips = true;
                    else squad.HasShields = true;
                    message = SquadName(squad) + ". Новое вооружение: " + r.Name.ToLowerInvariant() + ".";
                    Log(message);
                    break;
                default:
                    if (r.Provisions > 0)
                    {
                        State.Provisions += r.Provisions;
                        message = "Провизия +" + r.Provisions + ".";
                        break;
                    }
                    AddItem(r.ItemId, r.Count);
                    message = "Готово: " + Content.Item(r.ItemId).Name.ToLowerInvariant() + " ×" + r.Count + ".";
                    break;
            }
            return true;
        }
    }
}
