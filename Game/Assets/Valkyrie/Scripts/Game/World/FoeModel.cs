using UnityEngine;

namespace Valkyrie.Game.World
{
    /// <summary>
    /// Готовая модель врага на карте и в личном бою: шаг под скорость, замах, вздрагивание, падение.
    /// Аниматор как у моделей битвы: Speed, Attack, Hit, Die; удар достаёт на половине клипа Attack.
    /// </summary>
    public class FoeModel : ReadyModel
    {
        private const float MaxPace = 1.8f; // чаще этого ноги мельтешат: лучше немного скользить
        private const float PlantDistance = 22f; // дальше ступни под склон не подгоняем: не видно

        private Animator _animator;
        /// <summary>Числа этой модели.</summary>
        public FoeBuild Build { get; private set; }
        private FootPlant _feet;
        private float _hitMoment, _rate = 1f;
        private float _gait;
        private bool _backs;     // умеет пятиться: клип StepBack, в дереве Speed он со знаком минус
        private bool _sidesteps; // умеет шагать боком: параметр Side, минус влево

        /// <summary>Модель Resources/Models/&lt;id&gt; под пустым объектом, чтобы размер фигуры задавали снаружи. null, если её нет.</summary>
        public static Transform Create(string id, Transform parent, float rnd)
        {
            GameObject prefab = Resources.Load<GameObject>("Models/" + id);
            if (prefab == null) return null;
            var root = new GameObject("Модель " + id);
            root.transform.SetParent(parent, false);
            var model = root.AddComponent<FoeModel>();
            model.Build = FoeBuild.For(id);
            SkinLight.Apply(Instantiate(prefab, root.transform, false).transform);
            model._animator = root.GetComponentInChildren<Animator>();
            if (model._animator == null) return root.transform;
            model._animator.applyRootMotion = false;
            model._animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            model._animator.keepAnimatorStateOnDisable = true; // иначе спрятанный и вновь показанный мир собьёт всех на первый кадр
            model._animator.Play(0, 0, rnd); // стая не дышит в лад
            model._hitMoment = HitMoment(model._animator, model.Build);
            foreach (AnimatorControllerParameter p in model._animator.parameters) if (p.name == "Side") model._sidesteps = true;
            if (model._animator.runtimeAnimatorController != null)
                foreach (AnimationClip clip in model._animator.runtimeAnimatorController.animationClips) if (clip.name.Contains("StepBack")) model._backs = true;
            return root.transform;
        }

        /// <summary>Через сколько секунд удар достаёт врага.</summary>
        public static float HitMoment(Animator animator, FoeBuild build)
        {
            if (build.HitAt > 0f) return build.HitAt;
            if (animator.runtimeAnimatorController != null)
                foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
                    if (clip.name.Contains("Attack")) return clip.length * 0.5f;
            return 0.25f;
        }

        /// <summary>Шаг или бег и во сколько раз быстрее играть клип, чтобы ступни не скользили. Возвращает значение для Speed.</summary>
        public static float Gait(FoeBuild build, float speed, float scale, out float rate, float last = 0f)
        {
            speed /= Mathf.Max(0.01f, scale);
            // last — прежнее значение. Назад переходит с запасом: на скорости у границы ноги не мечутся между шагом и бегом
            float clip = speed < build.RunFrom * (last > build.Walk ? 0.8f : 1f) ? build.Walk : build.Run;
            if (build.Dash > 0f && speed >= build.DashFrom * (last > build.Run ? 0.8f : 1f)) clip = build.Dash;
            rate = speed < 0.3f ? 1f : Mathf.Min(MaxPace, speed / clip);
            return speed < 0.3f ? 0f : clip;
        }

        /// <summary>Ставить ступни на неровную землю этой высоты.</summary>
        public void StandOn(System.Func<float, float, float> ground)
        {
            if (_animator == null) return;
            _feet = gameObject.AddComponent<FootPlant>();
            if (_feet.Bind(_animator)) _feet.Ground = ground;
        }

