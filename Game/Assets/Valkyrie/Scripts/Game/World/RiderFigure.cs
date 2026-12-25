using UnityEngine;

namespace Valkyrie.Game.World
{
    /// <summary>Анимация всадника кодом: шаг, рысь, галоп, дыхание на месте.</summary>
    public class RiderFigure : MonoBehaviour
    {
        public Transform Body;
        public Transform Head;
        public Transform Tail;
        public Transform Cloak;
        public readonly Transform[] Legs = new Transform[4]; // передние 0 и 1, задние 2 и 3

        private float _phase;
        private float _speed;

        /// <summary>speed — метры в секунду.</summary>
        public void Animate(float speed, float dt)
        {
            _speed = Mathf.Lerp(_speed, speed, 1f - Mathf.Exp(-8f * dt));
            float gait = Mathf.Clamp01(_speed / 14f);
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
            Cloak.localRotation = Quaternion.Euler(gait * 42f + Mathf.Sin(Time.time * 5f) * (2f + 6f * gait), 0f, 0f);
        }
    }
}
