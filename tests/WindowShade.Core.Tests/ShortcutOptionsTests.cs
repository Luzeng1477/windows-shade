using Xunit;

namespace WindowShade.Tests
{
    public sealed class ShortcutOptionsTests
    {
        [Fact]
        public void DefaultsAreValidAndIndependentCopies()
        {
            var options = new ShortcutOptions();
            Assert.Null(options.Validate());
            var copy = options.Copy();
            copy.Peek.Key = VirtualKeys.F24;
            Assert.Equal(VirtualKeys.F10, options.Peek.Key);
            Assert.Equal("Ctrl + Alt + F10", options.Peek.Text);
        }

        [Fact]
        public void DisabledDuplicateDoesNotReserveACombination()
        {
            var options = new ShortcutOptions();
            options.Peek = options.Panel.Copy();
            Assert.NotNull(options.Validate());
            options.Peek.Enabled = false;
            Assert.Null(options.Validate());
        }

        [Theory]
        [InlineData(0, 0x41, false)]
        [InlineData(3, 0x79, true)]
        [InlineData(3, 0x11, false)]
        [InlineData(16, 0x41, false)]
        [InlineData(3, 0x87, true)]
        public void OnlySupportedCombinationsAreAccepted(uint modifiers, int key, bool expected)
        {
            Assert.Equal(expected, new HotkeyBinding
            {
                Modifiers = modifiers,
                Key = key
            }.Valid);
        }

        [Theory]
        [InlineData(-5, 1)]
        [InlineData(5, 5)]
        [InlineData(999, 20)]
        public void MissingBindingsAndStepAreNormalized(int value, int expected)
        {
            var options = new ShortcutOptions
            {
                Peek = null,
                Step = value
            };
            options.Normalize();
            Assert.Equal(expected, options.Step);
            Assert.NotNull(options.Peek);
            Assert.True(options.Peek.Valid);
        }
    }
}
