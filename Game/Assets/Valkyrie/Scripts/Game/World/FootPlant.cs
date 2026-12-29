using System;
using UnityEngine;

namespace Valkyrie.Game.World
{
    /// <summary>
    /// Ставит ступни готовой модели на неровную землю: анимация рассчитана на ровную, и на склоне одна нога висела бы,
    /// а другая уходила в грунт. Опускает таз к нижней ступне и сгибает ноги, высота шага из анимации сохраняется.
    /// </summary>
    [DefaultExecutionOrder(-50)] // раньше полов кафтана
    public class FootPlant : MonoBehaviour
    {
        private const float Reach = 0.3f; // насколько ступня может сместиться по высоте
        private const float Sole = 0.12f; // половина длины подошвы: на таком расстоянии мерим наклон

        /// <summary>Высота земли в точке x, z.</summary>
        [NonSerialized] public Func<float, float, float> Ground;
        /// <summary>Стоит на земле: не в седле и не в прыжке.</summary>
        [NonSerialized] public bool Planted = true;
        /// <summary>Игра на паузе: сглаживание тоже стоит.</summary>
        [NonSerialized] public bool Held;

        private Transform _hips;
        private readonly Transform[] _upper = new Transform[2], _lower = new Transform[2], _foot = new Transform[2];
        private readonly float[] _shift = new float[2];
        private readonly Vector3[] _slope = { Vector3.up, Vector3.up }; // куда смотрит земля под ступнёй
        private float _drop, _planted;
        private readonly Vector3[] _goal = new Vector3[2];
        // Поза из клипа и поза, которую поставили мы: на паузе и вне кадра аниматор кости не переписывает, и сдвиг копился бы
        private readonly Transform[] _bones = new Transform[7];
        private readonly Vector3[] _rawAt = new Vector3[7], _setAt = new Vector3[7];
        private readonly Quaternion[] _rawTurn = new Quaternion[7], _setTurn = new Quaternion[7];
        private bool _posed;

        /// <summary>Найти кости. false — скелет незнакомый, подгонки не будет.</summary>
        public bool Bind(Animator animator)
        {
            _hips = Bone(animator, HumanBodyBones.Hips);
            for (int i = 0; i < 2; i++)
            {
                _upper[i] = Bone(animator, i == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                _lower[i] = Bone(animator, i == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                _foot[i] = Bone(animator, i == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                if (_upper[i] == null || _lower[i] == null || _foot[i] == null) return false;
            }
            if (_hips == null) return false;
            _bones[0] = _hips;
            for (int i = 0; i < 2; i++)
            {
                _bones[1 + i * 3] = _upper[i];
                _bones[2 + i * 3] = _lower[i];
                _bones[3 + i * 3] = _foot[i];
            }
            return true;
        }

        /// <summary>Вернуть позу из клипа тем костям, которых аниматор с прошлого кадра не трогал, и запомнить её.</summary>
        private void TakePose()
        {
            for (int i = 0; i < _bones.Length; i++)
            {
                Transform b = _bones[i];
                if (_posed && b.localPosition.Equals(_setAt[i])) b.localPosition = _rawAt[i];
                if (_posed && b.localRotation.Equals(_setTurn[i])) b.localRotation = _rawTurn[i];
                _rawAt[i] = b.localPosition;
                _rawTurn[i] = b.localRotation;
            }
        }

        private void KeepPose()
        {
            for (int i = 0; i < _bones.Length; i++)
            {
                _setAt[i] = _bones[i].localPosition;
                _setTurn[i] = _bones[i].localRotation;
            }
            _posed = true;
        }

        private static Transform Bone(Animator animator, HumanBodyBones bone)
        {
            Transform t = animator.isHuman ? animator.GetBoneTransform(bone) : null;
            if (t != null) return t;
            foreach (Transform c in animator.GetComponentsInChildren<Transform>(true)) if (c.name == bone.ToString()) return c;
            return null;
        }

        private void LateUpdate()
        {
            if (Ground == null) return;
            TakePose();
            float dt = Held ? 0f : Time.deltaTime, k = 1f - Mathf.Exp(-18f * dt), root = transform.position.y;
            _planted = Mathf.Lerp(_planted, Planted ? 1f : 0f, k); // плавно только при прыжке и посадке в седло
            for (int i = 0; i < 2; i++)
            {
                Vector3 at = _foot[i].position;
                // Сама земля гладкая, поэтому высоту берём без задержки: на бегу под гору отставание топило бы подошву
                _shift[i] = Mathf.Clamp(Ground(at.x, at.z) - root, -Reach, Reach) * _planted;
                var normal = Planted ? new Vector3(Ground(at.x - Sole, at.z) - Ground(at.x + Sole, at.z), 2f * Sole, Ground(at.x, at.z - Sole) - Ground(at.x, at.z + Sole)).normalized : Vector3.up;
                _slope[i] = Vector3.Slerp(_slope[i], Vector3.RotateTowards(Vector3.up, normal, 0.45f, 0f), k);
            }
            // Таз идёт за ногами медленнее: иначе на бегу под гору он прыгает с одной ноги на другую
            _drop = Mathf.Lerp(_drop, Mathf.Min(0f, Mathf.Min(_shift[0], _shift[1])), 1f - Mathf.Exp(-9f * dt));

            for (int i = 0; i < 2; i++) _goal[i] = _foot[i].position + Vector3.up * _shift[i];
            _hips.position += Vector3.up * _drop;
            for (int i = 0; i < 2; i++) Bend(_upper[i], _lower[i], _foot[i], _goal[i], transform.right, _slope[i]);
            KeepPose();
        }

        /// <summary>Согнуть ногу так, чтобы ступня попала в точку. Колено остаётся в своей плоскости, подошва ложится по наклону земли.</summary>
        private static void Bend(Transform upper, Transform lower, Transform foot, Vector3 goal, Vector3 right, Vector3 slope)
        {
            Quaternion sole = foot.rotation;
            Vector3 hip = upper.position, knee = lower.position, ankle = foot.position;
            float thigh = Vector3.Distance(hip, knee), shin = Vector3.Distance(knee, ankle);
            float far = Mathf.Clamp(Vector3.Distance(hip, goal), Mathf.Abs(thigh - shin) + 0.01f, (thigh + shin) * 0.999f);

            Vector3 axis = Vector3.Cross(knee - hip, ankle - knee);
            if (axis.sqrMagnitude < 1e-6f) axis = right; // нога прямая: колено сгибается вперёд
            axis.Normalize();
            float now = Vector3.Angle(hip - knee, ankle - knee);
            float need = Mathf.Acos(Mathf.Clamp((thigh * thigh + shin * shin - far * far) / (2f * thigh * shin), -1f, 1f)) * Mathf.Rad2Deg;
            lower.rotation = Quaternion.AngleAxis(now - need, axis) * lower.rotation;
            upper.rotation = Quaternion.FromToRotation(foot.position - hip, goal - hip) * upper.rotation;
            foot.rotation = Quaternion.FromToRotation(Vector3.up, slope) * sole;
        }
    }
}
