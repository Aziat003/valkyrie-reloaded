using System.Collections.Generic;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Core.Hex;

namespace Valkyrie.Core.Battle
{
    /// <summary>Кто и на какой клетке встанет в начале боя: отряд или герой отряда.</summary>
    public class FormationSlot
    {
        public Squad Squad;            // null, если это герой
        public ChampionState Champion; // null, если это отряд
        public UnitDef Def;
        public int Col, Row;

        /// <summary>Место, выбранное игроком: 0 — не выбрано, иначе 1 + номер клетки.</summary>
        public int SavedCell
        {
            get { return Squad != null ? Squad.Cell : Champion.Cell; }
            set { if (Squad != null) Squad.Cell = value; else Champion.Cell = value; }
        }
    }

    /// <summary>
    /// Построение армии перед боем. Игрок расставляет войско заранее, вне боя; кого он не ставил,
    /// встаёт сам: стрелки в задний ряд, остальные перед ними.
    /// </summary>
    public static class FormationPlan
    {
        /// <summary>Сколько первых столбцов поля отдано армии игрока. Препятствия начинаются дальше.</summary>
        public const int Depth = 3;

        public static bool InZone(int col, int row) { return col >= 0 && col < Depth && row >= 0 && row < BattleSetup.Rows; }

        public static int CellId(int col, int row) { return 1 + row * Depth + col; }

        /// <summary>Все, кто сейчас готов к бою, со своими клетками: сначала отряды, потом герои.</summary>
        public static List<FormationSlot> Build(GameContent content, GameState state)
        {
            var slots = new List<FormationSlot>();
            foreach (Squad sq in state.Army)
                if (sq.IsReady) slots.Add(new FormationSlot { Squad = sq, Def = content.Unit(sq.UnitId) });
            foreach (ChampionState ch in state.MarchingChampions())
                if (!ch.IsDown) slots.Add(new FormationSlot { Champion = ch, Def = GameSession.ChampionUnit(content, ch) });

            var taken = new HashSet<int>();
            var unplaced = new List<int>();
            for (int i = 0; i < slots.Count; i++)
            {
                int cell = slots[i].SavedCell - 1;
                if (cell < 0 || cell >= Depth * BattleSetup.Rows || !taken.Add(cell)) { unplaced.Add(i); continue; }
                slots[i].Col = cell % Depth;
                slots[i].Row = cell / Depth;
            }
            List<int> rows = BattleSetup.SpreadRows(slots.Count);
            foreach (int i in unplaced)
            {
                NearestFree(taken, slots[i].Def.IsRanged ? 0 : 1, rows[i], out slots[i].Col, out slots[i].Row);
                taken.Add(CellId(slots[i].Col, slots[i].Row) - 1);
            }
            return slots;
        }

        private static void NearestFree(HashSet<int> taken, int col, int row, out int bestCol, out int bestRow)
        {
            HexCoord want = HexCoord.FromOffset(col, row);
            int best = int.MaxValue;
            bestCol = col;
            bestRow = row;
            for (int r = 0; r < BattleSetup.Rows; r++)
                for (int c = 0; c < Depth; c++)
                {
                    int d = HexCoord.Distance(want, HexCoord.FromOffset(c, r));
                    if (d >= best || taken.Contains(CellId(c, r) - 1)) continue;
                    best = d;
                    bestCol = c;
                    bestRow = r;
                }
        }
    }
}
