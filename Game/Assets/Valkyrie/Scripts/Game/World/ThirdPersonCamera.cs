using System;
using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.World;

namespace Valkyrie.Game.World
{
    /// <summary>
    /// Камера за спиной персонажа. Мышь вращает, колесо приближает, холмы и дома не заслоняют.
    /// Ничего не знает о мире: точку фокуса и высоту земли передаёт вызывающий.
    /// </summary>
    public class ThirdPersonCamera
    {
        public float Yaw = 200f;
        public float Pitch = 12f;
        /// <summary>Расстояние, которое выбрал игрок колесом (пешком).</summary>
        public float Distance = 5.2f;
        public float Sensitivity = 2.6f;

        private const float MountedScale = 1.55f;
        private const float Closest = 1.6f;
        /// <summary>Стена за спиной так близко, что отойти некуда: камера окажется внутри дома.</summary>
        public bool Cornered { get; private set; }
        private float _shownDistance = 5.2f;
        private float _fov = 55f;
        private float _clear = 5.2f; // сколько места за спиной до ближайшей стены

        public void ReadMouse()
        {
            float speed = Sensitivity * GameSettings.MouseSpeed;
            Yaw += Input.GetAxis("Mouse X") * speed;
            Pitch = Mathf.Clamp(Pitch - Input.GetAxis("Mouse Y") * speed * (GameSettings.InvertY ? -0.7f : 0.7f), -12f, 60f);
            Distance = Mathf.Clamp(Distance * (1f - Input.mouseScrollDelta.y * 0.1f), 3f, 14f);
        }

        /// <summary>Направление по земле для ввода «вправо, вперёд» относительно взгляда.</summary>
        public Vector3 ToWorld(float right, float forward)
        {
            return Quaternion.Euler(0f, Yaw, 0f) * new Vector3(right, 0f, forward);
        }

        /// <summary>Сразу встать на нужное расстояние, без плавного подъезда.</summary>
        public void Snap(bool mounted) { _clear = _shownDistance = Distance * (mounted ? MountedScale : 1f); }

        /// <summary>Плавно менять расстояние верхом и угол обзора на скорости.</summary>
        public void Follow(bool mounted, float speed, float dt)
        {
            float k = 1f - Mathf.Exp(-5f * dt);
            _shownDistance = Mathf.Lerp(_shownDistance, Distance * (mounted ? MountedScale : 1f), k);
            _fov = Mathf.Lerp(_fov, 55f + 10f * Mathf.Clamp01((speed - 6f) / 12f), k);
        }

        public void Place(Camera camera, Vector3 focus, Func<float, float, float> ground, float dt, List<SightWall> walls = null)
        {
            Shader.SetGlobalVector("_ValkHero", focus);
            Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 back = rot * Vector3.forward * -1f;
            float dist = _shownDistance;
            for (float t = 0.5f; t <= _shownDistance; t += 0.25f)
            {
                Vector3 p = focus + back * t;
                if (p.y < ground(p.x, p.z) + 0.35f) { dist = Mathf.Max(1.2f, t - 0.25f); break; }
            }
            if (walls != null)
            {
                // К стене камера прижимается за десятую долю секунды, а отъезжает не спеша
                float clear = _shownDistance;
                foreach (SightWall w in walls) clear = Mathf.Min(clear, w.Clear(focus.x, focus.y, focus.z, back.x, back.y, back.z, _shownDistance));
                _clear = Mathf.Lerp(Mathf.Min(_clear, _shownDistance), clear, 1f - Mathf.Exp((clear < _clear ? -28f : -6f) * dt));
                Cornered = clear < Closest + (Cornered ? 0.7f : 0.2f); // с запасом, чтобы дом не мигал на границе
                dist = Mathf.Min(dist, Mathf.Max(Closest, _clear - 0.2f));
            }
            Vector3 pos = focus + back * dist;
            pos.y = Mathf.Max(pos.y, Mathf.Max(0f, ground(pos.x, pos.z)) + 0.35f);
            camera.fieldOfView = _fov;
            camera.transform.SetPositionAndRotation(pos, rot);
        }
    }
}
