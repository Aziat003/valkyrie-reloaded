using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Game.UI;

namespace Valkyrie.Game.Screens
{
    /// <summary>Вкладка «Рюкзак»: слева припасы и зелья, справа ремесло для себя и для армии.</summary>
    public partial class HeroScreen
    {
        private int _squad; // Uid отряда, который вооружают

        private void DrawBag(GameRoot root, Rect area)
        {
            const float gap = 14;
            var left = new Rect(area.x, area.y, 400, area.height);
            DrawItems(root, left);

            GameSession s = root.Session;
            GameContent c = s.Content;
            float x = left.xMax + gap, width = (area.xMax - x - gap * 2) / 3f;
            string[] titles = { "Зелья и еда", "Для себя", "Для армии" };
            for (int i = 0; i < 3; i++) GUI.Label(new Rect(x + i * (width + gap), area.y, width, 32), titles[i], Ui.Header);
            float top = area.y + 44, height = (area.yMax - top - gap * 3) / 4f;

            string[][] columns = { new[] { ItemContent.BrewMana, ItemContent.BrewSalve, ItemContent.BrewHealth, ItemContent.DryHoneycup }, new[] { ItemContent.MakeArrows } };
            for (int i = 0; i < columns.Length; i++)
                for (int k = 0; k < columns[i].Length; k++)
                    DrawRecipe(root, c.Recipe(columns[i][k]), null, new Rect(x + i * (width + gap), top + k * (height + gap), width, height));

            float ax = x + 2 * (width + gap);
            Squad squad = DrawSquads(root, new Rect(ax, top, width, height * 2 + gap));
            DrawRecipe(root, c.Recipe(ItemContent.Tips), squad, new Rect(ax, top + 2 * (height + gap), width, height));
            DrawRecipe(root, c.Recipe(ItemContent.Shields), squad, new Rect(ax, top + 3 * (height + gap), width, height));

            var stock = new Rect(x + width + gap, top + height + gap, width, 74);
            Ui.Fill(stock, Opaque);
            GUI.Label(new Rect(stock.x + 14, stock.y + 8, stock.width - 28, 28), "Запасы для мастерской", Ui.Label);
            GUI.Label(new Rect(stock.x + 14, stock.y + 38, stock.width - 28, 28), "Дерево " + Ui.Colored(s.Crafting.Wood.ToString(), Color.white) + "     Камень " + Ui.Colored(s.Crafting.Stone.ToString(), Color.white), Ui.Label);
            GUI.Label(new Rect(stock.x, stock.yMax + 12, width, height * 2 - 60),
                "Травы, дерево и камень собирают в открытом мире: подойдите и нажмите E. Травы вырастают снова через " + Valkyrie.Core.World.WorldSession.HerbRegrowDays +
                " дня. За деревом и камнем можно послать и людей: стойбище, «Мастерская и добыча».\n\nЗелья и стрелы делают где угодно, вооружение отрядов только в стойбище. Оружие героев делают в мастерской.", Ui.Small);

            if (root.LastToast == null) return;
            var note = new Rect(x + width + gap, top + 3 * (height + gap), width, height);
            Ui.Fill(note, new Color(0, 0, 0, 0.75f));
            GUI.Label(new Rect(note.x + 12, note.y, note.width - 24, note.height), root.LastToast, Ui.Center);
        }

        private static void DrawItems(GameRoot root, Rect r)
        {
            GameSession s = root.Session;
            Ui.PanelBox(r);
            GUI.Label(new Rect(r.x + 14, r.y + 8, r.width - 28, 32), "В рюкзаке", Ui.Header);
            float y = r.y + 50;
            const float row = 72;
            foreach (ItemDef item in s.Content.Items)
            {
                int n = s.ItemCount(item.Id);
                var box = new Rect(r.x + 10, y, r.width - 20, row - 6);
                Ui.Fill(box, Ui.PanelLight);
                bool potion = item.Mana > 0 || item.HealsWounded > 0;
                float text = box.width - (potion ? 136 : 24);
                GUI.Label(new Rect(box.x + 12, box.y + 4, text, 26), Ui.Colored(item.Name, n > 0 ? Ui.Accent : Ui.Muted) + "  " + Ui.Colored("×" + n, n > 0 ? Color.white : Ui.Muted), Ui.Label);
                GUI.Label(new Rect(box.x + 12, box.y + 30, text, 34), item.Description, Ui.Small);
                string reason, msg;
                if (potion && Ui.Btn(new Rect(box.xMax - 122, box.y + 14, 112, 38), item.Mana > 0 ? "Выпить" : "Лечить", s.CanUseItem(item, out reason)))
                {
                    s.UseItem(item.Id, out msg);
                    root.Toast(msg);
                    root.Save();
                }
                y += row;
            }
        }

