namespace Valkyrie.Game.World
{
    /// <summary>
    /// На какие числа сделана готовая модель врага: скорости движений, миг удара, как падает. Метры и секунды в размере 1.
    /// Новой модели нужна здесь своя запись, иначе её ступни скользят, а павший уходит в склон.
    /// </summary>
    public class FoeBuild
    {
        public float Walk, Run, Side, Back;
        public float RunFrom;              // с этой скорости шаг сменяется бегом
        public float Dash, DashFrom;       // быстрый бег для погони и с какой скорости; 0 — такого нет
        public float HitAt;                // когда удар достаёт врага; 0 — на половине клипа
        public float Fall;                 // сколько длится падение
        public float Ahead, Behind, Wide;  // докуда лежит тело от места, где стоял: вперёд, назад, в сторону

        private static readonly FoeBuild Darkling = new FoeBuild { Walk = 2.2f, Run = 7f, Side = 1.6f, Back = 2.5f, RunFrom = 3.5f, Fall = 0.8f, Ahead = 1.9f, Behind = 0.5f, Wide = 0.55f };
        private static readonly FoeBuild OrcBlade = new FoeBuild { Walk = 1.7f, Run = 3.6f, Side = 1.4f, Back = 2.1f, RunFrom = 2.6f, Dash = 7.2f, DashFrom = 5f, HitAt = 0.40f, Fall = 1.3f, Ahead = 1.35f, Behind = 0.42f, Wide = 0.56f };

        public static FoeBuild For(string unitId)
        {
            return unitId == Core.Content.DefaultContent.OrcBlade ? OrcBlade : Darkling;
        }
    }
}
