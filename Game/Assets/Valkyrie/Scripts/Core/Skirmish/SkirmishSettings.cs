using System;

namespace Valkyrie.Core.Skirmish
{
    /// <summary>Числа баланса вылазки (личного боя героя перед битвой), собраны в одном месте.</summary>
    [Serializable]
    public class SkirmishSettings
    {
        // Передовой отряд: сколько врагов выходит против героя
        public int VanguardPercent = 30;       // доля армии врага
        public int VanguardMax = 14;
        public int MaxActive = 5;              // столько врагов на поле сразу, остальные подходят на смену
        public int MaxAttackers = 2;           // столько бьют одновременно
        public float ReinforceDelay = 1.6f;

        // Поле
        public float ArenaRadius = 24f;        // выход за край — отход к своим

        // Герой
        public int HeroHealth = 100;
        public int HeroHealthPerLevel = 12;
        public int HeroHealthPerDefense = 6;
        public int HeroDamage = 14;
        public int HeroDamagePerLevel = 2;
        public int HeroDamagePerAttack = 2;
        public int MilitaryDamagePercent = 10; // за каждый пункт военного пути стойбища
        public int ShamanWavePercent = 20;     // за каждый пункт шаманского пути
        public int WaveManaCost = 6;
        public int WaveDamage = 18;
        public int WaveDamagePerLevel = 5;
        public float WaveRadius = 6f;
        public float WaveCooldown = 4f;

        // Герой отряда, если в бой идёт он
        public float ChampionHealthScale = 1.25f;
        public float ChampionDamageScale = 1.4f;
        public int ChampionMana = 12;          // только у тех, кто лечит или зовёт грозу

        // Враги: одно существо из отряда в личном бою
        public float EnemyHealthScale = 6f;
        public float EnemyDamageScale = 4.2f;

        // Стрелы
        public int ArrowsFoundPercent = 50;    // часть выпущенных находят, если поле осталось за героем

        // Итоги
        public int MoraleCleared = 5;
        public int MoraleWithdrawn = -3;
        public int MoraleFallen = -12;
        public int InjuryDays = 3;
        public int FallenEnemyAttackBonus = 2; // враг ободрён: прибавка к атаке в этой битве
        public int FallenKillsPercent = 50;    // часть сражённых враги успевают поднять
    }
}
