namespace WindowShade
{
    /// <summary>Stable window identity used for matching; contains no native handles or titles.</summary>
    public class WindowDescriptor
    {
        public string ProcessName;
        public string Path;
        public string ClassName;
    }
}
