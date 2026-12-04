using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Aufruf: dotnet run --project tools/IconGen -- <AppIcon.xaml> <app.ico> [icon.png [social-preview.png]]
// Rendert die Vektorzeichnung in mehreren Größen und packt sie als PNG-komprimierte .ico.
static class Program
{
    static readonly int[] Sizes = [16, 24, 32, 48, 64, 128, 256];

    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.Error.WriteLine("Aufruf: IconGen <AppIcon.xaml> <app.ico> [icon.png [social-preview.png]]");
            return 1;
        }

        ResourceDictionary dict;
        using (var xaml = File.OpenRead(args[0]))
            dict = (ResourceDictionary)XamlReader.Load(xaml);
        var source = (ImageSource)dict["AppIcon"];

        var pngs = Sizes.Select(s => Render(source, s)).ToList();
        WriteIco(args[1], pngs);
        if (args.Length > 2) WriteFile(args[2], Render(source, ReadmeIconSize));
        if (args.Length > 3) WriteFile(args[3], RenderSocial(source));

        Console.WriteLine($"{args[1]}: {Sizes.Length} Größen ({string.Join(", ", Sizes)})");
        return 0;
    }

    /// <summary>Feste Größe für das README-Bild, unabhängig von der Größenliste der .ico.</summary>
    const int ReadmeIconSize = 256;

    static void WriteFile(string path, byte[] data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllBytes(path, data);
    }

    /// <summary>Social-Preview für GitHub (1280 x 640): Symbol, Name und ein Satz zum Projekt.</summary>
    static byte[] RenderSocial(ImageSource icon)
    {
        const int W = 1280, H = 640;
        var green = new SolidColorBrush(Color.FromRgb(0x25, 0x4C, 0x3B));
        var muted = new SolidColorBrush(Color.FromRgb(0x5E, 0x63, 0x5A));
        var culture = System.Globalization.CultureInfo.GetCultureInfo("de-DE");

        FormattedText Text(string s, double size, string font, Brush brush, double maxWidth = 0)
        {
            var text = new FormattedText(s, culture, FlowDirection.LeftToRight, new Typeface(font), size, brush, 1.0);
            if (maxWidth > 0) text.MaxTextWidth = maxWidth;
            return text;
        }

        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0xF2, 0xEF, 0xE4)), null, new Rect(0, 0, W, H));
            dc.DrawRectangle(green, null, new Rect(0, H - 28, W, 28));
            dc.DrawImage(icon, new Rect(110, 110, 400, 400));
            dc.DrawText(Text("Nintendo-Online", 78, "Segoe UI Semibold", green), new Point(570, 175));
            dc.DrawText(Text("Gaming-Log", 78, "Segoe UI Semibold", green), new Point(570, 265));
            dc.DrawText(Text("Inoffizielles Fan-Tool für den monatlichen Gaming-Log in Online-Foren", 30, "Segoe UI", muted, 640),
                new Point(574, 385));
        }

        var bitmap = new RenderTargetBitmap(W, H, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    static byte[] Render(ImageSource source, int size)
    {
        var image = new Image { Source = source, Width = size, Height = size, Stretch = Stretch.Uniform };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
        image.Measure(new Size(size, size));
        image.Arrange(new Rect(0, 0, size, size));
        image.UpdateLayout();

        var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(image);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    static void WriteIco(string path, List<byte[]> pngs)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var file = File.Create(path);
        using var w = new BinaryWriter(file);
        w.Write((short)0);            // reserviert
        w.Write((short)1);            // Typ: Icon
        w.Write((short)pngs.Count);

        var offset = 6 + 16 * pngs.Count;
        for (var i = 0; i < pngs.Count; i++)
        {
            var s = Sizes[i];
            w.Write((byte)(s >= 256 ? 0 : s)); // Breite (0 = 256)
            w.Write((byte)(s >= 256 ? 0 : s)); // Höhe
            w.Write((byte)0);                  // Palette
            w.Write((byte)0);                  // reserviert
            w.Write((short)1);                 // Farbebenen
            w.Write((short)32);                // Bit pro Pixel
            w.Write(pngs[i].Length);
            w.Write(offset);
            offset += pngs[i].Length;
        }
        foreach (var png in pngs) w.Write(png);
    }
}
