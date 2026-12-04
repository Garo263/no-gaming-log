using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Aufruf: dotnet run --project tools/IconGen -- <AppIcon.xaml> <app.ico> [vorschau.png]
// Rendert die Vektorzeichnung in mehreren Größen und packt sie als PNG-komprimierte .ico.
static class Program
{
    static readonly int[] Sizes = [16, 24, 32, 48, 64, 128, 256];

    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.Error.WriteLine("Aufruf: IconGen <AppIcon.xaml> <app.ico> [vorschau.png]");
            return 1;
        }

        ResourceDictionary dict;
        using (var xaml = File.OpenRead(args[0]))
            dict = (ResourceDictionary)XamlReader.Load(xaml);
        var source = (ImageSource)dict["AppIcon"];

        var pngs = Sizes.Select(s => Render(source, s)).ToList();
        WriteIco(args[1], pngs);
        if (args.Length > 2) File.WriteAllBytes(args[2], pngs[^1]);

        Console.WriteLine($"{args[1]}: {Sizes.Length} Größen ({string.Join(", ", Sizes)})");
        return 0;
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
