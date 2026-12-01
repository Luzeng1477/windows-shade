using System;
using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media.Imaging;

namespace WindowShade
{
    internal static class EmbeddedAssets
    {
        internal static Window LoadMainWindow()
        {
            using (Stream stream = Open(ApplicationResources.MainWindow))
            {
                return (Window)XamlReader.Load(stream);
            }
        }

        internal static BitmapFrame LoadWindowIcon()
        {
            using (Stream stream = Open(ApplicationResources.Icon))
            {
                BitmapFrame frame = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                frame.Freeze();
                return frame;
            }
        }

        internal static BitmapImage LoadBrandImage()
        {
            using (Stream stream = Open(ApplicationResources.Image))
            {
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream;
                image.EndInit();
                image.Freeze();
                return image;
            }
        }

        internal static Icon LoadTrayIcon()
        {
            using (Stream stream = Open(ApplicationResources.Icon))
            using (var icon = new Icon(stream))
            {
                return (Icon)icon.Clone();
            }
        }

        private static Stream Open(string name)
        {
            return typeof(EmbeddedAssets).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException("Missing embedded asset: " + name);
        }
    }
}
