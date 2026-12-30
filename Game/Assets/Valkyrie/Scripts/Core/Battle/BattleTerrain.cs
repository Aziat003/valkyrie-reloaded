namespace Valkyrie.Core.Battle
{
    /// <summary>Рельеф клетки поля. Ходить можно по любой, разница только в уроне.</summary>
    public enum BattleTerrain
    {
        Open,
        Hill,     // сверху вниз бьют и стреляют сильнее
        Thicket   // по тем, кто в зарослях, стрелы бьют слабее
    }
}
