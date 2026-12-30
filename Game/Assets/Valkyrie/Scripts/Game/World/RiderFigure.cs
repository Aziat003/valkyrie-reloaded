using UnityEngine;

namespace Valkyrie.Game.World
{
    /// <summary>Анимация коня кодом: шаг, рысь, галоп, дыхание на месте.</summary>
    public class RiderFigure : MonoBehaviour
    {
        public Transform Body;
        public Transform Head;
        public Transform Tail;
        public Transform Saddle; // сюда садится герой
        public readonly Transform[] Legs = new Transform[4]; // передние 0 и 1, задние 2 и 3

        private Animator _animator; // у готовой модели; у коня из кода пусто
        private float _phase;
        private float _speed;

        /// <summary>Готовая модель вместо коня из кода. Всадник сидит на её точке Saddle и качается вместе со спиной.</summary>
        public void UseModel(Transform model)
        {
            _animator = model.GetComponentInChildren<Animator>();
            if (_animator != null) _animator.applyRootMotion = false;
            Body = model;
            Saddle = new GameObject("Седло").transform;
            Transform at = model;
            foreach (Transform t in model.GetComponentsInChildren<Transform>())
            {
                if (t.name == "Saddle") at = t;
                if (t.name == "ReinGrip") { _rein = t; _reinRest = t.localPosition; }
                int side = t.name == "StirrupL" ? 0 : t.name == "StirrupR" ? 1 : -1;
                if (side >= 0) { _stirrup[side] = t; _stirrupRest[side] = t.localPosition; }
            }
            Saddle.SetPositionAndRotation(at.position, transform.rotation);
            Saddle.SetParent(at, true); // с прежним поворотом и размером, как бы ни была повёрнута кость
            if (at == model) Saddle.localPosition = new Vector3(0f, 1.80f, -0.05f);
        }

        // Поводья: у готового коня это кость ReinGrip, где сходятся концы. Пока всадник держит повод, она в его левой кисти, иначе лежит на луке седла
        private Transform _rein;
        private Vector3 _reinRest;
        // Стремена StirrupL и StirrupR поднимаются к стопам всадника: конь один, а ноги у всех разной длины
        private readonly Transform[] _stirrup = new Transform[2];
        private readonly Vector3[] _stirrupRest = new Vector3[2];
        private HeroFigure _rider;
        private int _seated = -1;

        private void LateUpdate()
        {
            if (_rein == null && _stirrup[0] == null && _stirrup[1] == null) return;
            if (_seated != Saddle.childCount || _rider == null && _seated > 0)
            {
                _seated = Saddle.childCount;
                _rider = Saddle.GetComponentInChildren<HeroFigure>();
            }
            Hold(_rein, _rider != null ? _rider.ReinHand : null, _reinRest);
            for (int i = 0; i < 2; i++) Hold(_stirrup[i], _rider != null ? _rider.Tread(i) : null, _stirrupRest[i]);
        }

        /// <summary>Только по положению: поворот остаётся от седла.</summary>
        private static void Hold(Transform part, Transform at, Vector3 rest)
        {
            if (part == null) return;
            if (at != null) part.position = at.position;
            else part.localPosition = rest;
        }

        /// <summary>speed — метры в секунду.</summary>
        public void Animate(float speed, float dt)
        {
            _speed = Mathf.Lerp(_speed, speed, 1f - Mathf.Exp(-8f * dt));
            if (Legs[0] == null)
            {
                if (_animator == null) return;
                _animator.SetFloat("Speed", _speed);
                _animator.speed = Time.deltaTime > 0f ? dt / Time.deltaTime : 1f; // битву можно ускорить
                return;
            }
            float gait = Mathf.Clamp01(_speed / 17f);
            _phase += dt * (_speed > 0.2f ? 5f + _speed * 0.75f : 0f);
            float swing = Mathf.Clamp01(_speed / 3f) * Mathf.Lerp(22f, 42f, gait);
            bool gallop = gait > 0.75f;
            for (int i = 0; i < 4; i++)
            {
                // На рыси ноги идут по диагонали, в галопе передние и задние парами
                float offset = gallop ? (i < 2 ? 0f : Mathf.PI * 0.8f) + (i % 2) * 0.5f : (i == 0 || i == 3 ? 0f : Mathf.PI);
                Legs[i].localRotation = Quaternion.Euler(Mathf.Sin(_phase + offset) * swing, 0f, 0f);
            }
            float bob = Mathf.Abs(Mathf.Sin(_phase)) * 0.14f * Mathf.Clamp01(_speed / 6f);
            Body.localPosition = new Vector3(0f, bob, 0f);
            Body.localRotation = Quaternion.Euler(gallop ? Mathf.Sin(_phase + 0.6f) * 4f : 0f, 0f, 0f);
            Head.localRotation = Quaternion.Euler(Mathf.Sin(_phase + 0.9f) * 5f * gait + gait * 12f + Mathf.Sin(Time.time * 0.9f) * 2f, 0f, 0f);
            Tail.localRotation = Quaternion.Euler(gait * 45f, Mathf.Sin(Time.time * 1.7f) * 8f, 0f);
        }
    }
}
