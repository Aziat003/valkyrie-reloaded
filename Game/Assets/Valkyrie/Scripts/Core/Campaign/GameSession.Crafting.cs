using System;
using System.Collections.Generic;
using Valkyrie.Core.Content;
using Valkyrie.Core.Crafting;
using Valkyrie.Core.Data;

namespace Valkyrie.Core.Campaign
{
    /// <summary>Материалы, работа стойбища, походы отрядов и мастерская.</summary>
    public partial class GameSession
    {
        /// <summary>Что случилось, пока шли дни: экран показывает и очищает.</summary>
        public readonly List<string> News = new List<string>();

        public CraftingState Crafting { get { return State.Crafting; } }

        // ------------------------------------------------------------------
        // Материалы
        // ------------------------------------------------------------------

        public static string MaterialName(MaterialKind m) { return m == MaterialKind.Wood ? "Дерево" : "Камень"; }

        public void AddMaterial(MaterialKind m, int amount)
        {
            if (m == MaterialKind.Wood) Crafting.Wood += amount; else Crafting.Stone += amount;
        }

        // ------------------------------------------------------------------
        // Ход дней: единственное место, где меняется State.Day
        // ------------------------------------------------------------------

        private void PassDays(int days)
        {
            for (int i = 0; i < days; i++)
            {
                State.Day++;
                InjuriesHeal();
                CampWorks();
                State.Provisions += GovernorFoodPerDay;
                foreach (Squad sq in State.Army)
                    if (sq.IsAway && State.Day >= sq.AwayUntilDay) ReturnFromExpedition(sq);
                MergeSquads(News);
            }
        }

        // ------------------------------------------------------------------
        // Стойбище
        // ------------------------------------------------------------------

        public int CampWorkDaysLeft { get { return Math.Max(0, Settings.Crafting.CampWorkDays - Crafting.WorkDaysUsed); } }

        public bool SetCampWork(CampWork work, out string message)
        {
            if (!InSettlement) { message = "Распорядиться можно только в стойбище."; return false; }
            Crafting.Work = work;
            message = "Стойбище: " + CampWorkName(work).ToLowerInvariant() + ".";
            return true;
        }

        public static string CampWorkName(CampWork work)
        {
            return work == CampWork.Woodcutting ? "Рубят лес" : work == CampWork.Quarry ? "Колют камень" : work == CampWork.Hunting ? "Охотятся" : "Остаются у костров";
        }

        public string CampWorkYield(CampWork work)
        {
            CraftingSettings s = Settings.Crafting;
            return work == CampWork.Woodcutting ? "+" + s.CampWoodPerDay + " дерева в день" : work == CampWork.Quarry ? "+" + s.CampStonePerDay + " камня в день"
                 : work == CampWork.Hunting ? "+" + s.CampFoodPerDay + " провизии в день" : "";
        }

        private void CampWorks()
        {
            if (Crafting.Work == CampWork.None || CampWorkDaysLeft <= 0) return;
            Crafting.WorkDaysUsed++;
            CraftingSettings s = Settings.Crafting;
            if (Crafting.Work == CampWork.Woodcutting) Crafting.Wood += s.CampWoodPerDay;
            else if (Crafting.Work == CampWork.Quarry) Crafting.Stone += s.CampStonePerDay;
            else State.Provisions += s.CampFoodPerDay;
            News.Add("Стойбище: " + CampWorkYield(Crafting.Work).Replace(" в день", "") + ".");
            if (CampWorkDaysLeft == 0) News.Add("Люди вернулись к кострам: до новой победы выходить опасно.");
        }

        // ------------------------------------------------------------------
        // Походы отрядов
        // ------------------------------------------------------------------

        public ExpeditionPlan PlanExpedition(ExpeditionDef e, Squad sq)
        {
            return new ExpeditionPlan
            {
                Yield = Math.Min(e.MaxYield, sq.Count / e.WarriorsPerUnit),
                Provisions = e.Days * (1 + sq.Count / 6)
            };
        }

