using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Data;
using Valkyrie.Core.Hex;
using Valkyrie.Game.UI;
using Valkyrie.Game.Views;

namespace Valkyrie.Game.Screens
{
    /// <summary>
    /// Интерфейс боя поверх BattleView. Управление мышью:
    /// клик по синей клетке — идти; по красной — атаковать (стрелки стреляют издалека),
    /// с какой стороны врага стоит курсор, с той клетки отряд и ударит;
    /// выбрано заклинание — клик по цели колдует.
    /// </summary>
    public class BattleScreen
    {
        private const float LogWidth = 400f;
        private const float BottomHeight = 236f;
        private const float OrderHeight = 60f;

        private string _selectedSpell;

        public void Draw(GameRoot root)
        {
            Battle b = root.CurrentBattle;
            BattleView view = root.BattleView;
            if (b == null) { root.GoToMapOrPlace(); return; }

            var field = new Rect(16, OrderHeight + 10, Ui.Width - LogWidth - 40, Ui.Height - OrderHeight - BottomHeight - 20);
            view.ScreenArea = field;

            UpdateHighlights(b, view);
            DrawTurnOrder(b);
            DrawLog(b, new Rect(Ui.Width - LogWidth - 16, OrderHeight + 10, LogWidth, Ui.Height - OrderHeight - 26));
            DrawBottom(root, b, new Rect(16, Ui.Height - BottomHeight, Ui.Width - LogWidth - 40, BottomHeight - 16));
            view.DrawOverlay();
            HandleField(b, view, field);
            DrawHoverInfo(b, view);

            if (b.Outcome != BattleOutcome.InProgress) DrawEnd(root, b);
        }

        // ------------------------------------------------------------------

        private void UpdateHighlights(Battle b, BattleView view)
        {
            view.Reachable.Clear();
            view.Targets.Clear();
            view.FarTargets.Clear();
            if (!b.IsPlayerTurn) return;
            BattleUnit u = b.Active;

            SpellDef spell = SelectedSpell(b);
            if (spell != null)
            {
                foreach (BattleUnit t in b.Units)
                {
                    if (!t.IsAlive) continue;
                    bool enemy = t.Side == BattleSide.Enemy;
                    if ((spell.Target == SpellTarget.Enemy) == enemy) view.Targets.Add(t.Position);
                }
                return;
            }

            foreach (KeyValuePair<HexCoord, int> kv in b.ReachableFor(u))
                if (kv.Key != u.Position) view.Reachable.Add(kv.Key);
            if (b.CanShoot(u))
            {
                foreach (BattleUnit t in b.Alive(BattleSide.Enemy))
                {
                    if (Battle.IsLongShot(u, t)) view.FarTargets.Add(t.Position); else view.Targets.Add(t.Position);
                }
            }
            else
            {
                foreach (MeleeOption o in b.MeleeOptions(u)) view.Targets.Add(b.Get(o.TargetId).Position);
            }
        }

        private SpellDef SelectedSpell(Battle b)
        {
            if (_selectedSpell == null) return null;
            SpellDef sp = b.HeroSpells.Find(x => x.Id == _selectedSpell);
            if (sp == null || !b.CanCast(sp)) { _selectedSpell = null; return null; }
            return sp;
        }

        private void HandleField(Battle b, BattleView view, Rect field)
        {
            Event e = Event.current;
            HexCoord hex;
            bool inField = field.Contains(e.mousePosition);
            view.Hovered = inField && view.HexAtGui(e.mousePosition, out hex) ? (HexCoord?)hex : null;

            view.StrikeFrom = StrikeCell(b, view, e.mousePosition);

            if (e.type == EventType.MouseDown && e.button == 1) { _selectedSpell = null; e.Use(); return; }
            if (e.type != EventType.MouseDown || e.button != 0 || !inField || !view.Hovered.HasValue) return;
            if (!b.IsPlayerTurn) return;
            e.Use();

            HexCoord h = view.Hovered.Value;
            BattleUnit target = b.UnitAt(h);
            BattleUnit u = b.Active;

            SpellDef spell = SelectedSpell(b);
            if (spell != null)
            {
                if (target != null && b.CastSpell(spell.Id, target.Id)) _selectedSpell = null;
                return;
            }

            if (target != null && target.Side == BattleSide.Enemy)
            {
                if (b.CanShoot(u)) { b.Shoot(target.Id); return; }
                if (view.StrikeFrom.HasValue) b.MeleeAttack(target.Id, view.StrikeFrom.Value);
                view.StrikeFrom = null;
                return;
            }
            if (target == null && view.Reachable.Contains(h)) b.MoveTo(h);
        }

