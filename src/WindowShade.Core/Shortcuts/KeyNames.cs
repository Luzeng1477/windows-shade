namespace WindowShade
{
    internal static class KeyNames
    {
        internal static string Format(int key)
        {
            if (key >= VirtualKeys.F1 && key <= VirtualKeys.F24)
            {
                return "F" + (key - VirtualKeys.F1 + 1);
            }
            if ((key >= VirtualKeys.Digit0 && key <= VirtualKeys.Digit9) ||
            (key >= VirtualKeys.LetterA && key <= VirtualKeys.LetterZ))
            {
                return ((char)key).ToString();
            }
            switch (key)
            {
                case VirtualKeys.Up:
                    return "↑";
                case VirtualKeys.Down:
                    return "↓";
                case VirtualKeys.Left:
                    return "←";
                case VirtualKeys.Right:
                    return "→";
                case VirtualKeys.Space:
                    return "Space";
                case VirtualKeys.PageUp:
                    return "PageUp";
                case VirtualKeys.PageDown:
                    return "PageDown";
                case VirtualKeys.Home:
                    return "Home";
                case VirtualKeys.End:
                    return "End";
                default:
                    return "未设置";
            }
        }
    }
}
