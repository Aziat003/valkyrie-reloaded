using System;
using System.Collections.Generic;

namespace Valkyrie.Core.Crafting
{
    public enum MaterialKind { Wood, Stone }

    /// <summary>Чем заняты люди стойбища. Одно дело за раз.</summary>
    public enum CampWork { None, Woodcutting, Quarry, Hunting }

    /// <summary>Запасы и мастерская. Часть GameState, поэтому только поля и списки.</summary>
    [Serializable]
    public class CraftingState
    {
        public int Wood;
        public int Stone;
        public List<string> Store = new List<string>(); // сделанное, но никому не отданное оружие
        public List<DepositPick> Deposits = new List<DepositPick>(); // опустошённые места добычи
        public CampWork Work = CampWork.None;
        public int WorkDaysUsed;                        // сколько дней люди уже работали после последней победы
    }

    /// <summary>Куда можно послать отряд.</summary>
    public class ExpeditionDef
    {
        public string Id;
        public string Name;
        public string Description;
        public MaterialKind Material;
        public int Days;
        public int WarriorsPerUnit;     // столько воинов приносят одну единицу
        public int MaxYield;
        public int AmbushPercent;       // шанс засады
        public int AmbushWoundedPercent; // какая часть отряда вернётся ранеными
    }

    /// <summary>Чем кончится поход, если послать этот отряд.</summary>
    public struct ExpeditionPlan
    {
        public int Yield;
        public int Provisions;
    }

    [Serializable]
    public class CraftingSettings
    {
        public int DepositYield = 5;          // сколько приносит одно место, найденное героиней
        public int DepositRegrowDays = 5;
        public int CampWoodPerDay = 3;
        public int CampStonePerDay = 2;
        public int CampFoodPerDay = 4;
        /// <summary>Столько дней люди работают вдали от костров между победами: без побед в лес ходить страшно.</summary>
        public int CampWorkDays = 3;
    }
}
