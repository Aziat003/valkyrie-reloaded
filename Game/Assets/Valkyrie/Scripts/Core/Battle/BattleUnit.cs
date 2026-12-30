using Valkyrie.Core.Data;
using Valkyrie.Core.Hex;

namespace Valkyrie.Core.Battle
{
    public enum BattleSide
    {
        Player,
        Enemy
    }

    /// <summary>Отряд на поле боя.</summary>
    public class BattleUnit
    {
        public int Id;
        public UnitDef Def;
        public BattleSide Side;
        public string DisplayName;   // для ветеранов — имя отряда
        public int SquadUid = -1;    // ссылка на Squad в армии героя (-1 у врагов)
        public string ChampionRank;  // звание героя
        public string ShortLabel;    // подпись на фишке, если отличается от типа юнита
        public string ChampionId;    // ссылка на героя отряда (null у обычных отрядов)
        public bool IsVeteran;

        public int Count;
        public int StartCount;
        public int MaxHealth;        // здоровье одного существа с учётом бонусов
        public int TopHealth;        // здоровье верхнего (раненого) существа
        public int Attack;
        public int Defense;
        public int Speed;
        public HexCoord Position;

        // Состояние в текущем раунде
        public bool HasRetaliated;
        public bool HasWaited;
        public bool IsDefending;
        public bool HasActed;
        public int AttackBuff;
        public int AttackBuffRounds;
        public int DefenseBuff;
        public int DefenseBuffRounds;
        public int RootedRounds;     // не может сойти с места
        public int BlindRounds;      // не может стрелять
        public int AuraAttack;       // от союзника с аурой на соседней клетке, пересчитывает Battle
        public int AuraDefense;

        public System.Collections.Generic.List<HexCoord> WindUpCells; // куда придётся удар с замаха; null — не замахивался
        public bool WindUpSpent;     // только что ударил с замаха: следующий ход обычный

        public int MendingUsed;      // сколько раз уже лечил союзников в этом бою

        public int Kills;            // существ убито этим отрядом
        public int Resurrected;      // поднято «Живой водой» сверх стартового (не больше потерь)

        /// <summary>Вожаков не удержать и не ослепить: иначе один отряд заклинаний обезвредил бы весь бой.</summary>
        public bool ResistsHexes { get { return Def.Has(UnitTags.Boss); } }

        public string ShortName { get { return ShortLabel ?? Def.ShortName; } }
        public bool IsAlive { get { return Count > 0; } }
        public bool IsRanged { get { return Def.IsRanged; } }
        public int Losses { get { return StartCount - Count; } }

        public int TotalHealth
        {
            get { return Count <= 0 ? 0 : (Count - 1) * MaxHealth + TopHealth; }
        }

        public int EffectiveAttack { get { return Attack + AttackBuff + AuraAttack; } }

        public int EffectiveDefense
        {
            get { return AuraDefense + DefenseBuff + (IsDefending ? Defense + System.Math.Max(1, Defense * 3 / 10) : Defense); }
        }

        /// <summary>Нанести урон. Возвращает число погибших существ.</summary>
        public int TakeDamage(int damage)
        {
            if (damage <= 0 || Count <= 0) return 0;
            int before = Count;
            int remaining = TotalHealth - damage;
            if (remaining <= 0)
            {
                Count = 0;
                TopHealth = 0;
            }
            else
            {
                Count = (remaining + MaxHealth - 1) / MaxHealth;
                TopHealth = remaining - (Count - 1) * MaxHealth;
            }
            return before - Count;
        }

        /// <summary>Лечение. Может поднять павших, но не больше стартовой численности. Возвращает число поднятых.</summary>
        public int Heal(int amount)
        {
            if (amount <= 0 || Count <= 0) return 0;
            int before = Count;
            int maxTotal = StartCount * MaxHealth;
            int total = System.Math.Min(maxTotal, TotalHealth + amount);
            Count = (total + MaxHealth - 1) / MaxHealth;
            TopHealth = total - (Count - 1) * MaxHealth;
            return Count - before;
        }

        public override string ToString()
        {
            return DisplayName + " ×" + Count;
        }
    }
}
