using System;
using System.Collections.Generic;
using Valkyrie.Core.Crafting;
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

        /// <summary>Сколько врагов каждого отряда выйдет навстречу герою. Вожаки в поединок не идут.</summary>
        public int[] SkirmishVanguard(EncounterDef enc)
        {
            var counts = new int[enc.Enemies.Count];
            int total = 0;
            foreach (EnemyStackDef e in enc.Enemies) if (!Content.Unit(e.UnitId).Has(UnitTags.Boss)) total += e.Count;
            int want = Math.Min(SkirmishSettings.VanguardMax, (int)Math.Round(total * SkirmishSettings.VanguardPercent / 100.0));
            for (int n = 0; n < want; n++)
            {
                // Следующего берём из отряда, который отстал от своей доли сильнее всех
                int best = -1;
                double bestLag = 0;
                for (int i = 0; i < counts.Length; i++)
                {
                    EnemyStackDef e = enc.Enemies[i];
                    if (Content.Unit(e.UnitId).Has(UnitTags.Boss)) continue;
                    double lag = (n + 1) * e.Count / (double)total - counts[i];
                    if (best < 0 || lag > bestLag) { best = i; bestLag = lag; }
                }
                counts[best]++;
            }
            return counts;
        }

        public bool CanSkirmish(string encounterId, out string reason)
        {
            reason = null;
            if (!CanFight) { reason = "Некому сражаться: воины ранены или в походе."; return false; }
            if (HeroIsInjured) { reason = State.Hero.Name + " ранена. Одна выйти сможет через " + HeroInjuryDaysLeft + " дн."; return false; }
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
            sk.HeroMaxHealth = s.HeroHealth + s.HeroHealthPerLevel * (h.Level - 1) + s.HeroHealthPerDefense * h.DefenseBonus;
            sk.HeroHealth = sk.HeroMaxHealth;
            sk.HeroDamage = (s.HeroDamage + s.HeroDamagePerLevel * (h.Level - 1) + s.HeroDamagePerAttack * h.AttackBonus)
                            * (1f + s.MilitaryDamagePercent * State.Settlement.MilitaryPoints / 100f);
            sk.WaveDamage = (s.WaveDamage + s.WaveDamagePerLevel * (h.Level - 1)) * (1f + s.ShamanWavePercent * State.Settlement.ShamanPoints / 100f);
            WeaponDef weapon = HeroWeapon;
            sk.Style = WeaponStyle.For(weapon.Kind);
            sk.HeroDamage *= sk.Style.DamageScale * (1f + weapon.DamagePercent / 100f);
            sk.WaveDamage *= sk.Style.WaveScale * (1f + weapon.DamagePercent / 200f); // волну оружие усиливает вполовину
            sk.Mana = h.Mana;
            return sk;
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
                Damage = (def.DamageMin + def.DamageMax) / 2f * s.EnemyDamageScale,
                Speed = 1.6f + def.Move * 0.65f,
                Reach = heavy ? 2.6f : 2.1f,
                WindupTime = heavy ? 1f : ghost ? 0.5f : 0.6f,
                RecoverTime = heavy ? 1.3f : 0.8f,
                Flanks = ghost,
                Steady = heavy
            };
        }

        /// <summary>Подвести итог: потери врага уйдут в ближайшую битву, штрафы и награда — сразу.</summary>
        public SkirmishResult FinishSkirmish(Skirmish.Skirmish sk)
        {
            SkirmishSettings s = SkirmishSettings;
            var r = new SkirmishResult
            {
                EncounterId = sk.EncounterId, Outcome = sk.Outcome, Slain = sk.Slain, VanguardSize = sk.VanguardSize,
                LossesByStack = sk.SlainByStack(), ManaLeft = sk.Mana
            };
            State.Hero.Mana = Math.Min(State.Hero.MaxMana, Math.Max(0, sk.Mana));
            switch (sk.Outcome)
            {
                case SkirmishOutcome.Cleared:
                    ChangeMorale(s.MoraleCleared);
                    r.Messages.Add("Передовой отряд перебит. Воины видели это: мораль +" + s.MoraleCleared + ".");
                    break;
                case SkirmishOutcome.Fallen:
                    KeepPart(r.LossesByStack, s.FallenKillsPercent);
                    ChangeMorale(s.MoraleFallen);
                    State.Hero.InjuredUntilDay = State.Day + s.InjuryDays;
                    r.Messages.Add("Свои вынесли героиню без сознания. В этой битве она не колдует.");
                    r.Messages.Add("Рана заживёт через " + s.InjuryDays + " дн., до тех пор одна она не выйдет.");
                    r.Messages.Add("Мораль " + s.MoraleFallen + ". Враг ободрён: +" + s.FallenEnemyAttackBonus + " к атаке в этой битве.");
                    break;
                default:
                    ChangeMorale(s.MoraleWithdrawn);
                    r.Messages.Add("Героиня отошла к своим, не закончив дела: мораль " + s.MoraleWithdrawn + ".");
                    break;
            }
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