        /// <summary>Каждый кадр: скорость по земле и время, которое прошло в игре (на паузе ноль). planted — стоит на земле, а не падает и не встаёт из неё. side — скорость вбок, если идёт в основном вбок: минус влево. back — пятится.</summary>
        public void Move(float speed, float dt, bool planted = true, float side = 0f, bool back = false)
        {
            if (_animator == null) return;
            float pace, gait = Gait(Build, speed, transform.lossyScale.y, out pace, _gait);
            _gait = gait;
            if (back && _backs && gait > 0f)
            {
                gait = -Build.Back;
                pace = speed / (Build.Back * Mathf.Max(0.01f, transform.lossyScale.y));
                _gait = 0f;
            }
            if (_sidesteps)
            {
                bool sideways = Mathf.Abs(side) > 0.3f;
                if (sideways)
                {
                    gait = 0f;
                    pace = Mathf.Abs(side) / (Build.Side * Mathf.Max(0.01f, transform.lossyScale.y));
                }
                _animator.SetFloat("Side", sideways ? Mathf.Sign(side) * Build.Side : 0f, 0.1f, dt);
            }
            _animator.SetFloat("Speed", gait, 0.1f, dt);
            _animator.speed = Time.deltaTime > 0f ? dt / Time.deltaTime * _rate * pace : 0f;
            if (_feet == null) return;
            Camera eye = Camera.main;
            _feet.Planted = planted;
            _feet.Held = dt <= 0f;
            _feet.enabled = eye == null || (eye.transform.position - transform.position).sqrMagnitude < PlantDistance * PlantDistance;
        }

        /// <summary>
        /// Поворот павшего: тело ложится по наклону земли, а не уходит в неё. time — сколько прошло с начала падения.
        /// Все модели падают вперёд, точки опоры берутся из FoeBuild.
        /// </summary>
        public static Quaternion LieOn(FoeBuild build, Vector3 at, Quaternion facing, System.Func<float, float, float> ground, float time, float scale)
        {
            Vector3 along = Spot(at, facing, ground, 0f, build.Ahead * scale) - Spot(at, facing, ground, 0f, -build.Behind * scale);
            float middle = (build.Ahead - build.Behind) * 0.5f * scale;
            Vector3 across = Spot(at, facing, ground, build.Wide * scale, middle) - Spot(at, facing, ground, -build.Wide * scale, middle);
            Quaternion lying = Quaternion.FromToRotation(Vector3.up, Vector3.Cross(along, across).normalized) * facing;
            return Quaternion.Slerp(facing, lying, Mathf.Clamp01(time / (build.Fall * 0.75f)));
        }

        /// <summary>
        /// На сколько поднять или опустить лежащее тело на бугре: прямое тело его не обогнёт, поэтому немного уходит в вершину и немного висит с краёв.
        /// Утопленное заметно меньше, чем висящее.
        /// </summary>
        public static float Settle(FoeBuild build, Vector3 at, Quaternion lying, System.Func<float, float, float> ground, float time, float scale)
        {
            float low = float.MaxValue, high = float.MinValue;
            for (int i = 0; i <= 4; i++)
            {
                Vector3 p = at + lying * new Vector3(0f, 0f, Mathf.Lerp(-build.Behind, build.Ahead, i / 4f) * scale);
                float gap = ground(p.x, p.z) - p.y;
                low = Mathf.Min(low, gap);
                high = Mathf.Max(high, gap);
            }
            return Mathf.Max(-0.15f * scale, Mathf.Lerp(low, high, 0.35f)) * Mathf.Clamp01(time / (build.Fall * 0.75f)); // у подножия глубже не опускать: тело скрылось бы в склоне
        }

        private static Vector3 Spot(Vector3 at, Quaternion facing, System.Func<float, float, float> ground, float x, float z)
        {
            Vector3 p = at + facing * new Vector3(x, 0f, z);
            p.y = ground(p.x, p.z);
            return p;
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