        /// <summary>Откуда активный отряд ударит врага под курсором. null, если бить некого, нечем дотянуться или он стреляет.</summary>
        private HexCoord? StrikeCell(Battle b, BattleView view, Vector2 mouse)
        {
            if (!b.IsPlayerTurn || !view.Hovered.HasValue || SelectedSpell(b) != null) return null;
            BattleUnit target = b.UnitAt(view.Hovered.Value);
            if (target == null || target.Side != BattleSide.Enemy || b.CanShoot(b.Active)) return null;
            Vector2 d = view.OffsetInCell(mouse, target.Position);
            HexCoord from;
            return b.TryPickMeleeFrom(b.Active, target, d.x, d.y, out from) ? (HexCoord?)from : null;
        }

        // ------------------------------------------------------------------

        private static void DrawTurnOrder(Battle b)
        {
            Ui.Fill(new Rect(0, 0, Ui.Width, OrderHeight), Ui.Panel);
            GUI.Label(new Rect(16, 0, 160, OrderHeight), "Раунд " + b.Round, Ui.HeaderMiddle);
            float x = 170;
            foreach (BattleUnit u in b.TurnOrder())
            {
                var r = new Rect(x, 8, 120, OrderHeight - 16);
                if (u == b.Active) Ui.Fill(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), Ui.Active);
                Ui.Fill(r, u.Side == BattleSide.Player ? Ui.PlayerColor * 0.8f : Ui.EnemyColor * 0.8f);
                GUI.Label(r, u.ShortName + (u.Def.IsChampion ? " " + u.TotalHealth + " зд" : " ×" + u.Count), Ui.Center);
                x += 126;
                if (x > Ui.Width - 140) break;
            }
        }

        private static void DrawLog(Battle b, Rect r)
        {
            Ui.PanelBox(r);
            GUI.Label(new Rect(r.x + 12, r.y + 6, r.width - 24, 30), "Ход боя", Ui.Header);
            float top = r.y + 44;
            float y = r.yMax - 10;
            for (int i = b.Log.Count - 1; i >= 0; i--)
            {
                float h = Ui.Small.CalcHeight(new GUIContent(b.Log[i]), r.width - 24);
                y -= h + 4;
                if (y < top) break;
                GUI.Label(new Rect(r.x + 12, y, r.width - 24, h), b.Log[i], Ui.Small);
            }
        }

        private void DrawBottom(GameRoot root, Battle b, Rect r)
        {
            Ui.PanelBox(r);
            BattleUnit u = b.Active;
            string who = u == null ? "" :
                (u.Side == BattleSide.Player ? Ui.Colored("Ваш ход: ", Ui.Active) : Ui.Colored("Ход врага: ", Ui.EnemyColor)) +
                CountedName(u) + "   " +
                Ui.Colored("атк " + u.EffectiveAttack + " / защ " + u.EffectiveDefense + " / урон " + u.Def.DamageMin + "–" + u.Def.DamageMax +
                           " / ход " + u.Def.Move + (u.IsRanged ? " / стрелок: дальше " + Battle.LongRange + " клеток урон вдвое меньше" : ""), Ui.Muted);
            GUI.Label(new Rect(r.x + 14, r.y + 8, r.width - 28, 28), who, Ui.Label);
            GUI.Label(new Rect(r.x + 14, r.y + 36, r.width - 28, 24),
                "Мана героя: " + b.HeroMana + "   Мораль: " + b.Morale + (b.MoraleSpeedBonus != 0 ? " (скорость " + (b.MoraleSpeedBonus > 0 ? "+" : "") + b.MoraleSpeedBonus + ")" : "") +
                (b.HeroCastThisRound ? "   Заклинание в этом раунде уже было." : "") +
                (_selectedSpell != null ? Ui.Colored("   Выберите цель (правая кнопка — отмена)", Ui.Accent) : ""), Ui.Small);

            bool my = b.IsPlayerTurn && !root.AutoBattle;
            float x = r.x + 14;
            float y = r.y + 70;
            if (Ui.Btn(new Rect(x, y, 140, 44), "Ждать", my && u != null && !u.HasWaited)) b.Wait();
            x += 150;
            if (Ui.Btn(new Rect(x, y, 140, 44), "Оборона", my)) b.Defend();
            x += 150;
            if (Ui.Btn(new Rect(x, y, 160, 44), root.AutoBattle ? "Автобой: вкл" : "Автобой", b.Outcome == BattleOutcome.InProgress)) root.AutoBattle = !root.AutoBattle;
            x += 170;
            if (Ui.Btn(new Rect(x, y, 160, 44), "Отступить", my && b.AllowRetreat)) b.Retreat();

            float sx = r.x + 14;
            float sy = y + 52;
            SpellDef described = null;
            Vector2 mouse = Event.current.mousePosition;
            foreach (SpellDef sp in b.HeroSpells)
            {
                bool selected = _selectedSpell == sp.Id;
                string label = (selected ? "> " : "") + sp.Name + " (" + sp.ManaCost + " маны)";
                var br = new Rect(sx, sy, 345, 40);
                if (Ui.Btn(br, label, my && b.CanCast(sp))) _selectedSpell = selected ? null : sp.Id;
                if (br.Contains(mouse)) described = sp;
                sx += 355;
            }
            if (described == null) described = SelectedSpell(b);
            string hint = described != null
                ? Ui.Colored(described.Name + ": ", Ui.Accent) + b.SpellDescription(described)
                : b.HeroIsDown ? Ui.Colored("Предводитель ранен в личном бою и в этой битве не колдует.", Ui.Bad)
                : "Наведите мышь на заклинание, чтобы прочитать описание. Герой колдует одно заклинание за раунд, ход отряда при этом не тратится.";
            GUI.Label(new Rect(r.x + 14, sy + 46, r.width - 28, 24), hint, Ui.Small);
        }

