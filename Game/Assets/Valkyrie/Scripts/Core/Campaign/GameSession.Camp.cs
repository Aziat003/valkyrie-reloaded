using System.Collections.Generic;

namespace Valkyrie.Core.Campaign
{
    /// <summary>Постройки стойбища: три места, на каждом одна из двух.</summary>
    public partial class GameSession
    {
        public bool HasBuilding(string id) { return State.Settlement.Buildings.Contains(id); }

        /// <summary>Что стоит на этом месте, или null.</summary>
        public CampBuildingDef BuildingAt(int site) { return CampBuildings.All.Find(b => b.Site == site && HasBuilding(b.Id)); }

        /// <summary>Есть ли свободное место, за которое люди уже готовы взяться.</summary>
        public bool CanBuildSomething
        {
            get
            {
                for (int i = 0; i < CampBuildings.NeedCleared.Length; i++)
                    if (ClearedBattles >= CampBuildings.NeedCleared[i] && BuildingAt(i) == null) return true;
                return false;
            }
        }

        public bool CanBuild(CampBuildingDef b, out string reason)
        {
            reason = null;
            CampBuildingDef now = BuildingAt(b.Site);
            if (now == b) reason = "Уже стоит.";
            else if (now != null) reason = "Место занято: " + now.Name + ".";
            else if (ClearedBattles < CampBuildings.NeedCleared[b.Site]) reason = "Отбито земель: " + ClearedBattles + " из " + CampBuildings.NeedCleared[b.Site] + ".";
            else if (!InSettlement) reason = "Строят только в стойбище.";
            return reason == null;
        }

        public bool Build(string id, out string message)
        {
            CampBuildingDef b = CampBuildings.Find(id);
            if (b == null) { message = "Такой постройки нет."; return false; }
            if (!CanBuild(b, out message)) return false;
            State.Settlement.Buildings.Add(b.Id);
            message = "Построено: " + b.Name + ". " + b.Rule;
            Log(message);
            return true;
        }

        /// <summary>Дом лекарей: половина раненых возвращается сразу. Отряд без единого здорового тоже встаёт.</summary>
        private void HealersAtWork(List<string> messages)
        {
            if (!HasBuilding(CampBuildings.Healer)) return;
            int back = 0;
            foreach (Squad sq in State.Army)
            {
                if (sq.IsAway || sq.Wounded <= 0) continue;
                int up = (sq.Wounded + 1) / 2;
                sq.Wounded -= up;
                sq.Count += up;
                back += up;
            }
            if (back > 0) messages.Add("Лекари подняли раненых: " + back + ".");
        }
    }
}
