using NUnit.Framework;
using Valkyrie.Core.World;

namespace Valkyrie.Tests
{
    public class SightTests
    {
        private static readonly SightWall House = new SightWall { X = 0f, Z = 10f, Radius = 3f, Top = 4f };

        [Test]
        public void HouseBehind_StopsTheCameraAtItsWall()
        {
            Assert.AreEqual(7f, House.Clear(0f, 1.5f, 0f, 0f, 0f, 1f, 12f), 0.001f);
            Assert.AreEqual(5f, House.Clear(0f, 1.5f, 0f, 0f, 0f, 1f, 5f), 0.001f, "до дома не достаёт");
        }

        [Test]
        public void HouseAside_OrBelowTheLook_DoesNotStopIt()
        {
            Assert.AreEqual(12f, House.Clear(4f, 1.5f, 0f, 0f, 0f, 1f, 12f), 0.001f, "мимо");
            Assert.AreEqual(12f, House.Clear(0f, 1.5f, 0f, 0f, 0f, -1f, 12f), 0.001f, "дом впереди, а не за спиной");
            Assert.AreEqual(12f, House.Clear(0f, 1.5f, 0f, 0f, 0.6f, 0.8f, 12f), 0.001f, "взгляд проходит над крышей");
        }

        [Test]
        public void LookFromAbove_StopsAtTheRoof()
        {
            Assert.AreEqual(2f, House.Clear(0f, 6f, 10f, 0f, -1f, 0f, 12f), 0.001f);
        }

        [Test]
        public void PointInside_IsNotTrapped()
        {
            Assert.IsTrue(House.Contains(0f, 1f, 10f));
            Assert.AreEqual(12f, House.Clear(0f, 1f, 10f, 0f, 0f, 1f, 12f), 0.001f);
        }
    }
}
