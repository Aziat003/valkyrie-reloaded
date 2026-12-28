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

        /// <summary>Высота земли в точке x, z.</summary>
        [NonSerialized] public Func<float, float, float> Ground;
        /// <summary>Стоит на земле: не в седле и не в прыжке.</summary>
        [NonSerialized] public bool Planted = true;

        private Transform _hips;
        private readonly Transform[] _upper = new Transform[2], _lower = new Transform[2], _foot = new Transform[2];
        private readonly float[] _shift = new float[2];
        private float _drop;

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
            return _hips != null;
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
            float k = 1f - Mathf.Exp(-18f * Time.deltaTime), root = transform.position.y;
            for (int i = 0; i < 2; i++)
            {
                Vector3 at = _foot[i].position;
                float want = Planted ? Mathf.Clamp(Ground(at.x, at.z) - root, -Reach, Reach) : 0f;
                _shift[i] = Mathf.Lerp(_shift[i], want, k);
            }
            _drop = Mathf.Min(0f, Mathf.Min(_shift[0], _shift[1]));
            if (Mathf.Abs(_shift[0]) < 0.002f && Mathf.Abs(_shift[1]) < 0.002f) return;

            var goal = new Vector3[2];
            for (int i = 0; i < 2; i++) goal[i] = _foot[i].position + Vector3.up * _shift[i];
            _hips.position += Vector3.up * _drop;
            for (int i = 0; i < 2; i++) Bend(_upper[i], _lower[i], _foot[i], goal[i], transform.right);
        }

        /// <summary>Согнуть ногу так, чтобы ступня попала в точку. Колено остаётся в своей плоскости, ступня не поворачивается.</summary>
        private static void Bend(Transform upper, Transform lower, Transform foot, Vector3 goal, Vector3 right)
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
            foot.rotation = sole;
        }
    }
}
