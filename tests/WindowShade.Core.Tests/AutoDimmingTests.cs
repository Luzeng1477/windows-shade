using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;
using Xunit;

namespace WindowShade.Tests
{
    public sealed class AutoDimmingTests
    {
        [Fact]
        public void LegacyRuleKeepsFixedDarkness()
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes("{\"ProcessName\":\"Legacy\",\"Darkness\":65}"));
            var rule = Assert.IsType<Rule>(new DataContractJsonSerializer(typeof(Rule)).ReadObject(stream));
            Assert.Null(rule.AutoDimming);
            Assert.Equal(65, rule.EffectiveDarkness(true));
            Assert.Equal(65, rule.EffectiveDarkness(false));
        }

        [Theory]
        [InlineData(true, 20)]
        [InlineData(false, 80)]
        public void AutomaticRuleUsesSelectedState(bool foreground, int expected)
        {
            var rule = new Rule { Darkness = 55, AutoDimming = new AutoDimmingOptions { Enabled = true } };
            Assert.Equal(expected, rule.EffectiveDarkness(foreground));
            Assert.Equal(55, rule.Darkness);
        }

        [Fact]
        public void DisabledAutomationRetainsItsValuesAndUsesFixedDarkness()
        {
            var rule = new Rule { Darkness = 65, AutoDimming = new AutoDimmingOptions() };
            Assert.Equal(70, rule.AdjustDarkness(true, 5));
            Assert.Equal(20, rule.AutoDimming.ForegroundDarkness);
            Assert.Equal(80, rule.AutoDimming.BackgroundDarkness);
        }

        [Fact]
        public void AdjustmentsOnlyChangeTheEffectiveSlotAndClamp()
        {
            var rule = new Rule { Darkness = 55, AutoDimming = new AutoDimmingOptions { Enabled = true } };
            Assert.Equal(0, rule.AdjustDarkness(true, -25));
            Assert.Equal(80, rule.AutoDimming.BackgroundDarkness);
            Assert.Equal(95, rule.AdjustDarkness(false, 20));
            Assert.Equal(0, rule.AutoDimming.ForegroundDarkness);
            Assert.Equal(55, rule.Darkness);
        }

        [Fact]
        public void InvalidAutomaticDarknessIsNormalized()
        {
            var rule = new Rule { AutoDimming = new AutoDimmingOptions { ForegroundDarkness = -100, BackgroundDarkness = 500 } };
            rule.Normalize();
            Assert.Equal(0, rule.AutoDimming.ForegroundDarkness);
            Assert.Equal(95, rule.AutoDimming.BackgroundDarkness);
        }

        [Fact]
        public void AutomaticPreferencesRoundTrip()
        {
            var rule = new Rule { AutoDimming = new AutoDimmingOptions { Enabled = true, ForegroundDarkness = 0, BackgroundDarkness = 73 } };
            using var stream = new MemoryStream();
            var serializer = new DataContractJsonSerializer(typeof(Rule));
            serializer.WriteObject(stream, rule);
            stream.Position = 0;
            var copy = Assert.IsType<Rule>(serializer.ReadObject(stream));
            Assert.True(copy.AutoDimming.Enabled);
            Assert.Equal(0, copy.EffectiveDarkness(true));
            Assert.Equal(73, copy.EffectiveDarkness(false));
        }
    }
}