        private static void DrawRecipe(GameRoot root, RecipeDef recipe, Squad squad, Rect r)
        {
            GameSession s = root.Session;
            string reason, msg;
            bool can = s.CanMake(recipe, squad, out reason);
            Ui.Fill(r, Opaque);
            GUI.Label(new Rect(r.x + 14, r.y + 8, r.width - 28, 28), Ui.Colored(recipe.Name, Ui.Accent), Ui.Label);
            GUI.Label(new Rect(r.x + 14, r.y + 36, r.width - 28, 40), recipe.Description, Ui.Small);
            var parts = new List<string>();
            foreach (ItemAmount a in recipe.Cost) parts.Add(Need(s.Content.Item(a.Id).Name, s.ItemCount(a.Id), a.Count));
            if (recipe.Wood > 0) parts.Add(Need("Дерево", s.Crafting.Wood, recipe.Wood));
            if (recipe.Stone > 0) parts.Add(Need("Камень", s.Crafting.Stone, recipe.Stone));
            if (recipe.Gold > 0) parts.Add(Need("Золото", s.State.Gold, recipe.Gold));
            GUI.Label(new Rect(r.x + 14, r.y + 78, r.width - 28, 26), string.Join("   ", parts.ToArray()), Ui.Small);
            var bottom = new Rect(r.x + 14, r.yMax - 46, r.width - 28, 36);
            if (!can) { GUI.Label(bottom, Ui.Colored(reason, Ui.Muted), Ui.LabelMiddle); return; }
            if (!Ui.Btn(bottom, recipe.Kind == RecipeKind.Item ? "Сделать" : "Вооружить отряд")) return;
            s.Make(recipe.Id, squad, out msg);
            root.Toast(msg);
            root.Save();
        }

        private static string Need(string name, int have, int need) { return name + " " + Ui.Colored(have + "/" + need, have >= need ? Ui.Good : Ui.Bad); }

        /// <summary>Список отрядов: какой вооружаем. Возвращает выбранный.</summary>
        private Squad DrawSquads(GameRoot root, Rect r)
        {
            GameSession s = root.Session;
            List<Squad> army = s.State.Army;
            if (army.Count == 0) { GUI.Label(r, "Отрядов нет.", Ui.Body); return null; }
            Squad chosen = s.FindSquad(_squad) ?? army[0];
            float h = Mathf.Min(62f, (r.height - (army.Count - 1) * 6) / army.Count);
            bool tight = h < 58f; // семь отрядов: строки ближе друг к другу
            for (int i = 0; i < army.Count; i++)
            {
                Squad sq = army[i];
                var row = new Rect(r.x, r.y + i * (h + 6), r.width, h);
                Ui.Fill(row, Ui.PanelLight);
                if (sq == chosen) Ui.Fill(new Rect(row.x, row.y, 4, row.height), Ui.Accent);
                GUI.Label(new Rect(row.x + 14, row.y + (tight ? 0 : 4), row.width - 20, 26), s.SquadName(sq) + Ui.Colored("  ×" + sq.Count, Ui.Muted), Ui.Label);
                string arms = sq.HasTips && sq.HasShields ? "наконечники, щиты" : sq.HasTips ? "наконечники" : sq.HasShields ? "щиты" : null;
                GUI.Label(new Rect(row.x + 14, row.y + (tight ? 21 : 31), row.width - 20, 24), arms != null ? Ui.Colored(arms, Ui.Good) : "вооружение обычное", Ui.Small);
                if (GUI.Button(row, GUIContent.none, GUIStyle.none)) _squad = sq.Uid;
            }
            return chosen;
        }
    }
}
