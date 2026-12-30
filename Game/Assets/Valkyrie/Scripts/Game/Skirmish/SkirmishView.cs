using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Audio;
using Valkyrie.Game.Audio;
using Valkyrie.Core.Crafting;
using Valkyrie.Core.Skirmish;
using Valkyrie.Core.World;
using Valkyrie.Game.Views;
using Valkyrie.Game.World;

namespace Valkyrie.Game.Skirmishes
{
    /// <summary>
    /// Личный бой на экране: читает ввод, двигает время в Skirmish и показывает героя, врагов и удары.
    /// Пейзаж берётся у открытого мира, камера и фигура героя с ним общие.
    /// </summary>
    public class SkirmishView : MonoBehaviour
    {
        public class FloatingText
        {
            public string Text;
            public Vector3 Position;
            public Color Color;
            public bool Big;
            public float Age;
        }

        private class FoeActor
        {
            public SkirmishFoe Foe;
            public Transform Root;
            public readonly List<Renderer> Body = new List<Renderer>(); // у конника фигура из многих частей
            public Renderer Eyes;      // null, если у модели нет светящихся глаз
            public FoeModel Model;     // готовая модель или null: тогда фигуру двигает код
            public WorldPoint From;    // где стоял в прошлом кадре
            public Vector3 Flow;       // сглаженный ход, м/с
            public float Side;         // скорость вбок, если идёт в основном вбок: минус влево
            public bool Back;          // пятится
            public FoeAction Was;      // что делал в прошлом кадре
            public bool Struck;        // только что получил удар
            public RiderFigure Horse;  // конь под всадником или null
            public bool Through;       // камера смотрит сквозь него
            public float Top;          // где кончается фигура: над ней полоска здоровья и числа урона
            public Transform Mark;     // край зоны, которую достанет замах
            public Transform Fill, Now; // растёт к краю: красная, а когда пора нажать блок — золотая
            public float Phase;
            public float Flinch;       // дёргается от удара
            public float Arrive;       // выходит из земли тумана
        }

        private class Flash
        {
            public Transform T;
            public float Age, Life;
            public Vector3 From, To;
            public Quaternion Turn = Quaternion.identity; // на сколько повернётся за свою жизнь
            public Quaternion Start;
        }

        public readonly List<FloatingText> Texts = new List<FloatingText>();
        public Skirmish Skirmish { get; private set; }
        /// <summary>Ввод из кода вместо клавиатуры (для проверочных снимков).</summary>
        [System.NonSerialized] public System.Func<SkirmishInput> InputSource;
        /// <summary>Куда повернута камера, градусы (для проверочных снимков).</summary>
        public float CameraYaw { set { _rig.Yaw = value; } }
        public bool Started { get; private set; }
        public bool Paused { get; private set; }
        public float HurtFlash { get; private set; }
        /// <summary>Не хватило сил на удар или уклонение: полоса выносливости мигает.</summary>
        public float TiredFlash { get; private set; }
        /// <summary>Пора показать итог (после паузы на последний удар или на падение героя).</summary>
        public bool EndShown { get { return _sinceEnd > (Skirmish != null && Skirmish.Outcome == SkirmishOutcome.Fallen ? 2.2f : 1.3f); } }

        private WorldMap _map;
        private WorldMaterials _mats;
        private Camera _camera;
        private readonly ThirdPersonCamera _rig = new ThirdPersonCamera();
        private Transform _root;
        private HeroFigure _hero;
        private Transform _shield;
        private bool _plate;
        private WorldPoint _heroWas;
        private readonly List<FoeActor> _foes = new List<FoeActor>();
        private readonly List<Flash> _flashes = new List<Flash>();
        private readonly Dictionary<SkirmishBolt, Transform> _bolts = new Dictionary<SkirmishBolt, Transform>();
        private readonly Dictionary<SkirmishBolt, Vector3> _boltFrom = new Dictionary<SkirmishBolt, Vector3>(); // откуда вылетел, относительно своей линии
        private readonly List<SkirmishBolt> _goneBolts = new List<SkirmishBolt>();
        private int _eventsRead;
        private float _freeze;      // короткая остановка времени на сильном ударе
        private float _shake;
        private float _sinceEnd;
        private bool _trailPending;
        private int _textSpread;
        private bool _attack, _dodge, _wave, _drink;
        private Transform _flask;
        private int _wantWeapon = -1;

        /// <summary>Что можно взять в руки цифрами 1–9. Пусто, если дерётся герой отряда.</summary>
        public List<WeaponDef> Weapons { get; private set; }
        /// <summary>Что сейчас в руках.</summary>
        public WeaponDef HeldWeapon { get; private set; }
        /// <summary>Игрок сменил оружие перед боем или посреди него.</summary>
        [System.NonSerialized] public System.Action<WeaponDef> WeaponTaken;

        // ==================================================================
        // Начало и конец
        // ==================================================================

