#:property TargetFramework=net10.0-windows
#:property UseWindowsForms=true
#:property PublishAot=false
#:property PublishTrimmed=false
#:project ../src/WorkTime.App/WorkTime.App.csproj

// Regenerates src/WorkTime.App/clock.ico from ClockIcon.Draw, so the exe icon matches the tray icon.
// Run from the repo root: dotnet run tools/MakeIcon.cs
using System.Drawing.Imaging;
using WorkTime.App;

int[] sizes = [16, 20, 24, 32, 40, 48, 64, 256];
var images = sizes.Select(size =>
{
    using var bitmap = ClockIcon.Draw(size, ClockStyle.Normal);
    using var png = new MemoryStream();
    bitmap.Save(png, ImageFormat.Png);
    return (Size: size, Png: png.ToArray());
}).ToList();

var output = Path.Combine("src", "WorkTime.App", "clock.ico");
using var file = File.Create(output);
using var writer = new BinaryWriter(file);

// ICONDIR, then one ICONDIRENTRY per image, then the PNG-encoded images.
writer.Write((short)0);
writer.Write((short)1);
writer.Write((short)images.Count);

var offset = 6 + 16 * images.Count;
foreach (var (size, png) in images)
{
    writer.Write((byte)(size >= 256 ? 0 : size));
    writer.Write((byte)(size >= 256 ? 0 : size));
    writer.Write((byte)0);
    writer.Write((byte)0);
    writer.Write((short)1);
    writer.Write((short)32);
    writer.Write(png.Length);
    writer.Write(offset);
    offset += png.Length;
}

foreach (var (_, png) in images)
    writer.Write(png);

Console.WriteLine($"Wrote {output} ({string.Join(", ", sizes)} px)");