        public bool CanSendSquad(ExpeditionDef e, Squad sq, out string reason)
        {
            reason = null;
            ExpeditionPlan plan = PlanExpedition(e, sq);
            int others = 0;
            foreach (Squad o in State.Army) if (o != sq && o.IsReady) others++;
            foreach (ChampionState ch in State.MarchingChampions()) if (!ch.IsDown) others++;
            if (!InSettlement) reason = "Посылать отряды можно из стойбища.";
            else if (sq.IsAway) reason = "Отряд уже в походе.";
            else if (plan.Yield <= 0) reason = "Слишком мало воинов.";
            else if (others == 0) reason = "Кто-то должен остаться с вами.";
            else if (State.Provisions < plan.Provisions) reason = "Не хватает провизии: нужно " + plan.Provisions + ".";
            return reason == null;
        }

        public bool SendSquad(ExpeditionDef e, Squad sq, out string message)
        {
            if (!CanSendSquad(e, sq, out message)) return false;
            State.Provisions -= PlanExpedition(e, sq).Provisions;
            sq.AwayUntilDay = State.Day + e.Days;
            sq.AwayTo = e.Id;
            message = SquadName(sq) + ": ушли, вернутся через " + e.Days + " дн.";
            return true;
        }

        private void ReturnFromExpedition(Squad sq)
        {
            ExpeditionDef e = Content.Expeditions.Find(x => x.Id == sq.AwayTo);
            sq.AwayTo = null;
            sq.AwayUntilDay = 0;
            if (e == null) return;
            int yield = PlanExpedition(e, sq).Yield;
            string text = SquadName(sq) + " вернулись: " + MaterialName(e.Material).ToLowerInvariant() + " +" + yield + ".";
            if (e.AmbushPercent > 0 && State.Random.Range(1, 100) <= e.AmbushPercent)
            {
                int hurt = Math.Min(sq.Count - 1, Math.Max(1, sq.Count * e.AmbushWoundedPercent / 100));
                if (hurt > 0)
                {
                    sq.Count -= hurt;
                    sq.Wounded += hurt;
                    text += " По дороге попали в засаду, раненых: " + hurt + ".";
                }
            }
            AddMaterial(e.Material, yield);
            News.Add(text);
            Log(text);
        }

        // ------------------------------------------------------------------
        // Мастерская
        // ------------------------------------------------------------------

        public bool CanCraft(WeaponDef w, out string reason)
        {
            reason = null;
            if (w.Tier == 0) reason = "Походное оружие есть всегда.";
            else if (!InSettlement) reason = "Мастерская в стойбище.";
            else if (State.BattlesWon < w.MinBattlesWon) reason = "Побед нужно " + w.MinBattlesWon + ", сейчас " + State.BattlesWon + ".";
            else if (Crafting.Wood < w.Wood) reason = "Не хватает дерева.";
            else if (Crafting.Stone < w.Stone) reason = "Не хватает камня.";
            else if (State.Gold < w.Gold) reason = "Не хватает золота.";
            return reason == null;
        }

        public bool Craft(string weaponId, out string message)
        {
            WeaponDef w = Content.Weapon(weaponId);
            if (!CanCraft(w, out message)) return false;
            Crafting.Wood -= w.Wood;
            Crafting.Stone -= w.Stone;
            State.Gold -= w.Gold;
            Crafting.Store.Add(weaponId);
            Log("В мастерской сделали: " + w.Name + ".");
            message = "Готово: " + w.Name + ". Отдайте его предводителю или герою отряда.";
            return true;
        }

        // ------------------------------------------------------------------
        // Кто чем вооружён
        // ------------------------------------------------------------------

        /// <summary>Оружие героя. В старых сохранениях поле пустое — это походное копьё.</summary>
        public WeaponDef HeroWeapon
        {
            get
            {
                WeaponDef w;
                return !string.IsNullOrEmpty(State.Hero.WeaponId) && Content.Weapons.TryGetValue(State.Hero.WeaponId, out w) ? w : Content.Weapon(WeaponContent.Spear0);
            }
        }