        public void Begin(Skirmish skirmish, WorldMap map, WorldMaterials mats, Camera cam, HeroLook look, List<WeaponDef> weapons)
        {
            End();
            Weapons = weapons;
            HeldWeapon = look.Weapon;
            _wantWeapon = -1;
            Skirmish = skirmish;
            _map = map;
            _mats = mats;
            _camera = cam;
            _eventsRead = 0;
            _sinceEnd = _freeze = _shake = HurtFlash = TiredFlash = 0f;
            _attack = _dodge = _wave = _drink = false;
            Started = false;
            Paused = true;

            _root = new GameObject("Личный бой").transform;
            _root.SetParent(transform, false);
            _hero = HeroFigure.Create(_root, _mats, look);
            HeroOutfit.LightArmor(_hero, _mats, look);
            _hero.UseModel(look.ModelId, map.StandHeight);
            _hero.Dress(look.Weapon, look.Plate);
            _hero.DrawWeapon(true);
            _plate = look.Plate;
            _flask = SkirmishModels.Flask(_root, _mats);
            _flask.gameObject.SetActive(false);
            _shield = SkirmishModels.Arc("Блок", _root, _mats, 0.95f, 1.12f, 130f, SkirmishModels.Gold, 1.2f);
            const int stakes = 28;
            for (int i = 0; i < stakes; i++)
            {
                float a = i * 2f * Mathf.PI / stakes, r = skirmish.Settings.ArenaRadius;
                float x = skirmish.Center.X + Mathf.Sin(a) * r, z = skirmish.Center.Z + Mathf.Cos(a) * r;
                float ground = _map.StandHeight(x, z);
                if (ground < -0.8f) continue; // в глубокой воде вешек нет, туда и не зайти
                Transform s = SkirmishModels.Stake(_root, _mats);
                s.localPosition = new Vector3(x, ground, z);
                s.localRotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f);
            }

            _rig.Yaw = skirmish.HeroHeading;
            _rig.Pitch = 18f;
            _rig.Distance = 6.5f;
            _rig.Snap(false);
            ReadEvents();
            Show(0f);
            PlaceCamera(0f);
        }

        public void End()
        {
            if (_root != null) Destroy(_root.gameObject);
            _root = null;
            Skirmish = null;
            _foes.Clear();
            _flashes.Clear();
            _bolts.Clear(); // сами снаряды удалены вместе с _root
            _boltFrom.Clear();
            Texts.Clear();
            WorldView.LockCursor(false);
        }

        public void Resume()
        {
            Started = true;
            Paused = false;
            _hero.Hold(false);
            WorldView.LockCursor(InputSource == null);
        }

        public void Pause()
        {
            Paused = true;
            _hero.Hold(true);
            foreach (FoeActor a in _foes) if (a.Model != null) a.Model.Freeze();
            WorldView.LockCursor(false);
        }

        private void OnApplicationFocus(bool focus)
        {
            if (!focus && Skirmish != null && Skirmish.Outcome == SkirmishOutcome.InProgress) Pause();
        }

        // ==================================================================
        // Каждый кадр
        // ==================================================================

