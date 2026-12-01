using System.Drawing;
using Xunit;

namespace WindowShade.Tests
{
    public sealed class RuleTests
    {
        [Theory]
        [InlineData(-1920, 100)]
        [InlineData(100, -1080)]
        [InlineData(0, 0)]
        public void FullRegionPreservesMonitorCoordinates(int x, int y)
        {
            var bounds = new Rectangle(x, y, 1000, 800);
            Assert.Equal(bounds, new Rule().Region(bounds));
        }

        [Fact]
        public void SelectedRegionScalesRelativeToTarget()
        {
            var rule = new Rule();
            rule.SetRegion(new Rectangle(-1820, 180, 400, 320), new Rectangle(-1920, 100, 1000, 800));
            Assert.Equal(new Rectangle(300, 360, 800, 640), rule.Region(new Rectangle(100, 200, 2000, 1600)));
        }

        [Fact]
        public void CorruptGeometryAndDarknessAreClamped()
        {
            var rule = new Rule
            {
                Darkness = 500,
                X = 5,
                Y = -2,
                Width = 4,
                Height = double.NaN
            };
            rule.Normalize();
            Assert.Equal(95, rule.Darkness);
            Assert.Equal(0, rule.X);
            Assert.Equal(0, rule.Y);
            Assert.Equal(1, rule.Width);
            Assert.Equal(0.03, rule.Height);
        }

        [Fact]
        public void MatchingRequiresKnownExecutablePathAndWindowClass()
        {
            var rule = new Rule
            {
                ProcessName = "Weixin",
                ExecutablePath = "C:/Apps/Weixin.exe",
                WindowClass = "Chat"
            };
            Assert.True(rule.Matches(new WindowDescriptor
            {
                ProcessName = "weixin",
                Path = rule.ExecutablePath,
                ClassName = "Chat"
            }));
            Assert.False(rule.Matches(new WindowDescriptor
            {
                ProcessName = "Weixin",
                Path = "C:/Other/Weixin.exe",
                ClassName = "Chat"
            }));
            Assert.False(rule.Matches(new WindowDescriptor
            {
                ProcessName = "Weixin",
                Path = rule.ExecutablePath,
                ClassName = "Popup"
            }));
            rule.AllWindows = true;
            Assert.True(rule.Matches(new WindowDescriptor
            {
                ProcessName = "Weixin",
                Path = rule.ExecutablePath,
                ClassName = "Popup"
            }));
        }
    }
}
