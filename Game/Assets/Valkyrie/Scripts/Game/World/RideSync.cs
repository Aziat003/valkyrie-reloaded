using UnityEngine;

namespace Valkyrie.Game.World
{
    /// <summary>
    /// Стоит на состоянии Ride аниматора всадника. Ведёт его движения в такт коню: та же скорость и та же доля цикла.
    /// Без аниматора у коня (конь из кода) цикл идёт сам.
    /// </summary>
    public class RideSync : StateMachineBehaviour
    {
        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int RideSpeed = Animator.StringToHash("RideSpeed");
        private static readonly int RidePhase = Animator.StringToHash("RidePhase");
        private static readonly int Move = Animator.StringToHash("Move");

        private Animator _horse;
        private float _phase;

        public override void OnStateEnter(Animator animator, AnimatorStateInfo state, int layer) { Follow(animator, state, 0f); }

        public override void OnStateUpdate(Animator animator, AnimatorStateInfo state, int layer) { Follow(animator, state, Time.deltaTime); }

        private void Follow(Animator rider, AnimatorStateInfo state, float dt)
        {
            Transform seat = rider.transform.parent;
            if (_horse == null || seat == null || !seat.IsChildOf(_horse.transform)) _horse = seat != null ? seat.GetComponentInParent<Animator>() : null;
            float speed = rider.GetFloat(Speed), length = state.length;
            if (_horse != null && _horse.isActiveAndEnabled)
            {
                speed = _horse.GetFloat(Speed);
                AnimatorStateInfo gait = _horse.GetCurrentAnimatorStateInfo(0);
                if (gait.shortNameHash == Move)
                {
                    _phase = gait.normalizedTime;
                    length = gait.length;
                    dt *= _horse.speed;
                }
            }
            // Записанное сейчас сыграет в следующем кадре, поэтому на кадр вперёд
            _phase = Mathf.Repeat(_phase + (length > 0.01f ? dt / length : 0f), 1f);
            rider.SetFloat(RideSpeed, speed);
            rider.SetFloat(RidePhase, _phase);
        }
    }
}
