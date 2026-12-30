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
    /// выбрано заклинание — клик по цели колдует. Клавиши: 1–7 заклинания, W ждать, D оборона, Esc отмена.
    /// </summary>
    public class BattleScreen
    {
        private const float LogWidth = 400f;
        private const float BottomHeight = 256f;
        private const float TipHeight = 128f;
        private const float ThreatReadTime = 1.2f; // столько игрок смотрит на жёлтые клетки, чтобы подсказка о них погасла
        private const float OrderHeight = 60f;

        private bool _finish;             // нажали «До конца»: битву заканчиваем после отрисовки кадра
        private string _selectedSpell;
        private GUIStyle _spellButton;
        private List<BattleUnit> _order = new List<BattleUnit>(); // очередь на экране: меняется, когда показ догнал правила
        private int _round, _logShown;
        private float _threatShown;
        private int _threatUnit = -1, _threatEvents;

        public void Draw(GameRoot root)
        {
            Battle b = root.CurrentBattle;
            BattleView view = root.BattleView;
            if (b == null) { root.GoToMapOrPlace(); return; }

            var field = new Rect(16, OrderHeight + 10, Ui.Width - LogWidth - 40, Ui.Height - OrderHeight - BottomHeight - 20);
            view.ScreenArea = field;
            if (b.IsPlayerTurn && !view.Busy && !root.AutoBattle) ReadHotkeys(b);

            UpdateHighlights(b, view);
            if (!view.Busy || _order.Count == 0 || !b.Units.Contains(_order[0]))
            {
                _order = b.TurnOrder();
                _round = b.Round;
                _logShown = b.Log.Count;
            }
            DrawTurnOrder(view);
            var side = new Rect(Ui.Width - LogWidth - 16, OrderHeight + 10, LogWidth, Ui.Height - OrderHeight - 26);
            if (root.Tip != null)
            {
                DrawTip(root, new Rect(side.x, side.y, side.width, TipHeight));
                side.yMin += TipHeight + 10;
            }
            DrawLog(b, side);
            DrawBottom(root, b, new Rect(16, Ui.Height - BottomHeight, Ui.Width - LogWidth - 40, BottomHeight - 16));
            view.DrawOverlay();
            DrawGoal(b, field);
            HandleField(root, b, view, field);
            UpdateThreat(root, b, view);
            DrawHoverInfo(b, view, SelectedSpell(b));

            if (b.Outcome != BattleOutcome.InProgress && !view.Busy) DrawEnd(root, b, field.center);
            if (_finish) { _finish = false; root.FinishQuickly(); }
        }

        // ------------------------------------------------------------------

        private void UpdateHighlights(Battle b, BattleView view)
        {
            view.Reachable.Clear();
            view.Targets.Clear();
            view.FarTargets.Clear();
            if (!b.IsPlayerTurn || view.Busy) return;
            BattleUnit u = b.Active;

            SpellDef spell = SelectedSpell(b);
            if (spell != null)
            {
                foreach (BattleUnit t in b.Units)
                {
                    if (!t.IsAlive) continue;
                    bool enemy = t.Side == BattleSide.Enemy;
                    if ((spell.Target == SpellTarget.Enemy) == enemy && Battle.SpellWorksOn(spell, t)) view.Targets.Add(t.Position);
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

        private void ReadHotkeys(Battle b)
        {
            Event e = Event.current;
            if (e.type != EventType.KeyDown) return;
            int spell = e.keyCode >= KeyCode.Alpha1 && e.keyCode <= KeyCode.Alpha7 ? e.keyCode - KeyCode.Alpha1 : -1;
            if (spell >= 0 && spell < b.HeroSpells.Count)
            {
                SpellDef sp = b.HeroSpells[spell];
                if (b.CanCast(sp)) _selectedSpell = _selectedSpell == sp.Id ? null : sp.Id;
            }
            else if (e.keyCode == KeyCode.W) b.Wait();
            else if (e.keyCode == KeyCode.D) b.Defend();
            else if (e.keyCode == KeyCode.Escape) _selectedSpell = null;
            else return;
            e.Use();
        }

        /// <summary>Жёлтые клетки: докуда достанет враг под курсором.</summary>
        private void UpdateThreat(GameRoot root, Battle b, BattleView view)
        {
            BattleUnit t = view.Hovered.HasValue && !view.Busy ? b.UnitAt(view.Hovered.Value) : null;
            if (t == null || t.Side != BattleSide.Enemy)
            {
                view.Threat.Clear();
                _threatUnit = -1;
                _threatShown = 0f;
                return;
            }
            if (_threatUnit != t.Id || _threatEvents != b.Events.Count)
            {
                _threatUnit = t.Id;
                _threatEvents = b.Events.Count;
                view.Threat = b.ThreatCells(t);
            }
            if (Event.current.type != EventType.Repaint) return;
            _threatShown += Time.unscaledDeltaTime;
            if (_threatShown > ThreatReadTime) root.ThreatShown();
        }

        /// <summary>Чего добиваться в этой битве, если мало просто перебить всех.</summary>
        private static void DrawGoal(Battle b, Rect field)
        {
            string text;
            if (b.Goal == BattleGoal.SlayLeader)
            {
                BattleUnit leader = b.Get(b.LeaderUnitId);
                text = "Сразите вожака: " + (leader != null ? leader.DisplayName : "") + ". Остальные разбегутся";
            }
            else if (b.Goal == BattleGoal.Hold) text = "Продержитесь. Осталось раундов: " + b.GoalRoundsLeft;
            else if (b.Goal != BattleGoal.Captives) return;
            else if (b.CaptivesFreed) text = "Пленные свободны. Добейте врагов";
            else if (b.CaptivesAt.HasValue) text = "Встаньте рядом с пленными. Осталось раундов: " + b.GoalRoundsLeft;
            else text = "Пленных увели. Добейте врагов";
            float w = Ui.Center.CalcSize(new GUIContent(text)).x + 32f;
            var r = new Rect(field.center.x - w / 2f, field.y + 4, w, 30);
            Ui.Fill(r, new Color(0.02f, 0.02f, 0.03f, 0.8f));
            GUI.Label(r, Ui.Colored(text, Ui.Accent), Ui.Center);
        }

        private static void DrawTip(GameRoot root, Rect r)
        {
            Ui.PanelBox(r);
            Ui.Fill(new Rect(r.x, r.y, 4, r.height), Ui.Accent);
            GUI.Label(new Rect(r.x + 16, r.y + 8, r.width - 28, 72), root.Tip.Text, Ui.Body);
            if (Ui.Btn(new Rect(r.xMax - 142, r.yMax - 44, 130, 36), "Понятно")) root.DismissTip();
        }

        private void HandleField(GameRoot root, Battle b, BattleView view, Rect field)
        {
            Event e = Event.current;
            HexCoord hex;
            bool inField = field.Contains(e.mousePosition);
            view.Hovered = view.HoverOverride ?? (inField && view.HexAtGui(e.mousePosition, out hex) ? (HexCoord?)hex : null);

            view.StrikeFrom = view.Busy ? null : StrikeCell(b, view, e.mousePosition);

            if (e.type == EventType.MouseDown && e.button == 1) { _selectedSpell = null; e.Use(); return; }
            if (e.type != EventType.MouseDown || e.button != 0 || !inField || !view.Hovered.HasValue) return;
            if (!b.IsPlayerTurn || view.Busy || root.AutoBattle) return;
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

        private void DrawTurnOrder(BattleView view)
        {
            Ui.Fill(new Rect(0, 0, Ui.Width, OrderHeight), Ui.Panel);
            GUI.Label(new Rect(16, 0, 160, OrderHeight), "Раунд " + _round, Ui.HeaderMiddle);
            float x = 170;
            foreach (BattleUnit u in _order)
            {
                var r = new Rect(x, 8, 120, OrderHeight - 16);
                if (u == view.ShownActive) Ui.Fill(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), Ui.Active);
                Ui.Fill(r, u.Side == BattleSide.Player ? Ui.PlayerColor * 0.6f : Ui.EnemyColor * 0.6f);
                GUI.Label(r, u.ShortName + (u.Def.IsSingle ? " " + view.ShownHealth(u) + " зд" : " ×" + view.ShownCount(u)), Ui.Center);
                x += 126;
                if (x > Ui.Width - 140) break;
            }
        }

        private void DrawLog(Battle b, Rect r)
        {
            Ui.PanelBox(r);
            GUI.Label(new Rect(r.x + 12, r.y + 6, r.width - 24, 30), "Ход боя", Ui.Header);
            float top = r.y + 44;
            float y = r.yMax - 10;
            for (int i = Mathf.Min(_logShown, b.Log.Count) - 1; i >= 0; i--)
            {
                string line = System.Text.RegularExpressions.Regex.Replace(b.Log[i], " (?=[0-9+])", "\u00a0"); // число не уезжает на новую строку одно
                float h = Ui.Small.CalcHeight(new GUIContent(line), r.width - 24);
                y -= h + 4;
                if (y < top) break;
                GUI.Label(new Rect(r.x + 12, y, r.width - 24, h), line, Ui.Small);
            }
        }

        private void DrawBottom(GameRoot root, Battle b, Rect r)
        {
            Ui.PanelBox(r);
            BattleUnit u = root.BattleView.ShownActive;
            string who = u == null ? "" :
                (u.Side == BattleSide.Player ? Ui.Colored("Ваш ход: ", Ui.Active) : Ui.Colored("Ход врага: ", Ui.EnemyColor)) +
                CountedName(u) + "   " +
                Ui.Colored("атк " + u.EffectiveAttack + " / защ " + u.EffectiveDefense + " / урон " + u.Def.DamageMin + "–" + u.Def.DamageMax +
                           " / ход " + b.MoveOf(u) + (u.IsRanged ? " / стрелок: дальше " + Battle.LongRange + " клеток урон вдвое меньше" : ""), Ui.Muted);
            GUI.Label(new Rect(r.x + 14, r.y + 8, r.width - 28, 28), who, Ui.Label);
            GUI.Label(new Rect(r.x + 14, r.y + 36, r.width - 28, 24),
                "Мана героя: " + b.HeroMana + "   Мораль: " + b.Morale + (b.MoraleSpeedBonus != 0 ? " (скорость " + (b.MoraleSpeedBonus > 0 ? "+" : "") + b.MoraleSpeedBonus + ")" : "") +
                (b.HeroCastThisRound ? "   Заклинание в этом раунде уже было." : "") +
                (_selectedSpell != null ? Ui.Colored("   Выберите цель (правая кнопка — отмена)", Ui.Accent) : ""), Ui.Small);

            bool my = b.IsPlayerTurn && !root.AutoBattle && !root.BattleView.Busy;
            float x = r.x + 14;
            float y = r.y + 70;
            if (Ui.Btn(new Rect(x, y, 140, 44), "Ждать (W)", my && u != null && !u.HasWaited)) b.Wait();
            x += 150;
            if (Ui.Btn(new Rect(x, y, 140, 44), "Оборона (D)", my)) b.Defend();
            x += 150;
            if (Ui.Btn(new Rect(x, y, 160, 44), root.AutoBattle ? "Автобой: вкл" : "Автобой", b.Outcome == BattleOutcome.InProgress)) root.AutoBattle = !root.AutoBattle;
            x += 170;
            if (Ui.Btn(new Rect(x, y, 160, 44), "Отступить", my && b.AllowRetreat)) b.Retreat();
            x += 170;
            if (Ui.Btn(new Rect(x, y, 130, 44), "До конца", b.Outcome == BattleOutcome.InProgress)) _finish = true;
            if (Ui.Btn(new Rect(r.xMax - 174, y, 160, 44), "Скорость ×" + GameSettings.BattleSpeed.ToString("0.#")))
            {
                GameSettings.BattleSpeedIndex = (GameSettings.BattleSpeedIndex + 1) % GameSettings.BattleSpeeds.Length;
                GameSettings.Save();
            }

            float sx = r.x + 14;
            float sy = y + 52;
            SpellDef described = null;
            Vector2 mouse = Event.current.mousePosition;
            if (_spellButton == null) _spellButton = new GUIStyle(Ui.Button) { fontSize = 14, padding = new RectOffset(4, 4, 2, 2) };
            const float gap = 8f;
            float width = Mathf.Min(230f, (r.width - 28 - gap * (b.HeroSpells.Count - 1)) / Mathf.Max(1, b.HeroSpells.Count));
            for (int i = 0; i < b.HeroSpells.Count; i++)
            {
                SpellDef sp = b.HeroSpells[i];
                bool selected = _selectedSpell == sp.Id;
                var br = new Rect(sx, sy, width, 52);
                if (Ui.Btn(br, "<b>" + (i + 1) + ". " + sp.Name + "</b> (" + (b.SpellCost(sp) == 0 ? "даром" : sp.ManaCost + "\u00a0маны") + ")", my && b.CanCast(sp), _spellButton)) _selectedSpell = selected ? null : sp.Id;
                if (selected) Ui.Fill(new Rect(br.x, br.yMax - 4, br.width, 4), Ui.Accent);
                if (br.Contains(mouse)) described = sp;
                sx += width + gap;
            }
            if (described == null) described = SelectedSpell(b);
            string hint = described != null
                ? Ui.Colored(described.Name + ": ", Ui.Accent) + b.SpellDescription(described)
                : b.HeroIsDown ? Ui.Colored("Предводитель ранен в личном бою и в этой битве не колдует.", Ui.Bad)
                : "Одно заклинание за раунд, ход отряда при этом не тратится.";
            GUI.Label(new Rect(r.x + 14, sy + 57, r.width - 28, 44), hint, Ui.Small);
        }

        /// <summary>«Копейщики ×20», а для героя со званием: «Варгат, рубака».</summary>
        private static string CountedName(BattleUnit u)
        {
            return u.Def.IsChampion ? u.DisplayName + ", " + u.ChampionRank.ToLowerInvariant() : u.DisplayName + " ×" + u.Count;
        }

        private static void DrawHoverInfo(Battle b, BattleView view, SpellDef spell)
        {
            if (!view.Hovered.HasValue || view.Busy) return;
            HexCoord cell = view.Hovered.Value;
            BattleUnit t = b.UnitAt(cell);
            string ground = GroundText(b, cell);
            if (t == null)
            {
                if (ground != null) DrawInfoBox(ground);
                return;
            }
            string text = "<b>" + CountedName(t) + "</b>\nздоровье " + t.TotalHealth + (t.Def.IsSingle ? " из " + t.MaxHealth : " (" + t.MaxHealth + " на воина)") + "\nатк " + t.EffectiveAttack + " / защ " + t.EffectiveDefense +
                          " / урон " + t.Def.DamageMin + "–" + t.Def.DamageMax + " / ход " + b.MoveOf(t) + " / скор " + b.EffectiveSpeed(t);
            string forecast = b.IsPlayerTurn && t.Side == BattleSide.Enemy ? (spell != null ? SpellText(b, spell, t) : StrikeText(b, view, t)) : null;
            if (forecast != null) text += "\n" + forecast;
            foreach (string ability in t.Def.AbilityLines()) text += "\n• " + ability;
            foreach (string status in Statuses(b, t)) text += "\n" + Ui.Colored("• " + status, Ui.Accent);
            if (t.Side == BattleSide.Enemy) text += "\n" + Ui.Colored(b.CanShoot(t) ? "Жёлтые клетки: здесь его выстрел бьёт в полную силу." : "Жёлтые клетки: досюда он достанет за ход.", new Color(0.95f, 0.78f, 0.30f));
            if (ground != null) text += "\n" + ground;
            DrawInfoBox(text);
        }

        private static string StrikeText(Battle b, BattleView view, BattleUnit t)
        {
            BattleUnit a = b.Active;
            bool shot = b.CanShoot(a);
            if (!shot && !view.StrikeFrom.HasValue) return Ui.Colored("За этот ход не дойти.", Ui.Muted);
            HexCoord from = shot ? a.Position : view.StrikeFrom.Value;
            StrikeForecast f = b.Forecast(a, t, shot, from);
            string how = shot ? (Battle.IsLongShot(a, t) ? "Выстрел издалека (урон вдвое меньше)" : "Выстрел")
                : a.IsRanged ? "Рукопашная стрелка (урон вдвое меньше)" : b.HasRunUp(a, from) ? "Удар с разбега" : "Удар";
            string text = Ui.Colored("<b>" + how + ": " + Damage(t, f.DamageMin, f.DamageMax, f.KillsMin, f.KillsMax) + "</b>", Ui.Good);
            if (f.TerrainMatters) text += "\n" + Ui.Colored(f.FromTerrain == BattleTerrain.Hill && f.TargetTerrain != BattleTerrain.Hill ? "учтён холм" + (shot && f.TargetTerrain == BattleTerrain.Thicket ? " и заросли" : "") : "учтены заросли", Ui.Muted);
            if (f.Covered) text += "\n" + Ui.Colored("цель закрыта щитами: урон вдвое меньше", Ui.Muted);
            if (!shot) text += "\n" + (f.Retaliates
                ? Ui.Colored("<b>Ответ: " + Damage(a, f.BackDamageMin, f.BackDamageMax, f.BackKillsMin, f.BackKillsMax) + "</b>", Ui.Bad)
                : Ui.Colored("Ответа не будет.", Ui.Good));
            return text;
        }

        /// <summary>«30–45 урона, погибнет 2–3». У одиночки вместо погибших видно, что удар смертелен.</summary>
        private static string Damage(BattleUnit target, int min, int max, int killsMin, int killsMax)
        {
            string text = Span(min, max) + " урона";
            if (!target.Def.IsSingle) return text + ", погибнет " + Span(killsMin, killsMax);
            return text + (killsMin > 0 ? ", смертельно" : killsMax > 0 ? ", может быть смертельно" : "");
        }

        private static string Span(int min, int max) { return min == max ? min.ToString() : min + "–" + max; }

        private static string SpellText(Battle b, SpellDef spell, BattleUnit t)
        {
            if (spell.Target != SpellTarget.Enemy) return null;
            if (!Battle.SpellWorksOn(spell, t)) return Ui.Colored(spell.Name + ": не подействует", Ui.Bad);
            if (spell.Effect != SpellEffect.Damage && spell.Effect != SpellEffect.Burst) return null;
            int power = b.SpellPower(spell), kills = Battle.KillsBy(t, power);
            return Ui.Colored("<b>" + spell.Name + ": " + Damage(t, power, power, kills, kills) + "</b>", Ui.Good);
        }

        private static List<string> Statuses(Battle b, BattleUnit t)
        {
            var list = new List<string>();
            if (t.IsDefending) list.Add("В обороне: защита выше до конца раунда");
            if (t.AttackBuff > 0) list.Add("Атака +" + t.AttackBuff + ", " + Rounds(t.AttackBuffRounds));
            if (t.DefenseBuff > 0) list.Add("Защита +" + t.DefenseBuff + ", " + Rounds(t.DefenseBuffRounds));
            if (t.RootedRounds > 0) list.Add("Не может сойти с места, " + Rounds(t.RootedRounds));
            if (t.BlindRounds > 0) list.Add("Не может стрелять, " + Rounds(t.BlindRounds));
            if (t.HasRetaliated && !t.Def.Has(UnitTags.AlwaysRetaliates)) list.Add("В этом раунде уже отвечал на удар");
            if (b.IsCovered(t)) list.Add("Рядом щитоносцы: стрелы бьют вдвое слабее");
            if (t.ResistsHexes) list.Add("Не поддаётся корням и туману");
            return list;
        }

        private static string Rounds(int left) { return left <= 1 ? "до конца раунда" : "раундов: " + left; }

        private static string GroundText(Battle b, HexCoord h)
        {
            if (b.Grid.IsBlocked(h)) return "Камни: не пройти.";
            BattleTerrain t = b.TerrainAt(h);
            if (t == BattleTerrain.Hill) return "Холм: удар и выстрел отсюда по тем, кто ниже, сильнее на 20%.";
            return t == BattleTerrain.Thicket ? "Заросли: стрелы по тем, кто внутри, бьют слабее на 35%." : null;
        }

        private static void DrawInfoBox(string text)
        {
            Vector2 m = Event.current.mousePosition;
            float height = Ui.Small.CalcHeight(new GUIContent(text), 364) + 14;
            var r = new Rect(Mathf.Min(m.x + 18, Ui.Width - 388), Mathf.Min(m.y + 18, Ui.Height - height - 8), 380, height);
            Ui.Fill(r, new Color(0.02f, 0.02f, 0.03f, 0.92f));
            GUI.Label(new Rect(r.x + 8, r.y + 6, r.width - 16, r.height - 12), text, Ui.Small);
        }

        private static void DrawEnd(GameRoot root, Battle b, Vector2 center)
        {
            var r = new Rect(center.x - 300, center.y - 110, 600, 220);
            Ui.Fill(r, new Color(0, 0, 0, 0.85f));
            string text = b.Outcome == BattleOutcome.PlayerWon ? "Победа!" : b.Outcome == BattleOutcome.PlayerRetreated ? "Армия отступила" : "Поражение";
            GUI.Label(new Rect(r.x, r.y + 20, r.width, 70), text, Ui.Title);
            if (Ui.Btn(new Rect(r.x + 150, r.yMax - 80, 300, 56), "Итоги боя", true, Ui.BigButton)) root.FinishBattle();
        }
    }
}
