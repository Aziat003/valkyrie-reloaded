using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Audio;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Data;
using Valkyrie.Core.Hex;
using Valkyrie.Game.Audio;
using Valkyrie.Game.UI;

namespace Valkyrie.Game.Views
{
    /// <summary>
    /// Показ событий боя по одному. Правила считают ход сразу, поэтому числа и места отрядов здесь свои:
    /// они догоняют Battle по мере показа, и игрок видит причину раньше следствия.
    /// </summary>
    public partial class BattleView
    {
        private const float StepTime = 0.13f;     // на одну клетку пути
        private const float LungeTime = 0.3f;
        private const float FlyTime = 0.24f;
        private const float HitPause = 0.3f;
        private const float AutoBattleHurry = 1.6f;

        private class Shown
        {
            public int Count, Health;
            public bool Alive;
            public Vector3 At;              // где фишка стоит сейчас
            public readonly List<Vector3> Path = new List<Vector3>();
            public Vector3 LungeTo;
            public float Lunge;             // 1..0
            public float Flash;             // 1..0
        }

        private readonly Dictionary<int, Shown> _shown = new Dictionary<int, Shown>();
        private int _eventCursor;
        private int _shownActive = -1;
        private float _pause;
        private Shown _walker;
        private Transform _arrow;
        private Vector3 _arrowFrom, _arrowTo;
        private float _arrowTime;

        /// <summary>Идёт показ прошлого действия: ходить и колдовать пока нельзя.</summary>
        public bool Busy
        {
            get { return _battle != null && (_eventCursor < _battle.Events.Count || _pause > 0f || _walker != null); }
        }

        /// <summary>Автобой показывается быстрее обычного.</summary>
        [System.NonSerialized] public bool Hurry;

        public int ShownCount(BattleUnit u) { Shown s; return _shown.TryGetValue(u.Id, out s) ? s.Count : u.Count; }
        public int ShownHealth(BattleUnit u) { Shown s; return _shown.TryGetValue(u.Id, out s) ? s.Health : u.TotalHealth; }

        private void ResetPlayback()
        {
            _shown.Clear();
            _eventCursor = _battle != null ? _battle.Events.Count : 0;
            _shownActive = _battle != null && _battle.Active != null ? _battle.Active.Id : -1;
            _pause = 0f;
            _walker = null;
            _arrowTime = 0f;
            if (_battle == null) return;
            foreach (BattleUnit u in _battle.Units)
                _shown[u.Id] = new Shown { Count = u.Count, Health = u.TotalHealth, Alive = u.IsAlive, At = TokenPlace(u.Position) };
        }

        private Vector3 TokenPlace(HexCoord h) { return World(h) + new Vector3(0, 0, -0.1f); }

        private void Play(float dt)
        {
            dt *= GameSettings.BattleSpeed * (Hurry ? AutoBattleHurry : 1f);
            Walk(dt);
            FlyArrow(dt);
            foreach (Shown s in _shown.Values)
            {
                s.Lunge = Mathf.Max(0f, s.Lunge - dt / LungeTime);
                s.Flash = Mathf.Max(0f, s.Flash - dt / 0.35f);
            }
            _pause = Mathf.Max(0f, _pause - dt);
            while (_pause <= 0f && _walker == null && _eventCursor < _battle.Events.Count) Show(_battle.Events[_eventCursor++]);
            if (!Busy) CatchUp();
        }

        /// <summary>Всё показано: сверить числа с правилами. Нужно и для отступления, оно теряет воинов без событий.</summary>
        private void CatchUp()
        {
            foreach (BattleUnit u in _battle.Units)
            {
                Shown s = _shown[u.Id];
                s.Count = u.Count;
                s.Health = u.TotalHealth;
                s.Alive = u.IsAlive;
                s.At = TokenPlace(u.Position);
            }
            _shownActive = _battle.Active != null ? _battle.Active.Id : -1;
        }

        private void Walk(float dt)
        {
            if (_walker == null) return;
            float left = dt / StepTime * HexSize * Mathf.Sqrt(3f);
            while (left > 0f && _walker.Path.Count > 0)
            {
                float d = Vector3.Distance(_walker.At, _walker.Path[0]);
                if (d > left) { _walker.At = Vector3.MoveTowards(_walker.At, _walker.Path[0], left); return; }
                _walker.At = _walker.Path[0];
                _walker.Path.RemoveAt(0);
                left -= d;
            }
            if (_walker.Path.Count == 0) _walker = null;
        }

        private void FlyArrow(float dt)
        {
            if (_arrow == null) return;
            _arrowTime = Mathf.Max(0f, _arrowTime - dt / FlyTime);
            _arrow.gameObject.SetActive(_arrowTime > 0f);
            if (_arrowTime <= 0f) return;
            float t = 1f - _arrowTime;
            Vector3 along = _arrowTo - _arrowFrom;
            _arrow.localPosition = Vector3.Lerp(_arrowFrom, _arrowTo, t) + new Vector3(0f, Mathf.Sin(t * Mathf.PI) * along.magnitude * 0.08f, -0.2f);
            _arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
        }

