using System;

namespace Valkyrie.Core.Data
{
    public enum SpellTarget
    {
        Enemy,
        Ally
    }

    public enum SpellEffect
    {
        Damage,       // урон по отряду врага
        BuffAttack,   // + к атаке союзного отряда на несколько раундов
        Heal,         // восстановление здоровья, может поднять павших в этом бою
        BuffDefense,  // + к защите союзного отряда на несколько раундов
        Root,         // отряд врага не может сойти с места
        Blind,        // отряд врага не может стрелять
        Burst         // урон по отряду врага и половина по его соседям
    }

    [Serializable]
    public class SpellDef
    {
        public string Id;
        public string Name;
        public string Description;
        public SpellTarget Target;
        public SpellEffect Effect;
        public int ManaCost = 5;
        public int Power = 10;        // базовая сила
        public int PowerPerLevel = 3; // прибавка за уровень героя
        public int Duration = 0;      // для баффов, в раундах
    }
}
