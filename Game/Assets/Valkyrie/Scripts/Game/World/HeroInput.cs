using UnityEngine;

namespace Valkyrie.Game.World
{
    /// <summary>Что игрок хочет от персонажа в этом кадре. Направление — относительно камеры.</summary>
    public struct HeroInput
    {
        public float Right;    // -1..1
        public float Forward;  // -1..1
        public bool Sprint;
        public bool Jump;      // только в кадр нажатия

        public static HeroInput Keyboard()
        {
            return new HeroInput
            {
                Right = Axis(KeyCode.D, KeyCode.RightArrow) - Axis(KeyCode.A, KeyCode.LeftArrow),
                Forward = Axis(KeyCode.W, KeyCode.UpArrow) - Axis(KeyCode.S, KeyCode.DownArrow),
                Sprint = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift),
                Jump = Input.GetKeyDown(KeyCode.Space)
            };
        }

        private static float Axis(KeyCode a, KeyCode b) { return Input.GetKey(a) || Input.GetKey(b) ? 1f : 0f; }
    }
}
