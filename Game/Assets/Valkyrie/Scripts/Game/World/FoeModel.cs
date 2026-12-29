using UnityEngine;

namespace Valkyrie.Game.World
{
    /// <summary>
    /// Готовая модель врага на карте и в личном бою: шаг под скорость, замах, вздрагивание, падение.
    /// Аниматор как у моделей битвы: Speed, Attack, Hit, Die; удар достаёт на половине клипа Attack.
    /// </summary>
    public class FoeModel : ReadyModel
    {
        /// <summary>На эту скорость, м/с, сделан бег. Быстрее ноги двигаются чаще, иначе ступни скользят.</summary>
        private const float RunSpeed = 4.08f;

        private Animator _animator;
        private float _hitMoment, _rate = 1f;

        /// <summary>Модель Resources/Models/&lt;id&gt; под пустым объектом, чтобы размер фигуры задавали снаружи. null, если её нет.</summary>
        public static Transform Create(string id, Transform parent, float rnd)
        {
            GameObject prefab = Resources.Load<GameObject>("Models/" + id);
            if (prefab == null) return null;
            var root = new GameObject("Модель " + id);
            root.transform.SetParent(parent, false);
            var model = root.AddComponent<FoeModel>();
            Instantiate(prefab, root.transform, false);
            model._animator = root.GetComponentInChildren<Animator>();
            if (model._animator == null) return root.transform;
            model._animator.applyRootMotion = false;
            model._animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            model._animator.keepAnimatorStateOnDisable = true; // иначе спрятанный и вновь показанный мир собьёт всех на первый кадр
            model._animator.Play(0, 0, rnd); // стая не дышит в лад
            model._hitMoment = HitMoment(model._animator);
            return root.transform;
        }

        /// <summary>Через сколько секунд удар достаёт врага.</summary>
        public static float HitMoment(Animator animator)
        {
            if (animator.runtimeAnimatorController != null)
                foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
                    if (clip.name.Contains("Attack")) return clip.length * 0.5f;
            return 0.25f;
        }

        /// <summary>Во сколько раз ускорить бег, чтобы ступни не скользили.</summary>
        public static float Pace(float speed, float scale) { return Mathf.Max(1f, speed / (RunSpeed * Mathf.Max(0.01f, scale))); }

        /// <summary>Каждый кадр: скорость по земле и время, которое прошло в игре (на паузе ноль).</summary>
        public void Move(float speed, float dt)
        {
            if (_animator == null) return;
            float scale = transform.lossyScale.y;
            _animator.SetFloat("Speed", speed / scale, 0.1f, dt);
            _animator.speed = Time.deltaTime > 0f ? dt / Time.deltaTime * _rate * Pace(speed, scale) : 0f;
        }

        /// <summary>Замереть на паузе. Дальше поведёт первый же Move.</summary>
        public void Freeze() { if (_animator != null) _animator.speed = 0f; }

        /// <summary>
        /// Замах длиной windup, прошло time. Лапа отводится медленно, а бьёт в полную скорость, и касание приходится на конец замаха.
        /// Возвращает, насколько начался бросок: 0–1.
        /// </summary>
        public float Windup(float time, float windup)
        {
            float blow = _hitMoment * 0.6f, slow = Mathf.Max(0.01f, windup - blow);
            _rate = time < slow ? (_hitMoment - blow) / slow : 1f;
            return Mathf.Clamp01((time - slow) / Mathf.Max(0.01f, blow));
        }

        public void Attack() { Fire("Attack"); }
        public void Hit() { Fire("Hit"); }
        public void Die() { Fire("Die"); }

        /// <summary>Замах кончился или сбит: время снова идёт как обычно.</summary>
        public void Release() { _rate = 1f; }

        private void Fire(string name)
        {
            if (_animator == null) return;
            // Старый удар не должен поднять павшего
            _animator.ResetTrigger("Attack");
            _animator.ResetTrigger("Hit");
            _animator.SetTrigger(name);
        }
    }
}