        /// <summary>«Копейщики ×20», а для героя со званием: «Варгат, рубака».</summary>
        private static string CountedName(BattleUnit u)
        {
            return u.Def.IsChampion ? u.DisplayName + ", " + u.ChampionRank.ToLowerInvariant() : u.DisplayName + " ×" + u.Count;
        }

        private static void DrawHoverInfo(Battle b, BattleView view)
        {
            if (!view.Hovered.HasValue) return;
            BattleUnit t = b.UnitAt(view.Hovered.Value);
            if (t == null) return;
            string text = CountedName(t) + "\nздоровье " + t.TotalHealth + (t.Def.IsChampion ? " из " + t.MaxHealth : " (" + t.MaxHealth + " на воина)") + "\nатк " + t.EffectiveAttack + " / защ " + t.EffectiveDefense +
                          " / скор " + b.EffectiveSpeed(t);
            BattleUnit a = b.Active;
            if (b.IsPlayerTurn && a != null && t.Side == BattleSide.Enemy)
            {
                bool shot = b.CanShoot(a);
                bool runUp = !shot && view.StrikeFrom.HasValue && b.HasRunUp(a, view.StrikeFrom.Value);
                int est = b.EstimateDamage(a, t, shot);
                if (runUp) est = (int)System.Math.Round(est * Battle.RunUpMultiplier);
                string how = shot ? (Battle.IsLongShot(a, t) ? "выстрел издалека (урон вдвое меньше)" : "выстрел") : (a.IsRanged ? "рукопашная стрелка (урон вдвое меньше)" : runUp ? "удар с разбега" : "удар");
                text += "\n" + Ui.Colored(how + " ≈ " + est + " урона, убьёт ≈ " + System.Math.Min(t.Count, est / System.Math.Max(1, t.MaxHealth)), Ui.Accent);
                if (!shot) text += "\n" + (view.StrikeFrom.HasValue
                    ? "Наведите на другой край врага, чтобы ударить с другой клетки."
                    : Ui.Colored("За этот ход не дойти.", Ui.Muted));
            }
            if (t.Def.IsChampion)
                foreach (string ability in t.Def.AbilityLines()) text += "\n• " + ability;
            Vector2 m = Event.current.mousePosition;
            float height = Mathf.Max(120f, Ui.Small.CalcHeight(new GUIContent(text), 364) + 12);
            var r = new Rect(m.x + 18, Mathf.Min(m.y + 18, Ui.Height - height - 8), 380, height);
            Ui.Fill(r, new Color(0, 0, 0, 0.85f));
            GUI.Label(new Rect(r.x + 8, r.y + 6, r.width - 16, r.height - 12), text, Ui.Small);
        }

        private static void DrawEnd(GameRoot root, Battle b)
        {
            var r = new Rect(Ui.Width / 2 - 300, Ui.Height / 2 - 110, 600, 220);
            Ui.Fill(r, new Color(0, 0, 0, 0.85f));
            string text = b.Outcome == BattleOutcome.PlayerWon ? "Победа!" : b.Outcome == BattleOutcome.PlayerRetreated ? "Армия отступила" : "Поражение";
            GUI.Label(new Rect(r.x, r.y + 20, r.width, 70), text, Ui.Title);
            if (Ui.Btn(new Rect(r.x + 150, r.yMax - 80, 300, 56), "Итоги боя", true, Ui.BigButton)) root.FinishBattle();
        }
    }
}