        /// <summary>Чем герой может вооружиться сейчас: походное и то, что лежит в запасе.</summary>
        public List<WeaponDef> HeroWeaponChoices()
        {
            var list = new List<WeaponDef>();
            foreach (WeaponDef w in Content.Weapons.Values)
                if (w.Tier == 0 || w == HeroWeapon || Crafting.Store.Contains(w.Id)) list.Add(w);
            return list;
        }

        /// <summary>Лучшее из доступного герою, по одному каждого вида.</summary>
        public List<WeaponDef> HeroBestWeapons()
        {
            var best = new List<WeaponDef>();
            foreach (WeaponDef w in HeroWeaponChoices())
            {
                int i = best.FindIndex(x => x.Kind == w.Kind);
                if (i < 0) best.Add(w);
                else if (w.Tier > best[i].Tier) best[i] = w;
            }
            return best;
        }

        public bool EquipHero(string weaponId, out string message)
        {
            WeaponDef w = Content.Weapon(weaponId);
            message = null;
            if (w == HeroWeapon) return true;
            if (w.Tier > 0 && !Crafting.Store.Remove(weaponId)) { message = "Такого оружия в запасе нет."; return false; }
            if (HeroWeapon.Tier > 0) Crafting.Store.Add(HeroWeapon.Id);
            State.Hero.WeaponId = weaponId;
            message = State.Hero.Name + ": " + w.Name + ".";
            return true;
        }

        public WeaponDef ChampionWeapon(ChampionState ch)
        {
            WeaponDef w;
            return !string.IsNullOrEmpty(ch.WeaponId) && Content.Weapons.TryGetValue(ch.WeaponId, out w) ? w : null;
        }

        /// <summary>С чем герой выходит на самом деле: сделанное для него или привычное по званию.</summary>
        public WeaponDef ChampionArms(ChampionState ch)
        {
            WeaponDef own = ChampionWeapon(ch);
            if (own != null) return own;
            WeaponKind kind = HeroContent.ChampionKind(ch.RankId);
            foreach (WeaponDef w in Content.Weapons.Values) if (w.Tier == 0 && w.Kind == kind) return w;
            return WeaponContent.PlainAxe;
        }

        /// <summary>Подходит ли оружие герою при этом звании: на пути седла лук меняют на саблю.</summary>
        public bool WeaponFits(string championId, string rankId, WeaponKind kind)
        {
            if (championId == ChampionContent.Warrior) return kind == WeaponKind.Sword || kind == WeaponKind.Spear || kind == WeaponKind.Axe;
            if (championId == ChampionContent.Healer) return kind == WeaponKind.Staff;
            return kind == (Content.Unit(rankId).IsRanged ? WeaponKind.Bow : WeaponKind.Sword);
        }

        /// <summary>weaponId = null — забрать оружие в запас.</summary>
        public bool EquipChampion(ChampionState ch, string weaponId, out string message)
        {
            message = null;
            if (weaponId != null)
            {
                WeaponDef w = Content.Weapon(weaponId);
                if (!WeaponFits(ch.Id, ch.RankId, w.Kind)) { message = ChampionName(ch) + ": это оружие не по руке."; return false; }
                if (!Crafting.Store.Remove(weaponId)) { message = "Такого оружия в запасе нет."; return false; }
                message = ChampionName(ch) + ": " + w.Name + ".";
            }
            if (ChampionWeapon(ch) != null) Crafting.Store.Add(ch.WeaponId);
            ch.WeaponId = weaponId;
            return true;
        }

        /// <summary>После нового звания прежнее оружие может не подойти: оно возвращается в запас.</summary>
        private void DropUnfitWeapon(ChampionState ch)
        {
            WeaponDef w = ChampionWeapon(ch);
            string ignored;
            if (w != null && !WeaponFits(ch.Id, ch.RankId, w.Kind)) EquipChampion(ch, null, out ignored);
        }
    }
}
