using System.Collections.Generic;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;

namespace Valkyrie.Core.Campaign
{
    /// <summary>Уровни и умения героев отряда: растут весь поход, когда высшее звание уже получено.</summary>
    public partial class GameSession
    {
        /// <summary>Сколько всего опыта нужно герою отряда для этого уровня.</summary>
        public int ChampionXpForLevel(int level) { return Settings.ChampionXpPerLevel * (level - 1) * (level - 1); }

        public int ChampionLevel(ChampionState ch)
        {
            int level = 1;
            while (ch.Experience >= ChampionXpForLevel(level + 1)) level++;
            return level;
        }

        public List<ChampionSkillDef> SkillsOf(string championId) { return Content.ChampionSkills.FindAll(k => k.ChampionId == championId); }

        /// <summary>Очко даёт каждый уровень после первого. Когда изучено всё, очков больше нет.</summary>
        public int SkillPoints(ChampionState ch)
        {
            int left = SkillsOf(ch.Id).Count - ch.Skills.Count, points = ChampionLevel(ch) - 1 - ch.Skills.Count;
            return System.Math.Max(0, System.Math.Min(left, points));
        }

        public bool AnyChampionCanLearn { get { return State.Champions.Exists(ch => SkillPoints(ch) > 0); } }

        public bool CanLearnSkill(ChampionState ch, ChampionSkillDef skill, out string reason)
        {
            reason = null;
            ChampionSkillDef before = Content.ChampionSkills.Find(k => k.ChampionId == skill.ChampionId && k.Branch == skill.Branch && k.Tier == skill.Tier - 1);
            if (skill.ChampionId != ch.Id) reason = "Умение другого героя";
            else if (ch.Skills.Contains(skill.Id)) reason = "Изучено";
            else if (before != null && !ch.Skills.Contains(before.Id)) reason = "Сначала «" + before.Name + "»";
            else if (SkillPoints(ch) <= 0) reason = "Нужен новый уровень";
            return reason == null;
        }

        public bool LearnSkill(ChampionState ch, string skillId, out string message)
        {
            ChampionSkillDef skill = Content.ChampionSkills.Find(k => k.Id == skillId);
            if (skill == null) { message = "Такого умения нет."; return false; }
            if (!CanLearnSkill(ch, skill, out message)) return false;
            ch.Skills.Add(skill.Id);
            message = ChampionName(ch) + ": новое умение «" + skill.Name + "».";
            Log(message);
            return true;
        }

        public UnitDef ChampionUnit(ChampionState ch) { return ChampionUnit(Content, ch); }

        /// <summary>Боевые числа героя: звание и все изученные умения. Оружие прибавляется отдельно.</summary>
        public static UnitDef ChampionUnit(GameContent content, ChampionState ch)
        {
            UnitDef unit = content.Unit(ch.RankId).Copy();
            int damage = 0;
            foreach (ChampionSkillDef k in content.ChampionSkills)
            {
                if (!ch.Skills.Contains(k.Id)) continue;
                damage += k.DamagePercent;
                unit.Health += k.Health;
                unit.Attack += k.Attack;
                unit.Defense += k.Defense;
                unit.Speed += k.Speed;
                unit.Move += k.Move;
                unit.Mending += k.Mending;
                unit.Regeneration += k.Regeneration;
                unit.AuraAttack += k.AuraAttack;
                unit.AuraDefense += k.AuraDefense;
            }
            unit.DamageMin += (unit.DamageMin * damage + 50) / 100;
            unit.DamageMax += (unit.DamageMax * damage + 50) / 100;
            ApplyInjury(unit, ch.Injury);
            return unit;
        }
    }
}
