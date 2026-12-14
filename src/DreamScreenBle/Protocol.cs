using System.Text.RegularExpressions;

namespace DreamScreenBle;

public enum Mode
{
    Idle = 0,
    Video = 1,
    AmbientStatic = 3,
    AmbientShow = 5,
}

public readonly record struct Rgb(byte R, byte G, byte B);

public sealed record Show(int Id, string Name);

public abstract record Update;
public sealed record ModeUpdate(int Mode) : Update;
public sealed record BrightnessUpdate(int Percent) : Update;
public sealed record ColorUpdate(Rgb Color) : Update;
public sealed record ShowUpdate(int Id) : Update;
public sealed record ZoneUpdate(Zones Zones) : Update;

public readonly record struct Zones(bool Top, bool Bottom, bool Left, bool Right);

public static class Protocol
{
    public static readonly Guid Service = Uuid16(0xff60);
    public static readonly Guid CommandChar = Uuid16(0xff61);
    public static readonly Guid ResponseChar = Uuid16(0xff62);

    public static readonly IReadOnlyList<Show> Shows =
    [
        new(0, "Farben"),
        new(1, "Feuer"),
        new(2, "Funkeln"),
        new(3, "Ozean"),
        new(4, "Regenbogen"),
        new(6, "Feiertag"),
        new(7, "Pop"),
        new(8, "Zauberwald"),
    ];

    private static readonly Regex Response = new(@"#[A-Z][ru][!-""$-~]+");

    public static readonly string[] ReadState = ["#Br", "#Cr", "#Dr", "#Er", "#Mr"];

    public static string SetMode(Mode mode) => $"#Bw{(int)mode}";

    public static string SetBrightness(int percent) => $"#Cw{Math.Clamp(percent, 0, 100):D3}";

    public static string SetColor(Rgb c) => $"#Ew{c.R:D3}{c.G:D3}{c.B:D3}";

    public static string SetShow(int id) => $"#Mw{id}";

    public static string SetZones(Zones z) => $"#Dw{YesNo(z.Top)}{YesNo(z.Bottom)}{YesNo(z.Left)}{YesNo(z.Right)}";

    public static IEnumerable<Update> Parse(string text)
    {
        foreach (Match match in Response.Matches(text))
        {
            var token = match.Value;
            var arg = token[3..];
            Update? u = token[1] switch
            {
                'B' when int.TryParse(arg, out var m) => new ModeUpdate(m),
                'C' when int.TryParse(arg, out var b) => new BrightnessUpdate(Math.Clamp(b, 0, 100)),
                'E' when arg.Length >= 9
                    && byte.TryParse(arg[0..3], out var r)
                    && byte.TryParse(arg[3..6], out var g)
                    && byte.TryParse(arg[6..9], out var bl) => new ColorUpdate(new Rgb(r, g, bl)),
                'D' when arg.Length >= 4 && arg[..4].All(ch => ch is 'y' or 'n') =>
                    new ZoneUpdate(new Zones(arg[0] == 'y', arg[1] == 'y', arg[2] == 'y', arg[3] == 'y')),
                'M' when int.TryParse(arg, out var s) => new ShowUpdate(s),
                _ => null,
            };
            if (u is not null)
                yield return u;
        }
    }

    private static char YesNo(bool on) => on ? 'y' : 'n';

    private static Guid Uuid16(ushort id) => new($"0000{id:x4}-0000-1000-8000-00805f9b34fb");
}
