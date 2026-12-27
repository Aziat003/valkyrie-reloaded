using System;
using System.Collections.Generic;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;

namespace Valkyrie.Core.Campaign
{
    /// <summary>Развитие и снаряжение предводительницы, журнал, бестиарий, выбор героя, за которого играют.</summary>
    public partial class GameSession
    {
        public const int JournalLimit = 200;

        /// <summary>Старые сохранения не знают о снаряжении: выдаём начальное.</summary>
        private void PrepareHero()
        {
            HeroState h = State.Hero;
            foreach (string id in HeroContent.StartingGear) if (!h.Gear.Contains(id)) h.Gear.Add(id);
            if (!h.Gear.Contains(h.WeaponId ?? "")) h.WeaponId = HeroContent.Spear;
            if (!h.Gear.Contains(h.ArmorId ?? "")) h.ArmorId = HeroContent.TravelArmor;
            if (!string.IsNullOrEmpty(h.CharmId) && !h.Gear.Contains(h.CharmId)) h.CharmId = "";
        }

        // ------------------------------------------------------------------
        // Ветки развития
        // ------------------------------------------------------------------

        /// <summary>Очко развития даётся за каждый уровень после первого.</summary>
        public int PerkPoints { get { return Math.Max(0, State.Hero.Level - 1 - State.Hero.Perks.Count); } }

        public bool HasPerk(string id) { return State.Hero.Perks.Contains(id); }

        public bool AnyPerkAvailable
        {
            get
            {
                string reason;
                foreach (PerkDef p in Content.Perks) if (CanLearnPerk(p, out reason)) return true;
                return false;
            }
        }

        public bool CanLearnPerk(PerkDef perk, out string reason)
        {
            reason = null;
            if (HasPerk(perk.Id)) { reason = "Изучено"; return false; }
            foreach (PerkDef p in Content.Perks)
                if (p.BranchId == perk.BranchId && p.Tier == perk.Tier - 1 && !HasPerk(p.Id)) { reason = "Сначала «" + p.Name + "»"; return false; }
            if (PerkPoints <= 0) { reason = "Нужен новый уровень"; return false; }
            return true;
        }

        public bool LearnPerk(string perkId, out string message)
        {
            PerkDef perk = Content.Perk(perkId);
            if (!CanLearnPerk(perk, out message)) return false;
            HeroState h = State.Hero;
            h.Perks.Add(perk.Id);
            // Эти прибавки живут в состоянии, остальные считаются на лету
            h.Leadership += perk.Leadership;
            h.AttackBonus += perk.ArmyAttack;
            h.DefenseBonus += perk.ArmyDefense;
            h.MaxMana += perk.Mana;
            h.Mana += perk.Mana;
            message = "Новое умение: «" + perk.Name + "».";
            Log(h.Name + ". " + message);
            return true;
        }

        private float PerkSum(Func<PerkDef, float> value)
        {
            float n = 0f;
            foreach (string id in State.Hero.Perks) n += value(Content.Perk(id));
            return n;
        }

        private float GearSum(Func<GearDef, float> value)
        {
            HeroState h = State.Hero;
            float n = value(Content.GearItem(h.ArmorId));
            if (!string.IsNullOrEmpty(h.CharmId)) n += value(Content.GearItem(h.CharmId));
            return n;
        }

        // Сила предводительницы в личном бою. Ими же пользуется экран развития, чтобы числа не разошлись
        public float HeroDuelHealth
        {
            get
            {
                HeroState h = State.Hero;
                return SkirmishSettings.HeroHealth + SkirmishSettings.HeroHealthPerLevel * (h.Level - 1) + SkirmishSettings.HeroHealthPerDefense * h.DefenseBonus
                       + PerkSum(p => p.Health) + GearSum(g => g.Health);
            }
        }

        /// <summary>Урон обычного удара без учёта оружия.</summary>
        public float HeroDuelDamage
        {
            get
            {
                HeroState h = State.Hero;
                return (SkirmishSettings.HeroDamage + SkirmishSettings.HeroDamagePerLevel * (h.Level - 1) + SkirmishSettings.HeroDamagePerAttack * h.AttackBonus)
                       * (1f + SkirmishSettings.MilitaryDamagePercent * State.Settlement.MilitaryPoints / 100f) * (1f + PerkSum(p => p.DamagePercent) / 100f);
            }
        }

        public float HeroDuelWave
        {
            get
            {
                return (SkirmishSettings.WaveDamage + SkirmishSettings.WaveDamagePerLevel * (State.Hero.Level - 1))
                       * (1f + SkirmishSettings.ShamanWavePercent * State.Settlement.ShamanPoints / 100f) * (1f + PerkSum(p => p.WavePercent) / 100f);
            }
        }

        // ------------------------------------------------------------------
        // Снаряжение
        // ------------------------------------------------------------------

        public string EquippedId(GearSlot slot)
        {
            HeroState h = State.Hero;
            return slot == GearSlot.Weapon ? h.WeaponId : slot == GearSlot.Armor ? h.ArmorId : h.CharmId;
        }

        public bool IsEquipped(GearDef g) { return EquippedId(g.Slot) == g.Id; }

        public GearDef HeroWeapon { get { return Content.GearItem(State.Hero.WeaponId); } }

        /// <summary>Оружие предводительницы в том порядке, в каком его переключают цифрами.</summary>
        public List<GearDef> OwnedWeapons()
        {
            var list = new List<GearDef>();
            foreach (GearDef g in Content.Gear)
                if (g.Slot == GearSlot.Weapon && State.Hero.Gear.Contains(g.Id)) list.Add(g);
            return list;
        }