        private void Show(BattleEvent e)
        {
            BattleUnit actor = e.ActorId >= 0 ? _battle.Get(e.ActorId) : null;
            BattleUnit target = e.TargetId >= 0 ? _battle.Get(e.TargetId) : null;
            Shown a = actor != null ? _shown[actor.Id] : null, t = target != null ? _shown[target.Id] : null;
            switch (e.Type)
            {
                case BattleEventType.TurnStart:
                    _shownActive = e.ActorId;
                    if (actor.Side == BattleSide.Player && !Hurry) GameAudio.Play(Sfx.YourTurn, 0.5f, 0f);
                    break;
                case BattleEventType.Move:
                    a.Path.Clear();
                    foreach (HexCoord h in e.Path) a.Path.Add(TokenPlace(h));
                    _walker = a;
                    GameAudio.Play(actor.Def.Has(UnitTags.Mounted) ? Sfx.HorseStep : Sfx.Move);
                    break;
                case BattleEventType.Attack:
                case BattleEventType.Retaliate:
                    a.LungeTo = t.At;
                    a.Lunge = 1f;
                    GameAudio.Play(Sfx.Swing, 0.7f);
                    _pause = LungeTime * 0.45f;
                    break;
                case BattleEventType.Shoot:
                    _arrowFrom = a.At;
                    _arrowTo = t.At;
                    _arrowTime = 1f;
                    GameAudio.Play(Sfx.Shot);
                    _pause = FlyTime;
                    break;
                case BattleEventType.Damage:
                    Hurt(t, e);
                    AddPopup(t.At, "−" + e.Amount + (e.Killed > 0 && !target.Def.IsSingle ? ", убито " + e.Killed : ""), Ui.Bad);
                    GameAudio.Play(e.Killed > 0 ? Sfx.HeavyHit : Sfx.Hit);
                    _pause = HitPause;
                    break;
                case BattleEventType.Spell:
                    ShowSpell(e, target, t);
                    break;
                case BattleEventType.Heal:
                    t.Count -= e.Killed; // у лечения «убито» отрицательное: это поднятые
                    t.Health = Mathf.Min(t.Health + e.Amount, target.StartCount * target.MaxHealth);
                    AddPopup(t.At, "+" + e.Amount + (e.Killed < 0 && !target.Def.IsSingle ? ", поднято " + -e.Killed : ""), Ui.Good);
                    GameAudio.Play(Sfx.Heal);
                    _pause = HitPause;
                    break;
                case BattleEventType.Death:
                    t.Alive = false;
                    GameAudio.Play(Sfx.Fall);
                    _pause = 0.2f;
                    break;
                case BattleEventType.Panic:
                    AddPopup(a.At, "Страх: ход пропущен", Ui.Bad);
                    GameAudio.Play(Sfx.Hex, 0.6f);
                    _pause = 0.5f;
                    break;
                case BattleEventType.Defend:
                    AddPopup(a.At, "Оборона", Ui.Accent);
                    GameAudio.Play(Sfx.Block, 0.5f);
                    _pause = 0.15f;
                    break;
                case BattleEventType.Wait:
                    AddPopup(a.At, "Ждут", Ui.Muted);
                    _pause = 0.1f;
                    break;
                case BattleEventType.End:
                    if (_battle.Outcome == BattleOutcome.PlayerWon) GameAudio.Play(Sfx.Victory, 1f, 0f);
                    else if (_battle.Outcome == BattleOutcome.PlayerLost) GameAudio.Play(Sfx.Defeat, 1f, 0f);
                    _pause = 0.4f;
                    break;
            }
        }

        private void ShowSpell(BattleEvent e, BattleUnit target, Shown t)
        {
            SpellDef spell = _battle.HeroSpells.Find(s => s.Name == e.Text);
            SpellEffect effect = spell != null ? spell.Effect : SpellEffect.Damage;
            if (effect == SpellEffect.Damage || effect == SpellEffect.Burst)
            {
                Hurt(t, e);
                AddPopup(t.At, e.Text + ": −" + e.Amount + (e.Killed > 0 && !target.Def.IsSingle ? ", убито " + e.Killed : ""), Ui.Accent);
                GameAudio.Play(Sfx.Thunder);
            }
            else
            {
                AddPopup(t.At, e.Text, Ui.Accent);
                GameAudio.Play(spell.Target == SpellTarget.Ally ? Sfx.Bless : Sfx.Hex);
            }
            _pause = HitPause;
        }

        private static void Hurt(Shown t, BattleEvent e)
        {
            t.Count = Mathf.Max(0, t.Count - e.Killed);
            t.Health = Mathf.Max(0, t.Health - e.Amount);
            t.Flash = 1f;
        }

        private void AddPopup(Vector3 at, string text, Color color) { _popups.Add(new Popup { World = at, Text = text, Color = color }); }
    }
}
