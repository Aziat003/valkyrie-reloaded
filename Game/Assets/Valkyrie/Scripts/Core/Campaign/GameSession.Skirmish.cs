using System;
using System.Collections.Generic;
using Valkyrie.Core.Crafting;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Core.Skirmish;
using Valkyrie.Core.Util;
using Valkyrie.Core.World;

namespace Valkyrie.Core.Campaign
{
    /// <summary>Вылазка: герой один выходит к врагу до битвы и ослабляет его. Проигрыш наказывается.</summary>
    public partial class GameSession
    {
        /// <summary>Итог вылазки, который ждёт своей битвы. Не сохраняется: битва тоже начинается заново.</summary>
        public SkirmishResult PendingSkirmish { get; private set; }

        public SkirmishSettings SkirmishSettings { get { return Settings.Skirmish; } }

        public bool HeroIsInjured { get { return State.Hero.InjuredUntilDay > State.Day; } }

        public int HeroInjuryDaysLeft { get { return Math.Max(0, State.Hero.InjuredUntilDay - State.Day); } }

        /// <summary>Сколько врагов каждого отряда выйдет навстречу герою. Вожаки и стрелки остаются с войском.</summary>
        public int[] SkirmishVanguard(EncounterDef enc)
        {
            var counts = new int[enc.Enemies.Count];
            int total = 0;
            foreach (EnemyStackDef e in enc.Enemies) if (JoinsVanguard(e)) total += e.Count;
            int want = Math.Min(SkirmishSettings.VanguardMax, (int)Math.Round(total * SkirmishSettings.VanguardPercent / 100.0));
            for (int n = 0; n < want; n++)
            {
                // Следующего берём из отряда, который отстал от своей доли сильнее всех
                int best = -1;
                double bestLag = 0;
                for (int i = 0; i < counts.Length; i++)
                {
                    EnemyStackDef e = enc.Enemies[i];
                    if (!JoinsVanguard(e)) continue;
                    double lag = (n + 1) * e.Count / (double)total - counts[i];
                    if (best < 0 || lag > bestLag) { best = i; bestLag = lag; }
                }
                counts[best]++;
            }
            return counts;
        }

        private bool JoinsVanguard(EnemyStackDef e)
        {
            UnitDef def = Content.Unit(e.UnitId);
            return !def.Has(UnitTags.Boss) && !def.IsRanged;
        }

        public bool CanSkirmish(string encounterId, out string reason)
        {
            reason = null;
            if (!CanFight) { reason = "Некому сражаться: воины ранены или в походе."; return false; }
            ChampionState active = ActiveChampion;
            if (active != null)
            {
                bool others = TotalUnits > 0;
                foreach (ChampionState ch in State.MarchingChampions()) if (ch != active && !ch.IsDown) others = true;
                if (!others) { reason = "Кроме этого героя, войску некого вывести в битву."; return false; } // иначе после падения некому драться
            }
            else if (HeroIsUnarmed) { reason = State.Hero.Name + " без оружия. Отцовское копьё стоит у камней на берегу."; return false; }
            else if (HeroIsInjured) { reason = State.Hero.Name + " ранен. Один выйти сможет через " + HeroInjuryDaysLeft + " дн. Можно сыграть за другого героя."; return false; }
            int n = 0;
            foreach (int c in SkirmishVanguard(Content.Encounter(encounterId))) n += c;
            if (n == 0) { reason = "Навстречу никто не выйдет."; return false; }
            return true;
        }

