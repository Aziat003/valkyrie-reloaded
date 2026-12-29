using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Audio;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Core.Hex;
using Valkyrie.Game.Audio;
using Valkyrie.Game.Skirmishes;
using Valkyrie.Game.UI;
using Valkyrie.Game.World;

namespace Valkyrie.Game.Views
{
    /// <summary>
    /// Показ событий боя по одному. Правила считают ход сразу, поэтому числа и места отрядов здесь свои:
    /// они догоняют Battle по мере показа, и игрок видит причину раньше следствия.
    /// </summary>
    public partial class BattleView
    {
        private const float StepTime = 0.24f;     // на одну клетку пути
        private const float WalkSpeed = 6f;       // с такой скоростью перебирают ногами
        private const float LungeTime = 0.5f;
        private const float FlyTime = 0.3f;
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
            public float Heading, Face;     // куда смотрит сейчас и куда поворачивается, градусы
        }

        private readonly Dictionary<int, Shown> _shown = new Dictionary<int, Shown>();
        private int _eventCursor;
        private int _shownActive = -1;
        private float _pause;
        private Shown _walker;
        private readonly List<Transform> _arrows = new List<Transform>();
        private Transform _bolt;              // снаряд волшебника, летит вместо стрел
        private bool _magic;
        private BattleUnit _shooter;
        private Vector3 _arrowFrom, _arrowTo;
        private float _arrowTime;             // 1..0, больше единицы — стрелки ещё натягивают луки
        private WorldMaterials _mats;
        private readonly List<Effect> _effects = new List<Effect>();

        private class Effect
        {
            public Transform T;
            public float Age, Life;
            public bool Grows;                // кольцо расходится, молния гаснет
        }

        private float PlaySpeed { get { return GameSettings.BattleSpeed * (Hurry ? AutoBattleHurry : 1f); } }

        /// <summary>Идёт показ прошлого действия: ходить и колдовать пока нельзя.</summary>
        public bool Busy
        {
            get { return _battle != null && (_eventCursor < _battle.Events.Count || _pause > 0f || _walker != null); }
        }

        private readonly HashSet<int> _duel = new HashSet<int>(); // кто сейчас бьёт и кого

        /// <summary>Автобой показывается быстрее обычного.</summary>
        [System.NonSerialized] public bool Hurry;

        /// <summary>Чей ход сейчас на экране. Пока идёт показ, правила уже могут быть впереди.</summary>
        public BattleUnit ShownActive { get { return _shownActive >= 0 ? _battle.Get(_shownActive) : null; } }

        public int ShownCount(BattleUnit u) { Shown s; return _shown.TryGetValue(u.Id, out s) ? s.Count : u.Count; }
        public int ShownHealth(BattleUnit u) { Shown s; return _shown.TryGetValue(u.Id, out s) ? s.Health : u.TotalHealth; }

        private void ResetPlayback()
        {
            _shown.Clear();
            _duel.Clear();
            _eventCursor = _battle != null ? _battle.Events.Count : 0;
            _shownActive = _battle != null && _battle.Active != null ? _battle.Active.Id : -1;
            _pause = 0f;
            _walker = null;
            _arrowTime = 0f;
            if (_battle == null) return;
            foreach (BattleUnit u in _battle.Units)
                _shown[u.Id] = new Shown { Count = u.Count, Health = u.TotalHealth, Alive = u.IsAlive, At = World(u.Position), Heading = Front(u), Face = Front(u) };
        }

        /// <summary>Свои смотрят направо, враги налево.</summary>
        private static float Front(BattleUnit u) { return u.Side == BattleSide.Player ? 90f : -90f; }