        private void Update()
        {
            if (Skirmish == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            bool running = Skirmish.Outcome == SkirmishOutcome.InProgress;
            if (running && !Paused)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) Pause();
                else
                {
                    _rig.ReadMouse();
                    // Нажатия копятся, чтобы не пропасть во время остановки времени
                    _attack |= Input.GetMouseButtonDown(0);
                    _dodge |= Input.GetKeyDown(KeyCode.Space);
                    _wave |= Input.GetKeyDown(KeyCode.Q);
                    _drink |= Input.GetKeyDown(KeyCode.E);
                    for (int i = 0; i < Weapons.Count && i < 9; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) _wantWeapon = i;
                    TakeWanted();
                    if (_freeze > 0f) _freeze -= dt;
                    else Skirmish.Step(dt, InputSource != null ? InputSource() : ReadInput());
                }
            }
            if (!running)
            {
                if (_sinceEnd <= 0f) WorldView.LockCursor(false);
                _sinceEnd += dt;
            }
            ReadEvents();
            if (!Paused) Show(dt);
        }

        private void LateUpdate()
        {
            if (Skirmish != null) PlaceCamera(Mathf.Min(Time.deltaTime, 0.05f));
        }

        /// <summary>Взять оружие с этим номером, как только руки свободны. На паузе — сразу.</summary>
        public void WantWeapon(int index)
        {
            _wantWeapon = index;
            if (!Paused) return;
            TakeWanted();
            Show(0f);
        }

        private void TakeWanted()
        {
            if (_wantWeapon < 0 || _wantWeapon >= Weapons.Count) return;
            WeaponDef w = Weapons[_wantWeapon];
            if (HeldWeapon == w) { _wantWeapon = -1; return; }
            if (!Skirmish.TakeWeapon(w)) return;
            _wantWeapon = -1;
            HeldWeapon = w;
            HeroOutfit.Arm(_hero, _mats, w);
            _hero.HidePlain();
            _hero.Dress(w, _plate);
            _hero.DrawWeapon(true);
            if (WeaponTaken != null) WeaponTaken(w);
        }

        private SkirmishInput ReadInput()
        {
            HeroInput keys = HeroInput.Keyboard();
            Vector3 move = Vector3.ClampMagnitude(_rig.ToWorld(keys.Right, keys.Forward), 1f);
            Vector3 aim = _rig.ToWorld(0f, 1f);
            var input = new SkirmishInput
            {
                MoveX = move.x, MoveZ = move.z, AimX = aim.x, AimZ = aim.z,
                Run = keys.Sprint,
                Block = Input.GetMouseButton(1),
                Attack = _attack, Dodge = _dodge, Wave = _wave, Drink = _drink
            };
            _attack = _dodge = _wave = _drink = false;
            return input;
        }

        // ==================================================================
        // События боя: цифры, вспышки, тряска
        // ==================================================================

        private void ReadEvents()
        {
            for (; _eventsRead < Skirmish.Events.Count; _eventsRead++)
            {
                SkirmishEvent e = Skirmish.Events[_eventsRead];
                Vector3 at = Ground(e.Position);
                switch (e.Type)
                {
                    case SkirmishEventType.FoeArrived:
                        AddFoe(Skirmish.Foes.Find(f => f.Id == e.FoeId));
                        break;
                    case SkirmishEventType.HeroSwing:
                    {
                        GameAudio.Play(Skirmish.Style.IsRanged ? Sfx.Shot : Sfx.Swing);
                        _trailPending = true; // след появится вместе с ударом, а не с замахом
                        break;
                    }
                    case SkirmishEventType.FoeHit:
                        Hit(e, at, false);
                        GameAudio.Play(Sfx.Hit);
                        break;
                    case SkirmishEventType.FoeKilled:
                        Hit(e, at, true);
                        GameAudio.Play(Sfx.HeavyHit);
                        GameAudio.Play(Sfx.Fall, 0.6f);
                        _freeze = 0.06f;
                        _shake = Mathf.Max(_shake, 0.12f);
                        break;
                    case SkirmishEventType.HeroHit:
                        AddText("−" + e.Amount, at + Vector3.up * 2.1f, SkirmishModels.Danger, true);
                        HurtFlash = 1f;
                        GameAudio.Play(Sfx.Hurt);
                        _shake = 0.3f;
                        break;
                    case SkirmishEventType.NoArrows:
                        AddText("Стрел нет", at + Vector3.up * 2.2f, SkirmishModels.Gold, false);
                        break;
                    case SkirmishEventType.Tired:
                        TiredFlash = 1f;
                        break;
                    case SkirmishEventType.Drank:
                        GameAudio.Play(Sfx.Heal);
                        AddText("+" + e.Amount, at + Vector3.up * 2.2f, SkirmishModels.Healing, true);
                        AddFlash(SkirmishModels.Arc("Отвар", _root, _mats, 0.85f, 1f, 360f, SkirmishModels.Healing), at + Vector3.up * 0.3f, 0.45f, Vector3.one * 0.5f, new Vector3(1.6f, 1f, 1.6f));
                        break;
                    case SkirmishEventType.Blocked:
                        GameAudio.Play(Sfx.Block);
                        AddText("Блок −" + e.Amount, at + Vector3.up * 2.1f, new Color(0.85f, 0.85f, 0.85f), false);
                        _shake = Mathf.Max(_shake, 0.12f);
                        break;
                    case SkirmishEventType.Parried:
                        GameAudio.Play(Sfx.Parry);
                        AddText("Отбито!", at + Vector3.up * 2.2f, SkirmishModels.Gold, true);
                        AddFlash(SkirmishModels.Arc("Отбив", _root, _mats, 1.0f, 1.35f, 360f, SkirmishModels.Gold), at + Vector3.up * 1.2f, 0.25f, Vector3.one * 0.6f, Vector3.one * 1.5f);
                        _freeze = 0.08f;
                        break;
                    case SkirmishEventType.BoltHit:
                    {
                        bool big = e.Amount > 0;
                        float r = big ? WeaponStyle.For(WeaponKind.Staff).BoltSplash : 0.7f;
                        AddFlash(SkirmishModels.Arc("Вспышка", _root, _mats, 0.80f, 1f, 360f, SkirmishModels.Water), at + Vector3.up * (big ? 0.5f : 1.2f), big ? 0.3f : 0.18f, Vector3.one * 0.3f, new Vector3(r, 1f, r));
                        if (big) _shake = Mathf.Max(_shake, 0.12f);
                        break;
                    }
                    case SkirmishEventType.Wave:
                    {
                        GameAudio.Play(Sfx.Wave);
                        float r = Skirmish.Settings.WaveRadius;
                        for (int i = 0; i < 3; i++)
                            AddFlash(SkirmishModels.Arc("Волна силы", _root, _mats, 0.90f, 1f, 360f, SkirmishModels.Water), at + Vector3.up * (0.25f + 0.35f * i), 0.45f + 0.08f * i, new Vector3(0.8f, 1f, 0.8f), new Vector3(r, 1f, r));
                        _shake = 0.25f;
                        break;
                    }
                }
            }
        }

        /// <summary>След оружия: у обычных ударов идёт вбок вслед за копьём, у третьего — сверху вниз.</summary>
        private void ShowTrail(int step)
        {
            bool finisher = step == 2;
            float far = Skirmish.Style.Kind == WeaponKind.Sword ? 1.5f : 2.4f; // до куда достаёт клинок на экране
            float tip = finisher && Skirmish.Style.Kind != WeaponKind.Sword ? far + 0.2f : far;
            Transform arc = SkirmishModels.Arc("След удара", _root, _mats, finisher ? far - 0.8f : far - 0.6f, tip, finisher ? 80f : 90f, finisher ? SkirmishModels.Gold : new Color(0.95f, 0.95f, 0.90f));
            float side = step == 1 ? -1f : 1f;
            Quaternion facing = Quaternion.Euler(0f, Skirmish.HeroHeading, 0f);
            // Боковой след чуть приподнят спереди, чтобы камера видела его не с ребра; след третьего удара стоит почти отвесно
            arc.localRotation = finisher ? facing * Quaternion.Euler(0f, 0f, 72f) * Quaternion.Euler(0f, 45f, 0f)
                                         : facing * Quaternion.Euler(-9f, 0f, 0f) * Quaternion.Euler(0f, side * 50f, 0f);
            AddFlash(arc, Ground(Skirmish.HeroPosition) + Vector3.up * (finisher ? 1.1f : 0.9f), finisher ? 0.2f : 0.16f, Vector3.one * 0.8f, Vector3.one);
            Flash f = _flashes[_flashes.Count - 1];
            f.Turn = Quaternion.Euler(0f, finisher ? -65f : -side * 100f, 0f);
        }

        private void Hit(SkirmishEvent e, Vector3 at, bool killed)
        {
            float top = 2.7f;
            foreach (FoeActor a in _foes) if (a.Foe.Id == e.FoeId) { a.Flinch = 1f; a.Struck = true; top = a.Top; }
            AddText(e.Amount.ToString(), at + Vector3.up * (top + 0.4f), killed ? SkirmishModels.Gold : Color.white, killed);
        }

        private void AddText(string text, Vector3 at, Color color, bool big)
        {
            // Соседние числа расходятся, чтобы не ложиться друг на друга
            _textSpread = (_textSpread + 1) % 4;
            at += _camera.transform.right * (_textSpread - 1.5f) * 0.45f + Vector3.up * (_textSpread % 2) * 0.3f;
            Texts.Add(new FloatingText { Text = text, Position = at, Color = color, Big = big });
        }

        private void AddFlash(Transform t, Vector3 at, float life, Vector3 from, Vector3 to)
        {
            t.localPosition = at;
            t.localScale = from;
            _flashes.Add(new Flash { T = t, Life = life, From = from, To = to, Start = t.localRotation });
        }

        private void AddFoe(SkirmishFoe f)
        {
            var a = new FoeActor { Foe = f, Root = SkirmishModels.Foe(f, _root, _mats), Phase = f.Id * 1.7f, Arrive = Started ? 0f : 1f };
            a.Horse = a.Root.GetComponentInChildren<RiderFigure>();
            a.Model = a.Root.GetComponent<FoeModel>();
            if (a.Model != null) a.Model.StandOn(_map.StandHeight);
            a.From = f.Position;
            float top = a.Root.position.y;
            foreach (Renderer part in a.Root.GetComponentsInChildren<Renderer>())
            {
                if (part.name == "Глаза") { a.Eyes = part; continue; }
                a.Body.Add(part);
                top = Mathf.Max(top, part.bounds.max.y);
            }
            a.Top = Mathf.Max(2.7f, top - a.Root.position.y + 0.2f);
            a.Mark = SkirmishModels.Arc("Замах", _root, _mats, f.Reach + Skirmish.FoeReachSlack - 0.08f, f.Reach + Skirmish.FoeReachSlack, Skirmish.FoeArc, SkirmishModels.Danger);
            a.Fill = SkirmishModels.Arc("Замах растёт", _root, _mats, f.Reach + Skirmish.FoeReachSlack - 0.45f, f.Reach + Skirmish.FoeReachSlack, Skirmish.FoeArc, SkirmishModels.Danger);
            a.Now = SkirmishModels.Arc("Пора закрыться", _root, _mats, f.Reach + Skirmish.FoeReachSlack - 0.45f, f.Reach + Skirmish.FoeReachSlack, Skirmish.FoeArc, SkirmishModels.Gold);
            foreach (Transform t in new[] { a.Mark, a.Fill, a.Now }) t.gameObject.SetActive(false);
            _foes.Add(a);
        }

        // ==================================================================
        // Фигуры
        // ==================================================================

        private Vector3 Ground(WorldPoint p) { return new Vector3(p.X, _map.StandHeight(p.X, p.Z), p.Z); }

        private void Show(float dt)
        {
            HurtFlash = Mathf.MoveTowards(HurtFlash, Skirmish.HeroHealth < Skirmish.HeroMaxHealth * 0.25f ? 0.45f : 0f, dt * 1.8f);
            TiredFlash = Mathf.MoveTowards(TiredFlash, 0f, dt * 2f);
            _shake = Mathf.MoveTowards(_shake, 0f, dt * 0.9f);
            if (Skirmish.Action != HeroAction.Attack) _trailPending = false;
            ShowHero(dt);
            foreach (FoeActor a in _foes) ShowFoe(a, dt);
            ShowBolts();
            for (int i = Texts.Count - 1; i >= 0; i--)
                if ((Texts[i].Age += dt) > 0.9f) Texts.RemoveAt(i);
            for (int i = _flashes.Count - 1; i >= 0; i--)
            {
                Flash f = _flashes[i];
                f.Age += dt;
                float t = f.Age / f.Life;
                if (t >= 1f) { Destroy(f.T.gameObject); _flashes.RemoveAt(i); continue; }
                f.T.localScale = Vector3.Lerp(f.From, f.To, 1f - (1f - t) * (1f - t));
                f.T.localRotation = f.Start * Quaternion.Slerp(Quaternion.identity, f.Turn, t);
            }
        }

        /// <summary>Заряды посоха и стрелы: вылетают из оружия и за первые метры выходят на свою линию.</summary>
        private void ShowBolts()
        {
            foreach (SkirmishBolt b in Skirmish.Bolts)
            {
                Vector3 path = Ground(b.Position) + Vector3.up * 1.2f;
                Transform t;
                if (!_bolts.TryGetValue(b, out t))
                {
                    _bolts[b] = t = b.IsArrow ? SkirmishModels.Arrow(_root, _mats, b.Big) : SkirmishModels.Bolt(b.Big, _root, _mats);
                    Vector3 muzzle = _hero.ShotFrom(b.IsArrow);
                    _boltFrom[b] = _root.InverseTransformPoint(muzzle) - path;
                }
                float flown = b.Style.Reach + 1f - b.Left;
                t.localPosition = path + _boltFrom[b] * (1f - Mathf.Clamp01(flown / 4f));
                t.localRotation = Quaternion.Euler(0f, b.Heading, 0f);
            }
            _goneBolts.Clear();
            foreach (SkirmishBolt b in _bolts.Keys) if (!Skirmish.Bolts.Contains(b)) _goneBolts.Add(b);
            foreach (SkirmishBolt b in _goneBolts)
            {
                Destroy(_bolts[b].gameObject);
                _bolts.Remove(b);
                _boltFrom.Remove(b);
            }
        }

        private void ShowHero(float dt)
        {
            Skirmish k = Skirmish;
            Transform t = _hero.transform;
            t.localPosition = Ground(k.HeroPosition);
            t.localRotation = Quaternion.Euler(0f, k.HeroHeading, 0f);
            _hero.Crouch = k.Action == HeroAction.Dodge && !_hero.HasModel ? 0.65f * Mathf.Sin(Mathf.Clamp01(k.ActionTime / Skirmish.DodgeTime) * Mathf.PI) : 0f;
            _hero.Animate(k.Action == HeroAction.Free || k.Shooting && k.Action == HeroAction.Attack ? k.HeroSpeed : 0f, false, dt);
            if (_hero.HasModel)
            {
                float turn = k.HeroHeading * Mathf.Deg2Rad, dx = k.HeroPosition.X - _heroWas.X, dz = k.HeroPosition.Z - _heroWas.Z, per = dt > 0f ? 1f / dt : 0f;
                _hero.Drift((dx * Mathf.Cos(turn) - dz * Mathf.Sin(turn)) * per, (dx * Mathf.Sin(turn) + dz * Mathf.Cos(turn)) * per);
                _hero.Fight(k, k.Style.Kind == WeaponKind.Bow ? BattleFigure.ModelShotTime : BattleFigure.ModelHitTime);
            }
            _heroWas = k.HeroPosition;
            // Копьё держим остриём вперёд, что бы ни делали руки; меч и посох почти стоймя
            WeaponKind kind = k.Style.Kind;
            float rest = kind == WeaponKind.Staff ? -78f : kind == WeaponKind.Sword || kind == WeaponKind.Axe ? -42f : -14f;
            float spearPitch = rest, spearYaw = 0f, roll = 0f;
            _hero.Hand[0].localRotation = _hero.Hand[1].localRotation = Quaternion.identity;
            _flask.gameObject.SetActive(k.Action == HeroAction.Drink);
            _shield.gameObject.SetActive(k.Blocking);
            _shield.localPosition = t.localPosition;
            _shield.localRotation = t.localRotation;

            switch (k.Action)
            {
                case HeroAction.Attack:
                {
                    bool finisher = k.ComboStep == 2;
                    float u = Mathf.Clamp01(k.ActionTime / k.SwingTime);
                    if (kind == WeaponKind.Bow && k.Shooting) { DrawBow(k, u); break; }
                    // Замах — первая четверть, удар — до половины, дальше возврат
                    float swing = u < 0.25f ? Mathf.Lerp(0f, -1f, u / 0.25f) : u < 0.5f ? Mathf.Lerp(-1f, 1f, (u - 0.25f) / 0.25f) : Mathf.Lerp(1f, 0f, (u - 0.5f) / 0.5f);
                    float side = k.ComboStep == 1 ? -1f : 1f;
                    if (_trailPending && k.ActionTime >= k.SwingHitAt - 0.05f)
                    {
                        _trailPending = false;
                        if (kind != WeaponKind.Staff) ShowTrail(k.ComboStep);
                    }
                    if (kind == WeaponKind.Staff)
                    {
                        // Замах назад и толчок навершием вперёд, ноги свободны
                        float push = Mathf.Max(0f, swing);
                        Arm(1, -70f - (finisher ? 45f : 15f) * Mathf.Max(0f, -swing) - 15f * push, -28f + 20f * push, 0f);
                        if (finisher) Arm(0, -80f, -30f, 0f);
                        spearPitch = rest + (swing > 0f ? 62f * swing : 14f * swing);
                        _hero.Torso.localRotation = Quaternion.Euler(4f + 10f * swing, 14f * swing, 0f);
                        break;
                    }
                    // Выпад: левая нога вперёд, правая толкает
                    float lunge = Mathf.Sin(u * Mathf.PI) * (finisher ? 1f : 0.7f);
                    _hero.Thigh[0].localRotation = Quaternion.Euler(-48f * lunge, 0f, 0f);
                    _hero.Shin[0].localRotation = Quaternion.Euler(42f * lunge, 0f, 0f);
                    _hero.Thigh[1].localRotation = Quaternion.Euler(30f * lunge, 0f, 0f);
                    _hero.Shin[1].localRotation = Quaternion.Euler(16f * lunge, 0f, 0f);
                    _hero.Hips.localPosition += Vector3.down * 0.13f * lunge;
                    if (finisher)
                    {
                        Arm(1, -105f + swing * 55f, -20f, 0f);
                        spearPitch = -40f + swing * 60f;
                        _hero.Torso.localRotation = Quaternion.Euler(8f + swing * 20f, 0f, 0f);
                    }
                    else
                    {
                        Arm(1, -62f, -18f, 0f);
                        spearPitch = 0f;
                        spearYaw = -swing * side * (kind == WeaponKind.Sword ? 105f : 80f);
                        if (kind == WeaponKind.Axe) roll = -90f * side * Mathf.Clamp01(Mathf.Sin(u * Mathf.PI) * 3f); // лезвием по ходу удара
                        _hero.Torso.localRotation = Quaternion.Euler(8f, -swing * side * 45f, 0f);
                    }
                    break;
                }
                case HeroAction.Dodge:
                {
                    float u = Mathf.Clamp01(k.ActionTime / Skirmish.DodgeTime);
                    float lean = _hero.Knows("Dodge") ? 0f : Mathf.Sin(u * Mathf.PI);
                    t.localRotation *= Quaternion.Euler(lean * 18f, 0f, 0f);
                    break;
                }
                case HeroAction.Wave:
                {
                    float raise = Mathf.Sin(Mathf.Clamp01(k.ActionTime / Skirmish.WaveTime) * Mathf.PI);
                    Arm(1, -160f * raise, -10f, 10f);
                    Arm(0, -160f * raise, -10f, -10f);
                    spearPitch = Mathf.Lerp(rest, -84f, raise);
                }
                    break;
                case HeroAction.Drink:
                {
                    // Пьёт свободной рукой: лук держат в левой, остальное в правой
                    int free = kind == WeaponKind.Bow ? 1 : 0;
                    float raise = Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01(k.ActionTime / Skirmish.DrinkTime) * Mathf.PI) * 1.8f);
                    Arm(free, -62f * raise, -128f * raise, (free == 0 ? -1f : 1f) * 48f * raise); // локоть в сторону, чтобы спина не закрывала фляжку
                    _hero.Head.localRotation = Quaternion.Euler(-16f * raise, 0f, 0f);
                    _flask.position = _hero.Hand[free].position + t.right * (free == 0 ? -0.08f : 0.08f) + Vector3.up * 0.08f;
                    _flask.rotation = t.rotation * Quaternion.Euler(-60f * raise, 0f, 0f);
                    break;
                }
                case HeroAction.Stagger:
                    if (!_hero.HasModel) t.localRotation *= Quaternion.Euler(-14f * Mathf.Sin(Mathf.Clamp01(k.ActionTime / 0.32f) * Mathf.PI), 0f, 0f);
                    break;
                case HeroAction.Down:
                {
                    float u = Mathf.SmoothStep(0f, 1f, _sinceEnd / 0.7f);
                    if (_hero.HasModel) break; // падает сама
                    t.localRotation *= Quaternion.Euler(-86f * u, 0f, 0f);
                    spearPitch = Mathf.Lerp(rest, -90f, u); // оружие ложится вдоль тела
                    t.localPosition += Vector3.up * 0.25f * u;
                    break;
                }
                default:
                    if (k.Blocking)
                    {
                        // Древко или клинок поперёк тела, обе руки впереди
                        Arm(1, -58f, -40f, -6f);
                        Arm(0, -58f, -40f, 6f);
                        spearPitch = -18f;
                        spearYaw = kind == WeaponKind.Sword || kind == WeaponKind.Axe ? -65f : -90f;
                    }
                    break;
            }
            // Лук стоит стоймя в левой руке, остальное оружие смотрит остриём туда, куда повернули правую
            if (kind == WeaponKind.Bow) _hero.Hand[0].rotation = t.rotation * Quaternion.Euler(k.Action == HeroAction.Down ? spearPitch : 0f, 0f, 0f);
            else _hero.Hand[1].rotation = t.rotation * Quaternion.Euler(spearPitch, spearYaw, roll);
        }

        /// <summary>Выстрел: левая рука вперёд, правая тянет тетиву к плечу и отпускает.</summary>
        private void DrawBow(Skirmish k, float u)
        {
            float loose = k.SwingHitAt / k.SwingTime;
            float pull = u < loose ? Mathf.SmoothStep(0f, 1f, u / loose) : Mathf.Lerp(0.6f, 0f, (u - loose) / (1f - loose));
            float raise = Mathf.Sin(Mathf.Clamp01(u * 1.15f) * Mathf.PI);
            Arm(0, -86f * Mathf.Clamp01(raise * 2f), -4f, 0f);
            Arm(1, -80f * Mathf.Clamp01(raise * 2f), -20f - 95f * pull, 4f + 22f * pull);
            _hero.Torso.localRotation = Quaternion.Euler(4f, 14f * pull, 0f);
        }

        private void Arm(int side, float shoulder, float elbow, float spread)
        {
            _hero.UpperArm[side].localRotation = Quaternion.Euler(shoulder, 0f, spread);
            _hero.Forearm[side].localRotation = Quaternion.Euler(elbow, 0f, 0f);
        }

        private void ShowFoe(FoeActor a, float dt)
        {
            SkirmishFoe f = a.Foe;
            if (!a.Root.gameObject.activeSelf) return;
            a.Flinch = Mathf.MoveTowards(a.Flinch, 0f, dt * 5f);
            a.Arrive = Mathf.MoveTowards(a.Arrive, 1f, dt * 1.6f);
            a.Phase += dt * (f.Moving > 0.3f ? 4f + f.Moving * 1.6f : 1.6f);
            bool floats = f.Flanks;
            float bob = floats ? 0.18f + 0.12f * Mathf.Sin(a.Phase * 0.5f) : Mathf.Abs(Mathf.Sin(a.Phase)) * (f.Moving > 0.3f ? 0.16f : 0.03f);
            float pitch = 0f, forward = 0f, sink = 0f;
            // Вблизи бросок короче, чтобы враг не влетал в героя
            float room = Mathf.Clamp01((f.Position.DistanceTo(Skirmish.HeroPosition) - 0.9f) / 1.5f);
            bool strikes = f.Action == FoeAction.Windup, now = strikes && Skirmish.ParryCue(f);
            a.Mark.gameObject.SetActive(strikes);
            a.Fill.gameObject.SetActive(strikes && !now);
            a.Now.gameObject.SetActive(now);
            switch (f.Action)
            {
                case FoeAction.Windup:
                {
                    float u = Mathf.Clamp01(f.ActionTime / f.WindupTime);
                    pitch = -24f * u;
                    forward = -0.35f * u;
                    foreach (Transform t in new[] { a.Mark, a.Fill, a.Now })
                    {
                        t.localPosition = Ground(f.Position) + Vector3.up * 0.12f;
                        t.localRotation = Quaternion.Euler(0f, f.Heading, 0f);
                    }
                    a.Fill.localScale = a.Now.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, u); // дошла до края — удар
                    break;
                }
                case FoeAction.Recover:
                {
                    float u = Mathf.Clamp01(1f - f.ActionTime / 0.35f);
                    pitch = Mathf.Lerp(12f, 34f, room) * u;
                    forward = 0.9f * room * u;
                    break;
                }
                case FoeAction.Stagger:
                    pitch = -16f;
                    break;
                case FoeAction.Dead:
                    pitch = -85f * Mathf.Clamp01(f.ActionTime / 0.35f);
                    sink = Mathf.Max(0f, f.ActionTime - (a.Model != null ? Mathf.Max(0.9f, a.Model.Build.Fall + 0.2f) : 0.9f)) * 1.2f; // не раньше, чем лёг
                    bob = 0f;
                    f.ActionTime += Skirmish.Outcome == SkirmishOutcome.InProgress ? 0f : dt;
                    if (sink > 1.6f) a.Root.gameObject.SetActive(false);
                    break;
            }
            Quaternion facing = Quaternion.Euler(0f, f.Heading, 0f);
            if (a.Model != null)
            {
                // Наклоны и подскоки уже есть в движениях модели, от кода остаётся бросок вперёд
                if (f.Action == FoeAction.Windup) forward = 0.9f * room * PoseModel(a);
                else PoseModel(a);
                Track(a, facing, dt);
                a.Model.Move(a.Flow.magnitude, dt, f.IsAlive && a.Arrive >= 1f, a.Side, a.Back);
                a.Root.localPosition = Ground(f.Position) + facing * Vector3.forward * forward - Vector3.up * (sink + (1f - a.Arrive) * 2.2f);
                a.Root.localRotation = f.IsAlive ? facing : FoeModel.LieOn(a.Model.Build, Ground(f.Position), facing, _map.StandHeight, f.ActionTime, a.Root.lossyScale.y);
                return;
            }
            a.Root.localPosition = Ground(f.Position) + facing * Vector3.forward * forward + Vector3.up * (bob - sink - (1f - a.Arrive) * 2.2f);
            if (a.Horse != null && f.IsAlive) a.Horse.Animate(f.Moving, dt);
            a.Root.localRotation = facing * Quaternion.Euler(pitch - a.Flinch * 14f, 0f, Mathf.Sin(a.Phase) * 3f);
        }

        /// <summary>
        /// Куда и как быстро враг идёт сам: толчок от удара шагом не считается. Ход сглажен, а вбок и прямо меняются с запасом,
        /// иначе на краю круга, где враги то подходят, то обходят, ноги дёргались бы каждый кадр.
        /// </summary>
        private static void Track(FoeActor a, Quaternion facing, float dt)
        {
            SkirmishFoe f = a.Foe;
            var step = new Vector3(f.Position.X - a.From.X, 0f, f.Position.Z - a.From.Z);
            a.From = f.Position;
            if (f.Action != FoeAction.Approach || f.Moving < 0.3f)
            {
                a.Flow = Vector3.zero;
                a.Side = 0f;
                a.Back = false;
                return;
            }
            if (dt <= 0f || step.sqrMagnitude < 1e-8f) return; // время остановлено на сильном ударе
            Vector3 pace = Vector3.ClampMagnitude(step / dt, f.Moving);
            a.Flow = a.Flow == Vector3.zero ? pace : Vector3.Lerp(a.Flow, pace, 1f - Mathf.Exp(-8f * dt)); // с места враг трогается сразу в полную скорость
            float across = Vector3.Dot(a.Flow, facing * Vector3.right);
            a.Side = Mathf.Abs(across) < (a.Side != 0f ? 0.55f : 0.8f) * a.Flow.magnitude ? 0f : across;
            a.Back = a.Side == 0f && Vector3.Dot(a.Flow, facing * Vector3.forward) < (a.Back ? -0.3f : -0.8f);
        }

        /// <summary>Запустить движение готовой модели, когда враг сменил действие. Возвращает, насколько начался бросок.</summary>
        private static float PoseModel(FoeActor a)
        {
            SkirmishFoe f = a.Foe;
            bool changed = f.Action != a.Was, struck = a.Struck;
            a.Was = f.Action;
            a.Struck = false;
            if (f.Action == FoeAction.Windup)
            {
                if (changed) a.Model.Attack(); // удар, который не сбил замах, движение не прерывает
                return a.Model.Windup(f.ActionTime, f.WindupTime);
            }
            a.Model.Release();
            if (f.Action == FoeAction.Dead) { if (changed) a.Model.Die(); }
            else if (struck || changed && f.Action == FoeAction.Stagger) a.Model.Hit();
            return 0f;
        }

        private void PlaceCamera(float dt)
        {
            Vector3 focus = Ground(Skirmish.HeroPosition) + Vector3.up * 1.45f;
            _rig.Follow(false, Skirmish.HeroSpeed, dt);
            if (_shake > 0f) focus += Random.insideUnitSphere * _shake * 0.35f;
            _rig.Place(_camera, focus, _map.GroundHeight, dt);

            // Враг между камерой и героем становится сквозным, как деревья
            Vector3 eye = _camera.transform.position;
            Vector3 line = focus - eye;
            foreach (FoeActor a in _foes)
            {
                Vector3 to = a.Root.position + Vector3.up * 1.2f - eye;
                float along = Vector3.Dot(to, line) / Mathf.Max(0.01f, line.sqrMagnitude);
                float aside = (to - line * Mathf.Clamp01(along)).magnitude;
                bool through = along < 0.9f && aside < 3f;
                Material m = through ? _mats.Forest : _mats.Lit;
                bool hidden = along < 0.65f && aside < 1.5f; // у самой камеры прячем целиком
                foreach (Renderer part in a.Body)
                {
                    if (part.sharedMaterial == _mats.Lit || part.sharedMaterial == _mats.Forest) part.sharedMaterial = m; // у готовых моделей материалы свои
                    part.enabled = !hidden;
                }
                a.Through = a.Model != null ? hidden : through; // готовая модель сквозной не бывает
                if (a.Eyes != null) a.Eyes.enabled = !through;
            }
        }

        /// <summary>Раненые враги: над ними интерфейс рисует полоску здоровья.</summary>
        public IEnumerable<KeyValuePair<Vector3, float>> FoeHealth()
        {
            foreach (FoeActor a in _foes)
                if (a.Foe.IsAlive && a.Foe.Health < a.Foe.MaxHealth && !a.Through)
                    yield return new KeyValuePair<Vector3, float>(a.Root.position + Vector3.up * a.Top, a.Foe.Health / a.Foe.MaxHealth);
        }

        /// <summary>Что игроку надо знать о враге прямо сейчас.</summary>
        public struct Cue
        {
            public Vector3 Head;    // над головой врага
            public bool Strikes;    // замахнулся; иначе открыт для ударов
            public bool Now;        // пора закрываться
            public float Turn;      // куда от взгляда камеры, градусы: 0 впереди, 90 справа, 180 за спиной
        }

        public IEnumerable<Cue> Cues()
        {
            foreach (FoeActor a in _foes)
            {
                bool strikes = a.Foe.Action == FoeAction.Windup;
                if (!strikes && !Skirmish.IsOpen(a.Foe)) continue;
                Vector3 to = Ground(a.Foe.Position) - _hero.transform.position;
                yield return new Cue
                {
                    Head = a.Root.position + Vector3.up * (a.Top + 0.35f), Strikes = strikes, Now = strikes && Skirmish.ParryCue(a.Foe),
                    Turn = Mathf.DeltaAngle(_rig.Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg)
                };
            }
        }

        /// <summary>Точка мира в координатах интерфейса.</summary>
        public bool ToGui(Vector3 world, out Vector2 gui)
        {
            Vector3 s = _camera.WorldToScreenPoint(world);
            gui = new Vector2(s.x / UI.Ui.Scale, (Screen.height - s.y) / UI.Ui.Scale);
            return s.z > 0.5f;
        }
    }
}
