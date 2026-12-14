using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace DreamScreenBle;

public sealed class RemoteForm : Form
{
    private const float W = 300, H = 620;

    private const string IconPower = "", IconPin = "", IconPinned = "",
        IconClose = "", IconMinimize = "", IconLeft = "", IconRight = "",
        IconPlus = "", IconMinus = "", IconMore = "",
        IconVideo = "", IconColor = "", IconShow = "";

    private static readonly Color BodyBottom = Color.FromArgb(0x1C, 0x1D, 0x20),
        Face = Color.FromArgb(0x2E, 0x31, 0x38), FaceHot = Color.FromArgb(0x3A, 0x3D, 0x45), FaceDown = Color.FromArgb(0x22, 0x24, 0x29),
        ZoneOn = Color.FromArgb(0xDD, 0xE6, 0xF2), ZoneOff = Color.FromArgb(0x13, 0x14, 0x18), ZoneHot = Color.FromArgb(0x34, 0x37, 0x3E),
        Ink = Color.FromArgb(0xE8, 0xE8, 0xEA), Dim = Color.FromArgb(0x70, 0x73, 0x7A),
        Cyan = Color.FromArgb(0x4F, 0xC3, 0xF7), Purple = Color.FromArgb(0xB3, 0x88, 0xFF), Red = Color.FromArgb(0xE5, 0x48, 0x4D),
        Green = Color.FromArgb(0x3D, 0xD6, 0x6B), Amber = Color.FromArgb(0xF5, 0xB0, 0x41);

    private static readonly (Rgb Color, string Name)[] Palette =
    [
        (new(255, 0, 0), "Rot"), (new(255, 100, 0), "Orange"), (new(255, 200, 0), "Gelb"),
        (new(0, 255, 40), "Grün"), (new(0, 210, 255), "Cyan"), (new(0, 40, 255), "Blau"),
        (new(170, 0, 255), "Lila"), (new(255, 255, 255), "Weiß"),
    ];

    private sealed record Key(
        RectangleF Bounds,
        Action<PointF> Click,
        Action<Graphics, RectangleF, bool> Content,
        bool Round = false,
        bool Flat = false,
        bool Repeat = false,
        bool NeedsConnection = true,
        Func<Color?>? Glow = null,
        Func<PointF, bool>? Hit = null,
        Func<string>? Tip = null);

    private enum Link { Searching, Connected, Disconnected }

    private readonly BleClient client = new();
    private readonly List<Key> keys = [];
    private readonly System.Windows.Forms.Timer repeat = new();
    private readonly System.Windows.Forms.Timer keepAlive = new() { Interval = 20_000 };
    private readonly System.Windows.Forms.Timer reconnect = new() { Interval = 10_000 };
    private readonly ToolTip tip = new();
    private readonly Font label = new("Segoe UI Semibold", 10, GraphicsUnit.Pixel);
    private readonly Font small = new("Segoe UI", 11, GraphicsUnit.Pixel);
    private readonly Font normal = new("Segoe UI Semibold", 13, GraphicsUnit.Pixel);
    private readonly Font icon = new("Segoe MDL2 Assets", 16, GraphicsUnit.Pixel);
    private readonly Font iconBig = new("Segoe MDL2 Assets", 30, GraphicsUnit.Pixel);
    private readonly Font iconSmall = new("Segoe MDL2 Assets", 11, GraphicsUnit.Pixel);
    private readonly Bitmap housing = LoadAsset("gehaeuse.png");
    private Bitmap? background;

    private Link link = Link.Searching;
    private string detail = "";
    private int mode = -1;
    private int brightness = -1;
    private Rgb color = new(255, 255, 255);
    private int showId;
    private Zones? zones;
    private Mode lastOn = Mode.Video;
    private Key? hot, down;
    private bool connecting;

    public RemoteForm()
    {
        Text = "DreamScreen";
        Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = BodyBottom;
        TopMost = true;
        ApplySize();
        BuildKeys();

        repeat.Tick += (_, _) =>
        {
            repeat.Interval = 90;
            down?.Click(PointF.Empty);
        };
        client.Received += u => BeginInvokeSafe(() => Apply(u));
        client.Failed += m => BeginInvokeSafe(() => { detail = m; Render(); });
        client.Disconnected += () => BeginInvokeSafe(() =>
        {
            link = Link.Disconnected;
            detail = "Verbindung verloren";
            Render();
            Connect();
        });
        keepAlive.Tick += (_, _) =>
        {
            if (link == Link.Connected)
                foreach (var read in Protocol.ReadState)
                    client.Send(read);
        };
        reconnect.Tick += (_, _) =>
        {
            if (link == Link.Disconnected)
                Connect();
        };
    }

