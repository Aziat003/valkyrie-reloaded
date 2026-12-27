using System;

namespace Valkyrie.Core.World
{
    /// <summary>
    /// Движение героя, пешего или конного: разгон, бег, прыжок, падение, ступеньки.
    /// Не знает о клавишах и камере: направление приходит готовым, в координатах мира.
    /// </summary>
    public class HeroMotor
    {
        public const float RunSpeed = 6f;
        public const float SprintSpeed = 9.2f;
        public const float TrotSpeed = 11f;
        public const float GallopSpeed = 18.5f;
        private const float Gravity = 21f;
        private const float JumpSpeed = 7.6f;      // около 1,4 м вверх
        private const float HorseJumpSpeed = 8.2f;
        private const float JumpMemory = 0.12f;    // прыжок, нажатый чуть раньше приземления, срабатывает
        private const float LedgeGrace = 0.1f;     // и чуть позже схода с края тоже

        public readonly WorldMap Map;
        public WorldPoint Position { get; private set; }
        public float FeetY { get; private set; }
        /// <summary>Куда смотрит герой, градусы: 0 — север, 90 — восток.</summary>
        public float Heading { get; set; }
        public bool Grounded { get; private set; }
        public bool Mounted { get; set; }
        /// <summary>Скорость по земле, м/с.</summary>
        public float Speed { get; private set; }
        public float VerticalSpeed { get; private set; }

        private float _vx, _vz;
        private float _jumpAsked = -1f;
        private float _airTime;

        public HeroMotor(WorldMap map) { Map = map; }

        public void Place(WorldPoint p)
        {
            Position = p;
            FeetY = Map.StandHeight(p.X, p.Z);
            _vx = _vz = VerticalSpeed = Speed = 0f;
            _jumpAsked = -1f;
            _airTime = 0f;
            Grounded = true;
        }

        public void Jump() { _jumpAsked = JumpMemory; }

        public void Stop() { _vx = _vz = Speed = 0f; }

        /// <summary>Шаг. dirX, dirZ — желаемое направление, длина до 1.</summary>
        public void Step(float dirX, float dirZ, bool sprint, float dt)
        {
            if (dt <= 0f) return;
            float length = (float)Math.Sqrt(dirX * dirX + dirZ * dirZ);
            if (length > 1f) { dirX /= length; dirZ /= length; }

            float max = Mounted ? (sprint ? GallopSpeed : TrotSpeed) : (sprint ? SprintSpeed : RunSpeed);
            if (Grounded && FeetY < -0.15f) max *= 0.55f; // вброд медленнее
            float grip = !Grounded ? 2.5f : Mounted ? 5f : 12f;
            float k = 1f - (float)Math.Exp(-grip * dt);
            _vx += (dirX * max - _vx) * k;
            _vz += (dirZ * max - _vz) * k;
            if (length < 0.01f && Grounded && _vx * _vx + _vz * _vz < 0.05f) _vx = _vz = 0f;

            WorldPoint before = Position;
            Position = Map.Move(Position, _vx * dt, _vz * dt, FeetY);
            float moved = before.DistanceTo(Position);
            Speed = Math.Min(moved / dt, max);
            if (length > 0.01f) Heading = TurnTowards(Heading, (float)(Math.Atan2(dirX, dirZ) * 180.0 / Math.PI), 1f - (float)Math.Exp(-(Mounted ? 6f : 13f) * dt));

            // Упёрлись: не копим скорость в стену
            float wanted = (float)Math.Sqrt(_vx * _vx + _vz * _vz) * dt;
            if (wanted > 0.001f && moved < wanted * 0.3f) { _vx *= 0.5f; _vz *= 0.5f; }

            Fall(dt);
        }

        private void Fall(float dt)
        {
            _jumpAsked -= dt;
            float support = Map.SupportHeight(Position.X, Position.Z, FeetY);
            if (Grounded)
            {
                if (support >= FeetY - 0.45f) FeetY = support; // вниз по склону идём, а не падаем
                else Grounded = false;
            }
            _airTime = Grounded ? 0f : _airTime + dt;

            if (_jumpAsked > 0f && VerticalSpeed <= 0f && (Grounded || _airTime < LedgeGrace))
            {
                VerticalSpeed = Mounted ? HorseJumpSpeed : JumpSpeed;
                Grounded = false;
                _jumpAsked = -1f;
                _airTime = LedgeGrace;
            }
            if (Grounded) return;

            VerticalSpeed -= Gravity * dt;
            FeetY += VerticalSpeed * dt;
            if (VerticalSpeed <= 0f && FeetY <= support)
            {
                FeetY = support;
                VerticalSpeed = 0f;
                Grounded = true;
            }
            else if (FeetY < support) FeetY = support; // склон поднялся навстречу прыжку
        }

        private static float TurnTowards(float from, float to, float k)
        {
            float d = (to - from) % 360f;
            if (d > 180f) d -= 360f;
            if (d < -180f) d += 360f;
            return from + d * k;
        }
    }
}