        /// <summary>Начать вылазку. foeSide — откуда подходят враги (радианы от севера к востоку), move — проходимость.</summary>
        public Skirmish.Skirmish CreateSkirmish(string encounterId, WorldPoint center, float foeSide, MoveRule move)
        {
            string reason;
            if (!CanSkirmish(encounterId, out reason)) throw new InvalidOperationException(reason);
            SkirmishSettings s = SkirmishSettings;
            HeroState h = State.Hero;
            EncounterDef enc = Content.Encounter(encounterId);
            var rng = new GameRandom(State.Random.NextUInt());

            int[] counts = SkirmishVanguard(enc);
            var foes = new List<SkirmishFoe>();
            for (int i = 0; i < counts.Length; i++)
                for (int k = 0; k < counts[i]; k++) foes.Add(MakeFoe(Content.Unit(enc.Enemies[i].UnitId), i));
            for (int i = foes.Count - 1; i > 0; i--)
            {
                int j = rng.Range(0, i);
                SkirmishFoe t = foes[i];
                foes[i] = foes[j];
                foes[j] = t;
            }
            for (int i = 0; i < foes.Count; i++) foes[i].Id = i;

            var sk = new Skirmish.Skirmish(encounterId, s, rng, center, foeSide, move, enc.Enemies.Count, foes);
            ChampionState ch = ActiveChampion;
            if (ch != null) SetChampion(sk, ch);
            else
            {
                sk.HeroMaxHealth = HeroDuelHealth;
                sk.HeroDamage = HeroDuelDamage;
                sk.WaveDamage = HeroDuelWave;
                sk.Mana = h.Mana;
                sk.MaxMana = h.MaxMana;
                sk.Take(HeroWeapon);
                sk.StaminaScale = 1f + PerkSum(p => p.Stamina) + GearSum(g => g.Stamina);
                sk.FinisherScale = 1f + PerkSum(p => p.FinisherPercent) / 100f;
                sk.WaveDiscount = (int)PerkSum(p => p.WaveDiscount);
            }
            sk.HeroHealth = sk.HeroMaxHealth;
            // Стрелы и отвары общие на весь отряд: кто вышел, тот и берёт
            sk.ArrowsLeft = ItemCount(ItemContent.Arrow);
            sk.Potions = ItemCount(ItemContent.HealthPotion);
            sk.PotionHealPercent = Content.Item(ItemContent.HealthPotion).HealPercent;
            RecordEncounter(encounterId);
            return sk;
        }

        /// <summary>Герой отряда бьётся своими силами: здоровье и урон берутся из его звания, мана предводителя не тратится.</summary>
        private void SetChampion(Skirmish.Skirmish sk, ChampionState ch)
        {
            SkirmishSettings s = SkirmishSettings;
            UnitDef def = ChampionUnit(ch);
            sk.ChampionId = ch.Id;
            sk.Take(ChampionArms(ch));
            sk.HeroMaxHealth = def.Health * s.ChampionHealthScale + s.HeroHealthPerDefense * State.Hero.DefenseBonus;
            sk.HeroDamage = ((def.DamageMin + def.DamageMax) / 2f * s.ChampionDamageScale + s.HeroDamagePerAttack * State.Hero.AttackBonus)
                            * (1f + s.MilitaryDamagePercent * State.Settlement.MilitaryPoints / 100f);
            if (sk.Style.Kind != WeaponKind.Staff) return;
            sk.Mana = sk.MaxMana = s.ChampionMana;
            sk.WaveDamage = s.WaveDamage + s.WaveDamagePerLevel * 2 * (def.Level - 1);
        }

        private SkirmishFoe MakeFoe(UnitDef def, int stack)
        {
            SkirmishSettings s = SkirmishSettings;
            bool heavy = def.Move <= 2;
            bool ghost = def.Has(UnitTags.NoRetaliation);
            return new SkirmishFoe
            {
                StackIndex = stack,
                Def = def,
                Health = def.Health * s.EnemyHealthScale,
                MaxHealth = def.Health * s.EnemyHealthScale,
                Damage = (def.DamageMin + def.DamageMax) / 2f * s.EnemyDamageScale * Difficulty.DuelDamage,
                Speed = 1.6f + def.Move * 0.65f,
                Reach = heavy ? 2.6f : 2.1f,
                WindupTime = heavy ? 1f : ghost ? 0.5f : 0.6f,
                RecoverTime = heavy ? 1.3f : 0.8f,
                Flanks = ghost,
                Steady = heavy,
                Girth = heavy || def.Has(UnitTags.Mounted) ? 1.15f : 0.85f // конь и пёс длиннее пешего
            };
        }

