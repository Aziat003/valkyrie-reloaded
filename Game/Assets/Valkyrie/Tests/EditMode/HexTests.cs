using NUnit.Framework;
using Valkyrie.Core.Hex;

namespace Valkyrie.Tests
{
    public class HexTests
    {
        [Test]
        public void Distance_IsSymmetricAndCorrect()
        {
            var a = new HexCoord(0, 0);
            Assert.AreEqual(0, HexCoord.Distance(a, a));
            foreach (HexCoord n in a.Neighbors()) Assert.AreEqual(1, HexCoord.Distance(a, n));
            Assert.AreEqual(3, HexCoord.Distance(a, new HexCoord(3, -3)));
            Assert.AreEqual(HexCoord.Distance(new HexCoord(2, 1), new HexCoord(-1, 4)), HexCoord.Distance(new HexCoord(-1, 4), new HexCoord(2, 1)));
        }

        [Test]
        public void Offset_RoundTrip()
        {
            for (int row = 0; row < 8; row++)
                for (int col = 0; col < 11; col++)
                {
                    HexCoord h = HexCoord.FromOffset(col, row);
                    int c, r;
                    h.ToOffset(out c, out r);
                    Assert.AreEqual(col, c);
                    Assert.AreEqual(row, r);
                }
        }

        [Test]
        public void Layout_PointRoundTrip()
        {
            var layout = new HexLayout(0.5, -3, 2);
            var grid = new HexGrid(11, 8);
            foreach (HexCoord h in grid.AllCells())
            {
                double x, y;
                layout.ToPoint(h, out x, out y);
                Assert.AreEqual(h, layout.FromPoint(x + 0.1, y - 0.1));
            }
        }

        [Test]
        public void Reachable_RespectsObstaclesAndRange()
        {
            var grid = new HexGrid(5, 5);
            HexCoord start = HexCoord.FromOffset(0, 2);
            HexCoord wall = HexCoord.FromOffset(1, 2);
            grid.SetBlocked(wall, true);
            var reach = grid.Reachable(start, 2, null);
            Assert.IsFalse(reach.ContainsKey(wall));
            foreach (var kv in reach) Assert.LessOrEqual(kv.Value, 2);
            Assert.IsTrue(reach.ContainsKey(start));
        }

        [Test]
        public void FindPath_GoesAroundObstacle()
        {
            var grid = new HexGrid(5, 5);
            HexCoord a = HexCoord.FromOffset(0, 2);
            HexCoord b = HexCoord.FromOffset(2, 2);
            grid.SetBlocked(HexCoord.FromOffset(1, 2), true);
            var path = grid.FindPath(a, b, null);
            Assert.Greater(path.Count, 2);
            Assert.AreEqual(b, path[path.Count - 1]);
            foreach (HexCoord h in path) Assert.IsFalse(grid.IsBlocked(h));
        }
    }
}
