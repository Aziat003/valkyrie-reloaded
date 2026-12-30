using System.Collections.Generic;

namespace Valkyrie.Core.Data
{
    /// <summary>
    /// Сложность партии. Меняет силу врагов, а не их число и не правила: всё, что прибавлено врагу,
    /// видно в его атаке и защите, когда наводишь на него мышь.
    /// </summary>
    public class DifficultyDef
    {
        public string Name;
        public string Description;
        public int EnemyAttack;           // прибавка к атаке врагов в битве
        public int EnemyDefense;
        public int WoundedPercent;        // прибавка к доле павших, которых можно вылечить
        public float DuelDamage = 1f;     // урон врагов в личном бою
        public bool CanRetryLostBattle = true; // после гибели войска можно вернуться к последней битве

        /// <summary>Порядок не менять: номер лежит в сохранениях, 0 — обычная.</summary>
        public static readonly List<DifficultyDef> All = new List<DifficultyDef>
        {
            new DifficultyDef { Name = "Воин", Description = "Так игра и задумана. Потери настоящие, но путь проходим." },
            new DifficultyDef
            {
                Name = "Путник", Description = "Враги слабее (атака и защита −3), раненых выживает больше. Для тех, кому важнее история.",
                EnemyAttack = -3, EnemyDefense = -3, WoundedPercent = 20, DuelDamage = 0.7f
            },
            new DifficultyDef
            {
                Name = "Хан", Description = "Враги сильнее (атака +3, защита +2), раненых выживает меньше. Погибло войско — партия окончена.",
                EnemyAttack = 3, EnemyDefense = 2, WoundedPercent = -10, DuelDamage = 1.25f, CanRetryLostBattle = false
            }
        };

        /// <summary>В каком порядке показывать: от лёгкой к трудной.</summary>
        public static readonly int[] MenuOrder = { 1, 0, 2 };

        public static DifficultyDef For(int index) { return index >= 0 && index < All.Count ? All[index] : All[0]; }
    }
}