        private static void Look(Shown s, Vector3 at)
        {
            Vector3 d = at - s.At;
            if (d.x * d.x + d.z * d.z > 0.01f) s.Face = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        private void Play(float dt)
        {
            dt *= PlaySpeed;
            Walk(dt);
            FlyArrows(dt);
            PlayEffects(dt);
            foreach (Shown s in _shown.Values)
                s.Lunge = Mathf.Max(0f, s.Lunge - dt / LungeTime);
            _pause = Mathf.Max(0f, _pause - dt);
            while (_pause <= 0f && _walker == null && _eventCursor < _battle.Events.Count) Show(_battle.Events[_eventCursor++]);
            if (!Busy) { _duel.Clear(); CatchUp(); }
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
                s.At = World(u.Position);
            }
            _shownActive = _battle.Active != null ? _battle.Active.Id : -1;
        }

        private void Walk(float dt)
        {
            if (_walker == null) return;
            float left = dt / StepTime * HexSize * Mathf.Sqrt(3f);
            while (left > 0f && _walker.Path.Count > 0)
            {
                Look(_walker, _walker.Path[0]);
                float d = Vector3.Distance(_walker.At, _walker.Path[0]);
                if (d > left) { _walker.At = Vector3.MoveTowards(_walker.At, _walker.Path[0], left); return; }
                _walker.At = _walker.Path[0];
                _walker.Path.RemoveAt(0);
                left -= d;
            }
            if (_walker.Path.Count == 0) _walker = null;
        }

        // ------------------------------------------------------------------
        // Стрелы, молнии, кольца
        // ------------------------------------------------------------------

