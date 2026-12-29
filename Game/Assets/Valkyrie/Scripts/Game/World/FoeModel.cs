using UnityEngine;

namespace Valkyrie.Game.World
{
    /// <summary>
    /// Готовая модель врага на карте и в личном бою: шаг под скорость, замах, вздрагивание, падение.
    /// Аниматор как у моделей битвы: Speed, Attack, Hit, Die; удар достаёт на половине клипа Attack.
    /// </summary>
    public class FoeModel : ReadyModel
    {
        /// <summary>На какие скорости, м/с, сделаны шаг и бег. Между ними клипы не смешиваем: ступни бы скользили.</summary>
        private const float WalkSpeed = 2.2f, RunSpeed = 7f, RunFrom = 3.5f;
        private const float PlantDistance = 22f; // дальше ступни под склон не подгоняем: не видно

        private Animator _animator;
        private FootPlant _feet;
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

        /// <summary>Шаг или бег и во сколько раз быстрее играть клип, чтобы ступни не скользили. Возвращает значение для Speed.</summary>
        public static float Gait(float speed, float scale, out float rate)
        {
            speed /= Mathf.Max(0.01f, scale);
            float clip = speed < RunFrom ? WalkSpeed : RunSpeed;
            rate = speed < 0.3f ? 1f : speed / clip;
            return speed < 0.3f ? 0f : clip;
        }

        /// <summary>Ставить ступни на неровную землю этой высоты.</summary>
        public void StandOn(System.Func<float, float, float> ground)
        {
            if (_animator == null) return;
            _feet = gameObject.AddComponent<FootPlant>();
            if (_feet.Bind(_animator)) _feet.Ground = ground;
        }

        /// <summary>Каждый кадр: скорость по земле и время, которое прошло в игре (на паузе ноль). planted — стоит на земле, а не падает и не встаёт из неё.</summary>
        public void Move(float speed, float dt, bool planted = true)
        {
            if (_animator == null) return;
            float pace, gait = Gait(speed, transform.lossyScale.y, out pace);
            _animator.SetFloat("Speed", gait, 0.1f, dt);
            _animator.speed = Time.deltaTime > 0f ? dt / Time.deltaTime * _rate * pace : 0f;
            if (_feet == null) return;
            Camera eye = Camera.main;
            _feet.Planted = planted;
            _feet.Held = dt <= 0f;
            _feet.enabled = eye == null || (eye.transform.position - transform.position).sqrMagnitude < PlantDistance * PlantDistance;
        }

        /// <summary>Замереть на паузе. Дальше поведёт первый же Move.</summary>
        public void Freeze()
        {
            if (_animator != null) _animator.speed = 0f;
            if (_feet != null) _feet.Held = true;
        }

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