        /// <summary>Подвести итог: потери врага уйдут в ближайшую битву, штрафы и награда — сразу.</summary>
        public SkirmishResult FinishSkirmish(Skirmish.Skirmish sk)
        {
            SkirmishSettings s = SkirmishSettings;
            var r = new SkirmishResult
            {
                EncounterId = sk.EncounterId, ChampionId = sk.ChampionId, Outcome = sk.Outcome, Slain = sk.Slain, VanguardSize = sk.VanguardSize,
                LossesByStack = sk.SlainByStack(), ManaLeft = sk.Mana
            };
            ChampionState champion = string.IsNullOrEmpty(sk.ChampionId) ? null : FindChampion(sk.ChampionId);
            string name = champion != null ? ChampionName(champion) : State.Hero.Name;
            bool female = champion != null && Content.Champion(champion.Id).IsFemale;
            if (champion == null) State.Hero.Mana = Math.Min(State.Hero.MaxMana, Math.Max(0, sk.Mana));
            switch (sk.Outcome)
            {
                case SkirmishOutcome.Cleared:
                    ChangeMorale(s.MoraleCleared);
                    r.Messages.Add("Передовой отряд перебит. Воины видели это: мораль +" + s.MoraleCleared + ".");
                    break;
                case SkirmishOutcome.Fallen:
                    KeepPart(r.LossesByStack, s.FallenKillsPercent);
                    ChangeMorale(s.MoraleFallen);
                    if (champion != null)
                    {
                        champion.IsDown = true;
                        Injure(champion);
                        r.Messages.Add(name + ": свои вынесли без сознания. На поле не выйдет, пока не вылечат в стойбище. Рана: " + InjuryText(champion));
                        r.Messages.Add("Мораль " + s.MoraleFallen + ".");
                        break;
                    }
                    State.Hero.InjuredUntilDay = State.Day + s.InjuryDays;
                    r.Messages.Add("Свои вынесли вас без сознания. В этой битве вы не колдуете.");
                    r.Messages.Add("Рана заживёт через " + s.InjuryDays + " дн., до тех пор в одиночку не выйти.");
                    r.Messages.Add("Мораль " + s.MoraleFallen + ". Враг ободрён: +" + s.FallenEnemyAttackBonus + " к атаке в этой битве.");
                    break;
                default:
                    ChangeMorale(s.MoraleWithdrawn);
                    r.Messages.Add(name + (female ? " отошла" : " отошёл") + " к своим, не закончив дела: мораль " + s.MoraleWithdrawn + ".");
                    break;
            }
            int found = sk.Outcome == SkirmishOutcome.Cleared ? sk.ArrowsShot * s.ArrowsFoundPercent / 100 : 0;
            TakeItem(ItemContent.Arrow, Math.Min(ItemCount(ItemContent.Arrow), sk.ArrowsShot));
            AddItem(ItemContent.Arrow, found);
            TakeItem(ItemContent.HealthPotion, Math.Min(ItemCount(ItemContent.HealthPotion), sk.PotionsDrunk));
            if (sk.ArrowsShot > 0) r.Messages.Add("Выпущено стрел: " + sk.ArrowsShot + (found > 0 ? ", найдено " + found : "") + ". Осталось " + ItemCount(ItemContent.Arrow) + ".");
            List<EnemyStackDef> stacks = Content.Encounter(sk.EncounterId).Enemies;
            for (int i = 0; i < r.LossesByStack.Length; i++) if (r.LossesByStack[i] > 0) RecordFoe(stacks[i].UnitId, r.LossesByStack[i]);
            Log(name + " в личном бою: сражено " + r.Slain + " из " + r.VanguardSize + "." + (sk.Outcome == SkirmishOutcome.Fallen ? (female ? " Ранена." : " Ранен.") : ""));
            PendingSkirmish = r;
            return r;
        }

        private static void KeepPart(int[] losses, int percent)
        {
            int total = 0;
            foreach (int x in losses) total += x;
            int excess = total - total * percent / 100;
            for (int i = 0; excess > 0; i = (i + 1) % losses.Length)
            {
                if (losses[i] <= 0) continue;
                losses[i]--;
                excess--;
            }
        }

        private SkirmishResult TakeSkirmish(string encounterId)
        {
            SkirmishResult r = PendingSkirmish;
            PendingSkirmish = null;
            return r != null && r.EncounterId == encounterId ? r : null;
        }
    }
}