    private static readonly string PositionFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DreamScreen-BLE", "fenster.txt");

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var saved = File.Exists(PositionFile) ? File.ReadAllText(PositionFile).Split(';') : [];
        var area = Screen.PrimaryScreen!.WorkingArea;
        var size = PixelSize;
        var location = new Point(area.Left + (area.Width - size.Width) / 2, area.Top + (area.Height - size.Height) / 2);
        if (saved.Length == 2 && int.TryParse(saved[0], out var x) && int.TryParse(saved[1], out var y))
        {
            location = new Point(x, y);
            area = Screen.GetWorkingArea(new Rectangle(location, size));
        }
        Location = new Point(
            Math.Clamp(location.X, area.Left, Math.Max(area.Left, area.Right - size.Width)),
            Math.Clamp(location.Y, area.Top, Math.Max(area.Top, area.Bottom - size.Height)));
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (WindowState != FormWindowState.Normal)
            return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PositionFile)!);
            File.WriteAllText(PositionFile, $"{Left};{Top}");
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Connect();
        keepAlive.Start();
        reconnect.Start();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        ApplySize();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            client.Dispose();
            repeat.Dispose();
            keepAlive.Dispose();
            reconnect.Dispose();
            tip.Dispose();
            label.Dispose();
            small.Dispose();
            normal.Dispose();
            icon.Dispose();
            iconBig.Dispose();
            iconSmall.Dispose();
            housing.Dispose();
            background?.Dispose();
        }
        base.Dispose(disposing);
    }

    private float Zoom => DeviceDpi / 96f;

    private Size PixelSize => new((int)Math.Ceiling(W * Zoom), (int)Math.Ceiling(H * Zoom));

    private void ApplySize()
    {
        ClientSize = PixelSize;
        background?.Dispose();
        background = null;
        Render();
    }

    private void BuildKeys()
    {
        keys.Add(new(new(18, 18, 22, 22), _ => { if (link == Link.Disconnected) Connect(); }, DrawLed,
            Round: true, Flat: true, NeedsConnection: false, Tip: LedTip));
        keys.Add(new(new(222, 16, 30, 30), _ => { TopMost = !TopMost; Render(); },
            (g, r, on) => Glyph(g, TopMost ? IconPinned : IconPin, icon, r, TopMost ? Cyan : Dim),
            Round: true, Flat: true, NeedsConnection: false,
            Tip: () => TopMost ? "Immer im Vordergrund: an" : "Immer im Vordergrund: aus"));
        Key? close = null;
        close = new(new(254, 16, 30, 30), _ => Close(),
            (g, r, _) => Glyph(g, IconClose, iconSmall, r, hot == close ? Red : Dim),
            Round: true, Flat: true, NeedsConnection: false, Tip: () => "Schließen");
        keys.Add(close);

        AddZone(Zone.Right, -35);
        AddZone(Zone.Bottom, 55);
        AddZone(Zone.Left, 145);
        AddZone(Zone.Top, 235);

        keys.Add(new(new(114, 58, 72, 72), _ => SetMode(mode > 0 ? Mode.Idle : lastOn),
            (g, r, on) => Glyph(g, IconPower, iconBig, r, on ? Red : Dim),
            Round: true, Glow: () => mode > 0 ? Red : null));

        AddMode(20, "Video", IconVideo, Mode.Video, () => Cyan);
        AddMode(112, "Farbe", IconColor, Mode.AmbientStatic, () => ToColor(color));
        AddMode(204, "Show", IconShow, Mode.AmbientShow, () => Purple);

        keys.Add(new(new(20, 258, 52, 52), _ => StepBrightness(-5),
            (g, r, on) => Glyph(g, IconMinus, icon, r, on ? Ink : Dim), Repeat: true));
        keys.Add(new(new(228, 258, 52, 52), _ => StepBrightness(+5),
            (g, r, on) => Glyph(g, IconPlus, icon, r, on ? Ink : Dim), Repeat: true));
        keys.Add(new(new(80, 258, 140, 52), p => SetBrightness((int)Math.Round((p.X - 86) / 128f * 20) * 5),
            DrawBrightness, Flat: true));

        for (var i = 0; i < 9; i++)
        {
            var center = new PointF(66 + i % 3 * 84, 372 + i / 3 * 50);
            var bounds = new RectangleF(center.X - 21, center.Y - 21, 42, 42);
            if (i < Palette.Length)
            {
                var c = Palette[i].Color;
                keys.Add(new(bounds, _ => PickColor(c),
                    (g, r, on) => Swatch(g, r, on ? ToColor(c) : Color.FromArgb(90, ToColor(c)), on),
                    Round: true, Glow: () => mode == (int)Mode.AmbientStatic && color == c ? ToColor(c) : null));
            }
            else
            {
                keys.Add(new(bounds, _ => PickCustomColor(),
                    (g, r, on) => Glyph(g, IconMore, icon, r, on ? Ink : Dim), Round: true));
            }
        }

        keys.Add(new(new(20, 518, 44, 44), _ => StepShow(-1),
            (g, r, on) => Glyph(g, IconLeft, icon, r, on ? Ink : Dim), Round: true, Repeat: true));
        keys.Add(new(new(236, 518, 44, 44), _ => StepShow(+1),
            (g, r, on) => Glyph(g, IconRight, icon, r, on ? Ink : Dim), Round: true, Repeat: true));
        keys.Add(new(new(72, 518, 156, 44), _ => SetMode(Mode.AmbientShow), DrawShowName,
            Glow: () => mode == (int)Mode.AmbientShow ? Purple : null));

        keys.Add(new(new(132.33f, 578, 36, 28), _ => WindowState = FormWindowState.Minimized,
            (g, r, _) => Glyph(g, IconMinimize, iconSmall, r, Dim), NeedsConnection: false, Tip: () => "Minimieren"));
    }

    private enum Zone { Top, Bottom, Left, Right }

    private static readonly PointF PowerCenter = new(150, 94);
    private const float ZoneRadius = 49, ZoneSweep = 70;

    private bool IsZoneOn(Zone zone) => zones is { } z && zone switch
    {
        Zone.Top => z.Top,
        Zone.Bottom => z.Bottom,
        Zone.Left => z.Left,
        _ => z.Right,
    };

    private static string ZoneName(Zone zone) => zone switch
    {
        Zone.Top => "oben",
        Zone.Bottom => "unten",
        Zone.Left => "links",
        _ => "rechts",
    };

    private void AddZone(Zone zone, float start)
    {
        var ring = new RectangleF(PowerCenter.X - ZoneRadius, PowerCenter.Y - ZoneRadius, ZoneRadius * 2, ZoneRadius * 2);
        Key? self = null;
        self = new Key(RectangleF.Inflate(ring, 8, 8), _ => ToggleZone(zone), (g, r, on) =>
        {
            var lit = on && IsZoneOn(zone);
            var hover = on && hot == self;
            if (lit)
            {
                using var halo = new Pen(Color.FromArgb(hover ? 70 : 40, ZoneOn), 10f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawArc(halo, ring, start, ZoneSweep);
            }
            var color = lit ? Color.FromArgb(hover ? 255 : 190, ZoneOn) : hover ? ZoneHot : ZoneOff;
            using var pen = new Pen(color, 4f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawArc(pen, ring, start, ZoneSweep);
        },
        Flat: true,
        Hit: p =>
        {
            var dx = p.X - PowerCenter.X;
            var dy = p.Y - PowerCenter.Y;
            var distance = MathF.Sqrt(dx * dx + dy * dy);
            var angle = (MathF.Atan2(dy, dx) * 180 / MathF.PI - start + 720 + 10) % 360;
            return distance is > 41 and < 58 && angle < ZoneSweep + 20;
        },
        Tip: () => zones is null ? $"Zone {ZoneName(zone)}" : $"Zone {ZoneName(zone)}: {(IsZoneOn(zone) ? "an" : "aus")}");
        keys.Add(self);
    }

    private void AddMode(float x, string name, string glyph, Mode m, Func<Color> glow)
    {
        keys.Add(new(new(x, 168, 76, 56), _ => SetMode(m), (g, r, on) =>
        {
            var c = on ? Ink : Dim;
            Glyph(g, glyph, icon, new RectangleF(r.X, r.Y + 6, r.Width, 24), c);
            Centered(g, name, small, new RectangleF(r.X, r.Y + 30, r.Width, 18), c);
        }, Glow: () => mode == (int)m ? glow() : null));
    }

    private void Connect()
    {
        if (connecting)
            return;
        _ = ConnectAsync();
    }

    private async Task ConnectAsync()
    {
        connecting = true;
        link = Link.Searching;
        detail = "Suche Box …";
        Render();
        try
        {
            await client.ConnectAsync(TimeSpan.FromSeconds(15));
            link = Link.Connected;
            detail = "";
        }
        catch (Exception ex)
        {
            link = Link.Disconnected;
            detail = ex.Message;
        }
        connecting = false;
        Render();
    }

    private void Apply(Update u)
    {
        switch (u)
        {
            case ModeUpdate m:
                mode = m.Mode;
                if (Enum.IsDefined((Mode)m.Mode) && m.Mode != (int)Mode.Idle)
                    lastOn = (Mode)m.Mode;
                break;
            case BrightnessUpdate b:
                brightness = b.Percent;
                break;
            case ColorUpdate c:
                color = c.Color;
                break;
            case ShowUpdate s:
                showId = s.Id;
                break;
            case ZoneUpdate z:
                zones = z.Zones;
                break;
        }
        Render();
    }

    private void SetMode(Mode m)
    {
        client.Send(Protocol.SetMode(m));
        mode = (int)m;
        if (m != Mode.Idle)
            lastOn = m;
        Render();
    }

    private void StepBrightness(int delta) =>
        SetBrightness((int)Math.Round(((brightness < 0 ? 50 : brightness) + delta) / 5.0) * 5);

    private void SetBrightness(int value)
    {
        brightness = Math.Clamp(value, 0, 100);
        client.Send(Protocol.SetBrightness(brightness));
        Render();
    }

    private void ToggleZone(Zone zone)
    {
        var z = zones ?? new Zones(true, true, true, true);
        zones = zone switch
        {
            Zone.Top => z with { Top = !z.Top },
            Zone.Bottom => z with { Bottom = !z.Bottom },
            Zone.Left => z with { Left = !z.Left },
            _ => z with { Right = !z.Right },
        };
        client.Send(Protocol.SetZones(zones.Value));
        Render();
    }

    private void PickColor(Rgb c)
    {
        color = c;
        client.Send(Protocol.SetColor(c));
        if (mode != (int)Mode.AmbientStatic)
            SetMode(Mode.AmbientStatic);
        Render();
    }

    private void PickCustomColor()
    {
        using var dialog = new ColorDialog { FullOpen = true, Color = ToColor(color) };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            PickColor(new Rgb(dialog.Color.R, dialog.Color.G, dialog.Color.B));
    }

    private void StepShow(int delta)
    {
        var shows = Protocol.Shows;
        var index = Math.Max(0, shows.ToList().FindIndex(s => s.Id == showId));
        showId = shows[(index + delta + shows.Count) % shows.Count].Id;
        client.Send(Protocol.SetShow(showId));
        if (mode != (int)Mode.AmbientShow)
            SetMode(Mode.AmbientShow);
        Render();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x80000;
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Render();
    }

    private void Render()
    {
        if (!IsHandleCreated)
            return;
        var size = PixelSize;
        using var bitmap = new Bitmap(size.Width, size.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bitmap))
            Draw(g);

        var screen = GetDC(IntPtr.Zero);
        var memory = CreateCompatibleDC(screen);
        var hBitmap = bitmap.GetHbitmap(Color.FromArgb(0));
        var previous = SelectObject(memory, hBitmap);
        try
        {
            var native = new NativeSize { Width = size.Width, Height = size.Height };
            var source = new NativePoint();
            var blend = new BlendFunction { SourceConstantAlpha = 255, AlphaFormat = 1 };
            UpdateLayeredWindow(Handle, screen, IntPtr.Zero, ref native, memory, ref source, 0, ref blend, 2);
        }
        finally
        {
            SelectObject(memory, previous);
            DeleteObject(hBitmap);
            DeleteDC(memory);
            ReleaseDC(IntPtr.Zero, screen);
        }
    }

    private void Draw(Graphics g)
    {
        if (background?.Size != PixelSize)
        {
            background?.Dispose();
            background = RenderBackground();
        }
        g.DrawImage(background, new Rectangle(Point.Empty, background.Size));
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.ScaleTransform(Zoom, Zoom);

        var connected = link == Link.Connected;
        foreach (var key in keys)
        {
            var enabled = connected || !key.NeedsConnection;
            if (!key.Flat)
                DrawFace(g, key, enabled);
            key.Content(g, key.Bounds, enabled);
        }
    }

    private Bitmap RenderBackground()
    {
        var bitmap = new Bitmap(PixelSize.Width, PixelSize.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bitmap);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.ScaleTransform(Zoom, Zoom);
        g.DrawImage(housing, new RectangleF(0, 0, W, H));
        SectionLabel(g, "HELLIGKEIT", 240);
        SectionLabel(g, "FARBE", 336);
        SectionLabel(g, "SHOW", 500);
        return bitmap;
    }

    private void DrawFace(Graphics g, Key key, bool enabled)
    {
        var r = RectangleF.Inflate(key.Bounds, -3, -3);
        var pressed = enabled && key == down;
        if (pressed)
            r.Offset(0, 1);
        var face = !enabled ? Face : pressed ? FaceDown : key == hot ? FaceHot : Face;
        var glow = enabled ? key.Glow?.Invoke() : null;
        if (glow is { } tint)
            face = Blend(face, tint, 0.22f);
        using var path = key.Round ? Ellipse(r) : RoundRect(r, 10);

        if (glow is { } gc)
        {
            for (var i = 3; i >= 1; i--)
            {
                using var halo = new Pen(Color.FromArgb(36 * (4 - i), gc), i * 3f);
                g.DrawPath(halo, path);
            }
        }

        using (var fill = new LinearGradientBrush(RectangleF.Inflate(r, 0, 1), ControlPaint.Light(face, 0.12f), ControlPaint.Dark(face, 0.08f), 90f))
            g.FillPath(fill, path);

        if (glow is null && !pressed)
        {
            var rim = new RectangleF(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2);
            using var top = key.Round ? Ellipse(rim) : RoundRect(rim, 9);
            using var light = new LinearGradientBrush(RectangleF.Inflate(rim, 0, 1), Color.FromArgb(46, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f);
            using var pen = new Pen(light, 1f);
            g.DrawPath(pen, top);
        }

        using var edge = new Pen(glow ?? Color.FromArgb(0x10, 0x11, 0x14), glow is null ? 1f : 1.5f);
        g.DrawPath(edge, path);
    }

    private static Color Blend(Color a, Color b, float t) =>
        Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

    private static Bitmap LoadAsset(string name)
    {
        using var stream = typeof(RemoteForm).Assembly.GetManifestResourceStream("DreamScreenBle.Assets." + name)!;
        return new Bitmap(stream);
    }

    private void DrawLed(Graphics g, RectangleF r, bool _)
    {
        var led = link switch { Link.Connected => Green, Link.Searching => Amber, _ => Red };
        var dot = RectangleF.Inflate(r, -6, -6);
        using (var halo = new SolidBrush(Color.FromArgb(hot?.Tip == LedTip ? 110 : 70, led)))
            g.FillEllipse(halo, RectangleF.Inflate(dot, 3, 3));
        using (var b = new SolidBrush(led))
            g.FillEllipse(b, dot);
    }

    private string LedTip() => link switch
    {
        Link.Connected => "Verbunden mit " + (string.IsNullOrWhiteSpace(client.Name) ? "DreamScreen" : client.Name),
        Link.Searching => "Suche Box …",
        _ => "Getrennt – Klick verbindet neu" + (detail == "" ? "" : "\n" + detail),
    };

    private void DrawBrightness(Graphics g, RectangleF r, bool on)
    {
        var lit = brightness < 0 ? 0 : (int)Math.Round(brightness / 10.0);
        for (var i = 0; i < 10; i++)
        {
            var seg = new RectangleF(r.X + 6 + i * 12.8f, r.Y + 10, 10, 16);
            using var path = RoundRect(seg, 3);
            using var b = new SolidBrush(on && i < lit ? Color.FromArgb(0xF2, 0xE6, 0xC8) : Color.FromArgb(0x26, 0x27, 0x2B));
            g.FillPath(b, path);
        }
        var text = brightness < 0 ? "– %" : $"{brightness} %";
        Centered(g, text, small, new RectangleF(r.X, r.Y + 30, r.Width, 18), on ? Ink : Dim);
    }

    private void DrawShowName(Graphics g, RectangleF r, bool on)
    {
        var name = Protocol.Shows.FirstOrDefault(s => s.Id == showId)?.Name ?? $"Show {showId}";
        Centered(g, name, normal, r, on ? Ink : Dim);
    }

    private void SectionLabel(Graphics g, string text, float y)
    {
        Centered(g, text, label, new RectangleF(0, y, W, 14), Dim);
    }

    private static void Swatch(Graphics g, RectangleF r, Color c, bool glossy)
    {
        var cap = RectangleF.Inflate(r, -7, -7);
        using var path = Ellipse(cap);
        using (var body = new PathGradientBrush(path)
        {
            CenterPoint = new PointF(cap.X + cap.Width * 0.45f, cap.Y + cap.Height * 0.38f),
            CenterColor = Mix(c, Color.White, 0.18f),
            SurroundColors = [Mix(c, Color.Black, 0.3f)],
        })
            g.FillPath(body, path);
        if (!glossy)
            return;

        var white = c.R > 230 && c.G > 230 && c.B > 230;
        var shine = new RectangleF(cap.X + cap.Width * 0.18f, cap.Y + cap.Height * 0.07f, cap.Width * 0.64f, cap.Height * 0.42f);
        using (var shinePath = Ellipse(shine))
        using (var shineBrush = new LinearGradientBrush(RectangleF.Inflate(shine, 0, 1),
            Color.FromArgb(white ? 70 : 150, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
            g.FillPath(shineBrush, shinePath);

        var reflex = new RectangleF(cap.X + cap.Width * 0.22f, cap.Y + cap.Height * 0.74f, cap.Width * 0.56f, cap.Height * 0.18f);
        using (var reflexPath = Ellipse(reflex))
        using (var reflexBrush = new LinearGradientBrush(RectangleF.Inflate(reflex, 0, 1),
            Color.FromArgb(0, 255, 255, 255), Color.FromArgb(white ? 25 : 45, 255, 255, 255), 90f))
            g.FillPath(reflexBrush, reflexPath);

        using var edge = new Pen(Color.FromArgb(90, 0, 0, 0), 1f);
        g.DrawPath(edge, path);
    }

    private static Color Mix(Color a, Color b, float t) => Color.FromArgb(a.A,
        (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

    private static void Glyph(Graphics g, string glyph, Font font, RectangleF r, Color c) => Centered(g, glyph, font, r, c);

    private static void Centered(Graphics g, string text, Font font, RectangleF r, Color c)
    {
        using var b = new SolidBrush(c);
        using var f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(text, font, b, r, f);
    }

    private static void LeftText(Graphics g, string text, Font font, RectangleF r, Color c)
    {
        using var b = new SolidBrush(c);
        using var f = new StringFormat
        {
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap,
        };
        g.DrawString(text, font, b, r, f);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (link == Link.Connected && e.Delta != 0)
            StepBrightness(Math.Sign(e.Delta) * 5);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var key = HitTest(e.Location);
        if (key != hot)
        {
            hot = key;
            Cursor = key is null ? Cursors.Default : Cursors.Hand;
            ShowTip();
            Render();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hot = null;
        tip.Hide(this);
        Render();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
            return;
        down = HitTest(e.Location);
        if (down is null)
        {
            ReleaseCapture();
            SendMessage(Handle, 0xA1, 2, 0);
            return;
        }
        if (down.Repeat)
        {
            down.Click(ToLogical(e.Location));
            repeat.Interval = 400;
            repeat.Start();
        }
        Render();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        repeat.Stop();
        var key = down;
        down = null;
        if (key is not null && !key.Repeat && HitTest(e.Location) == key)
            key.Click(ToLogical(e.Location));
        Render();
    }

    private void ShowTip()
    {
        if (hot?.Tip is not { } text)
        {
            tip.Hide(this);
            return;
        }
        var anchor = Point.Round(new PointF(hot.Bounds.Left * Zoom, (hot.Bounds.Bottom + 6) * Zoom));
        tip.Show(text(), this, anchor, 4000);
    }

    private Key? HitTest(Point p)
    {
        var pt = ToLogical(p);
        var connected = link == Link.Connected;
        return keys.FirstOrDefault(k => (connected || !k.NeedsConnection) && (k.Hit?.Invoke(pt) ?? k.Bounds.Contains(pt)));
    }

    private PointF ToLogical(Point p) => new(p.X / Zoom, p.Y / Zoom);

    private void BeginInvokeSafe(Action action)
    {
        if (IsHandleCreated && !IsDisposed)
            BeginInvoke(action);
    }

    private static Color ToColor(Rgb c) => Color.FromArgb(c.R, c.G, c.B);

    private static GraphicsPath Ellipse(RectangleF r)
    {
        var path = new GraphicsPath();
        path.AddEllipse(r);
        return path;
    }

    private static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        var d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeSize { public int Width, Height; }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct BlendFunction { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, IntPtr pptDst, ref NativeSize psize,
        IntPtr hdcSrc, ref NativePoint pptSrc, int crKey, ref BlendFunction pblend, int dwFlags);

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleDC(IntPtr hDC);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(IntPtr hdc);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
}