        /// <summary>Надеть вещь. Оберег повторным нажатием снимается.</summary>
        public bool Equip(string gearId, out string message)
        {
            HeroState h = State.Hero;
            GearDef g = Content.GearItem(gearId);
            if (!h.Gear.Contains(gearId)) { message = "Этой вещи у вас нет."; return false; }
            if (IsEquipped(g))
            {
                if (g.Slot != GearSlot.Charm) { message = "Уже надето."; return false; }
                ChangeMaxMana(-g.Mana);
                h.CharmId = "";
                message = g.Name + ": снято.";
                return true;
            }
            string old = EquippedId(g.Slot);
            if (!string.IsNullOrEmpty(old)) ChangeMaxMana(-Content.GearItem(old).Mana);
            if (g.Slot == GearSlot.Weapon) h.WeaponId = g.Id;
            else if (g.Slot == GearSlot.Armor) h.ArmorId = g.Id;
            else h.CharmId = g.Id;
            ChangeMaxMana(g.Mana);
            message = (g.Slot == GearSlot.Weapon ? "В руках: " : "Надето: ") + g.Name + ".";
            return true;
        }

        private void ChangeMaxMana(int delta)
        {
            HeroState h = State.Hero;
            h.MaxMana = Math.Max(0, h.MaxMana + delta);
            h.Mana = Math.Min(h.Mana, h.MaxMana); // оберег даёт место для маны, но не саму ману
        }

        public bool CanBuyGear(GearDef g, out string reason)
        {
            reason = null;
            if (State.Hero.Gear.Contains(g.Id)) reason = "Уже есть";
            else if (State.BattlesWon < g.MinBattlesWon) reason = "Нужно побед: " + g.MinBattlesWon + ", сейчас " + State.BattlesWon;
            else if (!InSettlement) reason = "Продают в стойбище";
            else if (State.Gold < g.Price) reason = "Не хватает золота";
            return reason == null;
        }

        public bool BuyGear(string gearId, out string message)
        {
            GearDef g = Content.GearItem(gearId);
            if (!CanBuyGear(g, out message)) return false;
            State.Gold -= g.Price;
            State.Hero.Gear.Add(g.Id);
            message = "Куплено: " + g.Name + " за " + g.Price + " золота.";
            Log(message);
            return true;
        }

        // ------------------------------------------------------------------
        // Герой, за которого играют: пусто — сама предводительница
        // ------------------------------------------------------------------

        /// <summary>Герой отряда, за которого играют, или null, если это предводительница.</summary>
        public ChampionState ActiveChampion
        {
            get
            {
                if (string.IsNullOrEmpty(State.ActiveChampionId)) return null;
                ChampionState ch = FindChampion(State.ActiveChampionId);
                return ch == null || ch.IsDown ? null : ch;
            }
        }

        public string ActiveName { get { ChampionState ch = ActiveChampion; return ch != null ? ChampionName(ch) : State.Hero.Name; } }

        /// <summary>Играть за другого. Пустой id — за предводительницу.</summary>
        public bool SetActive(string championId, out string message)
        {
            if (!string.IsNullOrEmpty(championId))
            {
                ChampionState ch = FindChampion(championId);
                if (ch == null) { message = "Этого героя нет в отряде."; return false; }
                if (ch.IsDown) { message = ChampionName(ch) + ": нужно лечение в стойбище."; return false; }
            }
            State.ActiveChampionId = championId ?? "";
            message = "Вы играете за: " + ActiveName + ".";
            return true;
        }

        /// <summary>Следующий по кругу герой на ногах.</summary>
        public bool NextActive(out string message)
        {
            var ids = new List<string> { "" };
            foreach (ChampionState ch in State.Champions) if (!ch.IsDown) ids.Add(ch.Id);
            if (ids.Count == 1) { message = "Переключаться не на кого. Героев зовут в стойбище."; return false; }
            int now = ids.IndexOf(ActiveChampion != null ? ActiveChampion.Id : "");
            return SetActive(ids[(now + 1) % ids.Count], out message);
        }

        // ------------------------------------------------------------------
        // Журнал
        // ------------------------------------------------------------------

        public void Log(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            State.Journal.Add(new JournalEntry { Day = State.Day, Text = text });
            if (State.Journal.Count > JournalLimit) State.Journal.RemoveRange(0, State.Journal.Count - JournalLimit);
        }

        // ------------------------------------------------------------------
        // Бестиарий
        // ------------------------------------------------------------------

        public BestiaryEntry FindFoe(string unitId)
        {
            foreach (BestiaryEntry e in State.Bestiary) if (e.UnitId == unitId) return e;
            return null;
        }

        /// <summary>Враг встречен; slain — сколько таких сражено сейчас.</summary>
        public void RecordFoe(string unitId, int slain)
        {
            BestiaryEntry e = FindFoe(unitId);
            if (e == null)
            {
                e = new BestiaryEntry { UnitId = unitId };
                State.Bestiary.Add(e);
                Log("Новая запись в бестиарии: " + Content.Unit(unitId).Name + ".");
            }
            e.Slain += Math.Max(0, slain);
        }

        /// <summary>Записать всех врагов встречи. defeated — они уже побеждены (для старых сохранений).</summary>
        public void RecordEncounter(string encounterId, bool defeated = false)
        {
            foreach (EnemyStackDef s in Content.Encounter(encounterId).Enemies) RecordFoe(s.UnitId, defeated ? s.Count : 0);
        }
    }
}