        private void BuildEffects(WorldMaterials mats)
        {
            _mats = mats;
            for (int i = 0; i < 3; i++)
            {
                var b = new LowPolyBuilder { Transform = Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f)) };
                b.Cone(new Vector3(0f, -0.45f, 0f), 0.022f, 0.022f, 0.8f, 5, new Color(0.55f, 0.45f, 0.32f));
                b.Cone(new Vector3(0f, 0.35f, 0f), 0.05f, 0f, 0.16f, 5, new Color(0.75f, 0.77f, 0.80f));
                b.Cone(new Vector3(0f, -0.5f, 0f), 0.07f, 0.03f, 0.18f, 3, new Color(0.80f, 0.76f, 0.66f));
                Transform t = b.ToObject("Стрела", _scene, mats.Lit).transform;
                t.gameObject.SetActive(false);
                _arrows.Add(t);
            }
            _bolt = SkirmishModels.Bolt(false, _scene, mats);
            _bolt.gameObject.SetActive(false);
        }

        /// <summary>Сами объекты уходят вместе с полем.</summary>
        private void ClearEffects()
        {
            _arrows.Clear();
            _bolt = null;
            _shooter = null;
            _effects.Clear();
            _shake = 0f;
        }

        private void FlyArrows(float dt)
        {
            if (_arrowTime <= 0f) return;
            bool drawn = _arrowTime > 1f;
            _arrowTime = Mathf.Max(0f, _arrowTime - dt / FlyTime);
            if (drawn && _arrowTime <= 1f)
            {
                GameAudio.Play(_magic ? Sfx.Wave : Sfx.Shot);
                BattleFigure hand = _shooter != null && _shooter.Def.IsSingle ? _stands[_shooter.Id].Figures.Find(f => f.IsModel) : null;
                if (hand != null) _arrowFrom = _scene.InverseTransformPoint(hand.Muzzle()) - Vector3.up * 1.3f; // высоту груди добавит полёт
            }
            bool flies = _arrowTime > 0f && _arrowTime <= 1f;
            float t = 1f - _arrowTime;
            Vector3 along = _arrowTo - _arrowFrom;
            Vector3 side = Vector3.Cross(Vector3.up, along).normalized;
            float arc = along.magnitude * 0.16f;
            for (int i = 0; i < _arrows.Count; i++)
            {
                bool shown = flies && !_magic && (i == 1 || _shooter == null || !_shooter.Def.IsSingle); // один стрелок пускает одну стрелу
                _arrows[i].gameObject.SetActive(shown);
                if (!shown) continue;
                Vector3 spread = side * (i - 1) * 0.5f;
                _arrows[i].localPosition = Vector3.Lerp(_arrowFrom, _arrowTo, t) + spread + Vector3.up * (1.3f + Mathf.Sin(t * Mathf.PI) * arc);
                _arrows[i].localRotation = Quaternion.LookRotation(along + Vector3.up * Mathf.Cos(t * Mathf.PI) * Mathf.PI * arc);
            }
            _bolt.gameObject.SetActive(flies && _magic);
            if (flies && _magic) // волшебство летит прямо, без дуги
            {
                _bolt.localPosition = Vector3.Lerp(_arrowFrom, _arrowTo, t) + Vector3.up * 1.3f;
                _bolt.localRotation = Quaternion.LookRotation(along);
            }
        }

        /// <summary>Бьют волшебством, а не стрелами: лекари, заклинатели и духи. Лекарь регулов чарами не владеет.</summary>
        private static bool Magic(BattleUnit u)
        {
            return u.Def.Mending > 0 && u.Def.Id != DefaultContent.RegulMedic || u.Def.Has(UnitTags.Splash) || u.Def.Has(UnitTags.Spirit) || u.Def.Id == ChampionContent.Healer || u.Def.Id == DefaultContent.Herbalist;
        }

        private void PlayEffects(float dt)
        {
            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                Effect e = _effects[i];
                e.Age += dt;
                float u = e.Age / e.Life;
                if (u >= 1f)
                {
                    foreach (MeshFilter m in e.T.GetComponentsInChildren<MeshFilter>()) Destroy(m.sharedMesh);
                    Destroy(e.T.gameObject);
                    _effects.RemoveAt(i);
                    continue;
                }
                e.T.localScale = e.Grows ? new Vector3(0.4f + u, 1f, 0.4f + u) : new Vector3(1f - u, 1f, 1f - u);
            }
        }

        /// <summary>Молния с неба: ломаная из тонких призм.</summary>
        private void Lightning(Vector3 at)
        {
            var b = new LowPolyBuilder();
            Vector3 from = Vector3.zero;
            for (int i = 0; i < 9; i++)
            {
                Vector3 to = new Vector3(Random.Range(-0.55f, 0.55f), (i + 1) * 1.3f, Random.Range(-0.35f, 0.35f));
                b.Transform = Matrix4x4.TRS(from, Quaternion.FromToRotation(Vector3.up, to - from), Vector3.one);
                b.Cone(Vector3.zero, 0.05f + i * 0.008f, 0.05f + i * 0.008f, (to - from).magnitude, 5, new Color(0.78f, 0.88f, 1f));
                from = to;
            }
            AddEffect(b.ToObject("Молния", _scene, _mats.Glow, false).transform, at, 0.32f, false);
            _shake = 1f;
        }

        private void Ring(Vector3 at, Color color)
        {
            AddEffect(SkirmishModels.Arc("Кольцо", _scene, _mats, HexSize * 0.62f, HexSize * 0.72f, 360f, color, 0.25f), at, 0.55f, true);
        }

        private void AddEffect(Transform t, Vector3 at, float life, bool grows)
        {
            t.localPosition = at;
            _effects.Add(new Effect { T = t, Life = life, Grows = grows });
        }

        private void Strike(BattleUnit actor)
        {
            // Одиночка бьёт сразу, отряд вразнобой
            List<BattleFigure> figures = _stands[actor.Id].Figures;
            foreach (BattleFigure f in figures) if (!f.Fallen) f.Attack(f.IsModel && figures.Count == 1 ? 0f : Random.Range(0f, 0.12f));
        }

        private void Show(BattleEvent e)
        {
            BattleUnit actor = e.ActorId >= 0 ? _battle.Get(e.ActorId) : null;
            BattleUnit target = e.TargetId >= 0 ? _battle.Get(e.TargetId) : null;
            Shown a = actor != null ? _shown[actor.Id] : null, t = target != null ? _shown[target.Id] : null;
            if (e.Type == BattleEventType.Attack || e.Type == BattleEventType.Shoot) { _duel.Clear(); _duel.Add(actor.Id); _duel.Add(target.Id); }
            else if (e.Type == BattleEventType.TurnStart || e.Type == BattleEventType.Move) _duel.Clear();
            switch (e.Type)
            {
                case BattleEventType.TurnStart:
                    _shownActive = e.ActorId;
                    foreach (BattleUnit u in _battle.Units) _shown[u.Id].Face = Front(u);
                    if (actor.Side == BattleSide.Player && !Hurry) GameAudio.Play(Sfx.YourTurn, 0.5f, 0f);
                    break;
                case BattleEventType.Move:
                    a.Path.Clear();
                    foreach (HexCoord h in e.Path) a.Path.Add(World(h));
                    _walker = a;
                    GameAudio.Play(actor.Def.Has(UnitTags.Mounted) ? Sfx.HorseStep : Sfx.Move);
                    break;
                case BattleEventType.Attack:
                case BattleEventType.Retaliate:
                    Look(a, t.At);
                    Look(t, a.At);
                    Strike(actor);
                    a.LungeTo = t.At;
                    a.Lunge = 1f;
                    GameAudio.Play(Sfx.Swing, 0.7f);
                    BattleFigure model = _stands[actor.Id].Figures.Find(f => f.IsModel && !f.Fallen);
                    _pause = model != null ? model.HitMoment : LungeTime * 0.55f; // урон в миг касания
                    break;
                case BattleEventType.Shoot:
                    _arrowFrom = a.At;
                    _arrowTo = t.At;
                    _shooter = actor;
                    _magic = Magic(actor);
                    // Стрела уходит, когда лук натянут: у готовой модели замах длиннее
                    float draw = _stands[actor.Id].Figures.Exists(f => f.IsModel) ? BattleFigure.ModelShotTime : FlyTime * 0.8f;
                    _arrowTime = 1f + draw / FlyTime;
                    Look(a, t.At);
                    Strike(actor);
                    _pause = FlyTime + draw;
                    break;
                case BattleEventType.Damage:
                    Hurt(target, t, e);
                    AddPopup(t.At, "−" + e.Amount + (e.Killed > 0 && !target.Def.IsSingle ? ", убито " + e.Killed : ""), new Color(1f, 0.56f, 0.44f));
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
                    Ring(t.At, SkirmishModels.Healing);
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
                case BattleEventType.WindUp:
                    if (t != null) Look(a, t.At);
                    AddPopup(a.At, t != null ? "Замах!" : "Мимо", t != null ? Ui.Bad : Ui.Good);
                    GameAudio.Play(t != null ? Sfx.Horn : Sfx.Swing, 0.5f);
                    _pause = 0.45f;
                    break;
                case BattleEventType.Captives:
                    AddPopup(a.At, "Пленные свободны!", Ui.Good);
                    GameAudio.Play(Sfx.Horn, 0.7f);
                    _pause = 0.4f;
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
                Hurt(target, t, e);
                AddPopup(t.At, e.Text + ": −" + e.Amount + (e.Killed > 0 && !target.Def.IsSingle ? ", убито " + e.Killed : ""), Ui.Accent);
                Lightning(t.At);
                GameAudio.Play(Sfx.Thunder);
            }
            else
            {
                AddPopup(t.At, e.Text, Ui.Accent);
                Ring(t.At, spell.Target == SpellTarget.Ally ? SkirmishModels.Gold : new Color(0.45f, 0.60f, 0.42f));
                GameAudio.Play(spell.Target == SpellTarget.Ally ? Sfx.Bless : Sfx.Hex);
            }
            _pause = HitPause;
        }

        private void Hurt(BattleUnit target, Shown t, BattleEvent e)
        {
            t.Count = Mathf.Max(0, t.Count - e.Killed);
            t.Health = Mathf.Max(0, t.Health - e.Amount);
            foreach (BattleFigure f in _stands[target.Id].Figures) f.Hit();
            if (e.Killed > 0) _shake = Mathf.Max(_shake, 0.35f);
        }

        private void AddPopup(Vector3 at, string text, Color color) { _popups.Add(new Popup { World = at + Vector3.up * 2f, Text = text, Color = color }); }
    }
}
