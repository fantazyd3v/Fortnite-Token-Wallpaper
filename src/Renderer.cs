using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: AssemblyTitle("Fortnite Token Wallpaper")]
[assembly: AssemblyDescription("Animated glyph artwork with a rotating gold token")]
[assembly: AssemblyVersion("1.4.3.0")]

internal static class Program
{
    [DllImport("user32.dll")]
    private static extern bool SetProcessDPIAware();

    [STAThread]
    private static void Main(string[] args)
    {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        if (args.Length == 1 && args[0] == "--desktop") { DesktopTheme.Run(); return; }
        if (args.Length >= 4 && args[0] == "--snapshot")
        {
            int width = int.Parse(args[1], CultureInfo.InvariantCulture);
            int height = int.Parse(args[2], CultureInfo.InvariantCulture);
            using (var scene = new Scene())
            using (var image = new Bitmap(width, height, PixelFormat.Format32bppPArgb))
            using (var graphics = Graphics.FromImage(image))
            {
                for (int i = 3; i + 1 < args.Length; i += 2)
                {
                    double time = double.Parse(args[i], CultureInfo.InvariantCulture);
                    scene.Draw(graphics, width, height, time);
                    image.Save(args[i + 1], ImageFormat.Png);
                }
            }
            return;
        }
        Application.Run(new AnimationWindow());
    }
}

internal sealed class AnimationWindow : Form
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    private readonly Scene scene = new Scene();
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly Timer timer = new Timer();
    private bool fullscreen, paused;
    private double pausedAt, timeOffset;
    private Rectangle previousBounds;
    private FormWindowState previousState;

    public AnimationWindow()
    {
        Text = "Fortnite Token Wallpaper";
        BackColor = Color.Black;
        MinimumSize = new Size(590, 350);
        DoubleBuffered = true;
        ResizeRedraw = true;
        KeyPreview = true;
        StartPosition = FormStartPosition.CenterScreen;
        Screen screen = Screen.FromPoint(Cursor.Position);
        Rectangle usable = screen.WorkingArea;
        Rectangle display = screen.Bounds;
        double windowScale = Math.Min(1460.0 / display.Width,
            Math.Min(.88 * usable.Width / display.Width, .89 * usable.Height / display.Height));
        int width = Math.Max(590, (int)(display.Width * windowScale));
        int height = Math.Max(315, (int)(display.Height * windowScale));
        ClientSize = new Size(width, height);
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        timer.Interval = 16;
        timer.Tick += delegate { if (!paused && WindowState != FormWindowState.Minimized) Invalidate(); };
        timer.Start();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int enabled = 1;
        if (DwmSetWindowAttribute(Handle, 20, ref enabled, sizeof(int)) != 0)
            DwmSetWindowAttribute(Handle, 19, ref enabled, sizeof(int));
    }

    private double CurrentTime { get { return paused ? pausedAt : clock.Elapsed.TotalSeconds - timeOffset; } }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (ClientSize.Width > 1 && ClientSize.Height > 1)
            scene.Draw(e.Graphics, ClientSize.Width, ClientSize.Height, CurrentTime);
    }

    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.F11:
                ToggleFullscreen();
                break;
            case Keys.Escape:
                if (fullscreen) ToggleFullscreen();
                else Close();
                break;
            case Keys.Space:
                if (paused) timeOffset = clock.Elapsed.TotalSeconds - pausedAt;
                else pausedAt = CurrentTime;
                paused = !paused;
                Invalidate();
                break;
            default:
                base.OnKeyDown(e);
                return;
        }
        e.Handled = true;
        e.SuppressKeyPress = true;
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) ToggleFullscreen();
        base.OnMouseDoubleClick(e);
    }

    private void ToggleFullscreen()
    {
        SuspendLayout();
        if (!fullscreen)
        {
            Rectangle screen = Screen.FromHandle(Handle).Bounds;
            previousState = WindowState;
            previousBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            WindowState = FormWindowState.Normal;
            FormBorderStyle = FormBorderStyle.None;
            Bounds = screen;
        }
        else
        {
            FormBorderStyle = FormBorderStyle.Sizable;
            Bounds = previousBounds;
            WindowState = previousState;
        }
        fullscreen = !fullscreen;
        ResumeLayout();
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            timer.Dispose();
            scene.Dispose();
        }
        base.Dispose(disposing);
    }
}

internal sealed class Scene : IDisposable
{
    private const float WallpaperWidth = 3840f;
    private const float WallpaperHeight = 2160f;
    private const float CentralCompositionWidth = 2600f;
    private readonly Hands hands = new Hands();
    private readonly Coin coin = new Coin();
    private Bitmap buffer;

    public void Draw(Graphics output, int width, int height, double time)
    {
        Draw(output, new Rectangle(0, 0, width, height), time, false);
    }

    public void Draw(Graphics output, Rectangle target, double time, bool fitToMonitor)
    {
        int width = target.Width, height = target.Height;
        if (buffer == null || buffer.Width != width || buffer.Height != height)
        {
            if (buffer != null) buffer.Dispose();
            buffer = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
        }

        float scale = fitToMonitor ? Math.Min(width / WallpaperWidth, height / WallpaperHeight)
            : Math.Max(width / WallpaperWidth, Math.Min(height / WallpaperHeight, width / CentralCompositionWidth));
        float left = (width - WallpaperWidth * scale) / 2;
        float top = (height - WallpaperHeight * scale) / 2;
        float cx = left + 1915f * scale;
        float cy = top + 1050f * scale;
        float radius = 348f * scale;

        using (Graphics graphic = Graphics.FromImage(buffer))
        {
            graphic.Clear(Color.Black);
        }
        BitmapData data = buffer.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadWrite, buffer.PixelFormat);
        try
        {
            Glow(data, cx, cy, radius);
            hands.Paint(data, left, top, scale, time);
            coin.Paint(data, cx, cy, radius, time);
        }
        finally
        {
            buffer.UnlockBits(data);
        }
        output.DrawImage(buffer, target, 0, 0, width, height, GraphicsUnit.Pixel);
    }

    private static unsafe void Glow(BitmapData image, float cx, float cy, float radius)
    {
        float size = Math.Max(1, radius * 1.12f);
        int x0 = Math.Max(0, (int)(cx - size));
        int x1 = Math.Min(image.Width, (int)(cx + size + 1));
        int y0 = Math.Max(0, (int)(cy - size));
        int y1 = Math.Min(image.Height, (int)(cy + size + 1));
        for (int y = y0; y < y1; y++)
        {
            float dy = (y - cy) / size;
            int* row = (int*)((byte*)image.Scan0 + y * image.Stride);
            for (int x = x0; x < x1; x++)
            {
                float dx = (x - cx) / size;
                float strength = 1f - dx * dx - dy * dy;
                if (strength <= 0) continue;
                strength *= strength * strength;
                row[x] = unchecked((int)0xff000000) | ((int)(28 * strength) << 16)
                    | ((int)(12 * strength) << 8) | (int)(2 * strength);
            }
        }
    }

    public void Dispose()
    {
        if (buffer != null) buffer.Dispose();
    }

    internal static BinaryReader OpenResource(string name)
    {
        return new BinaryReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(name));
    }
}

internal struct GlyphShimmer
{
    private readonly double phase, speed, depth;

    public GlyphShimmer(uint seed, double minimumDepth, double maximumDepth)
    {
        uint value = Mix(seed);
        phase = (value & 65535) * (2 * Math.PI / 65536);
        speed = (3 + ((value >> 16) & 7)) * (2 * Math.PI / 20);
        depth = minimumDepth + (maximumDepth - minimumDepth) * ((value >> 24) / 255.0);
    }

    public double At(double seconds)
    {
        // Different phases, depths and whole harmonics of a shared 20-second loop.
        return 1 - depth * (.5 - .5 * Math.Cos(phase + speed * seconds));
    }

    private static uint Mix(uint value)
    {
        unchecked
        {
            value = (value ^ (value >> 16)) * 0x7feb352du;
            value = (value ^ (value >> 15)) * 0x846ca68bu;
            return value ^ (value >> 16);
        }
    }
}

internal sealed class Hands
{
    private readonly Dot[] dots;
    private readonly GlyphAtlas atlas = new GlyphAtlas(FontStyle.Regular);

    private struct Dot
    {
        public int Y, Glyph;
        public float X, Power;
        public GlyphShimmer Shimmer;
    }

    public Hands()
    {
        using (BinaryReader reader = Scene.OpenResource("hands.bin"))
        {
            reader.ReadUInt32();
            reader.ReadUInt32();
            dots = new Dot[reader.ReadInt32()];
            var random = new Random(94);
            for (int i = 0; i < dots.Length; i++)
            {
                int x = reader.ReadUInt16();
                int y = reader.ReadUInt16();
                float power = reader.ReadByte() / 255f;
                double variation = random.NextDouble();
                int glyph = Math.Max(0, Math.Min(GlyphAtlas.Characters.Length - 1, (int)(power * 5.8 + variation * 3.3)));
                if (power > .38f && variation < .14) glyph = 1;
                // Keep the small gap around the enlarged token at the fingertips.
                float fingertipOffset = x < 1920
                    ? -9f * Math.Max(0, (x - 1240) / 303f)
                    : 25f * Math.Max(0, (2540 - x) / 284f);
                dots[i] = new Dot
                {
                    X = x + fingertipOffset, Y = y, Power = power, Glyph = glyph,
                    Shimmer = new GlyphShimmer((uint)(random.NextDouble() * uint.MaxValue), .26, .48)
                };
            }
        }
    }

    public void Paint(BitmapData image, float left, float top, float scale, double time)
    {
        int fontSize = Math.Max(4, (int)Math.Round(23 * scale));
        atlas.Prepare(fontSize);
        foreach (Dot dot in dots)
        {
            float xCenter = left + dot.X * scale;
            float yCenter = top + dot.Y * scale;
            double light = dot.Shimmer.At(time);
            int gray = (int)Math.Round(Math.Min(255, 28 + 246 * dot.Power) * light);
            atlas.Draw(image, xCenter, yCenter, dot.Glyph, gray, gray, gray);
        }
    }
}

internal sealed class GlyphAtlas
{
    public const string Characters = ".:+*o0#%@";
    private readonly FontStyle style;
    private readonly double inkGamma;
    private byte[][] glyphs;
    private int glyphSize, stampSize;

    public GlyphAtlas(FontStyle style, double inkGamma = 1)
    {
        this.style = style;
        this.inkGamma = inkGamma;
    }

    public unsafe void Prepare(int size)
    {
        if (glyphSize == size) return;
        glyphSize = size;
        stampSize = size + 4;
        glyphs = new byte[Characters.Length][];
        using (var stamp = new Bitmap(stampSize, stampSize, PixelFormat.Format32bppPArgb))
        using (var font = new Font("Consolas", size, style, GraphicsUnit.Pixel))
        using (var format = new StringFormat(StringFormat.GenericTypographic))
        {
            format.Alignment = StringAlignment.Center;
            format.LineAlignment = StringAlignment.Center;
            for (int i = 0; i < Characters.Length; i++)
            {
                using (Graphics graphic = Graphics.FromImage(stamp))
                {
                    graphic.Clear(Color.Transparent);
                    graphic.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    graphic.DrawString(Characters[i].ToString(), font, Brushes.White,
                        new RectangleF(0, 0, stampSize, stampSize), format);
                }
                var pixels = stamp.LockBits(new Rectangle(0, 0, stampSize, stampSize),
                    ImageLockMode.ReadOnly, stamp.PixelFormat);
                byte[] alpha = new byte[stampSize * stampSize];
                int minX = stampSize, minY = stampSize, maxX = -1, maxY = -1;
                for (int y = 0; y < stampSize; y++)
                {
                    byte* row = (byte*)pixels.Scan0 + y * pixels.Stride;
                    for (int x = 0; x < stampSize; x++)
                    {
                        if (row[x * 4 + 3] <= 12) continue;
                        minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
                        minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
                    }
                }
                int shiftX = (stampSize - 1 - minX - maxX) / 2;
                int shiftY = (stampSize - 1 - minY - maxY) / 2;
                for (int y = Math.Max(0, -shiftY); y < Math.Min(stampSize, stampSize - shiftY); y++)
                {
                    byte* row = (byte*)pixels.Scan0 + y * pixels.Stride;
                    for (int x = Math.Max(0, -shiftX); x < Math.Min(stampSize, stampSize - shiftX); x++)
                    {
                        byte coverage = row[x * 4 + 3];
                        if (coverage > 0 && inkGamma != 1)
                            coverage = (byte)Math.Round(255 * Math.Pow(coverage / 255.0, inkGamma));
                        alpha[(y + shiftY) * stampSize + x + shiftX] = coverage;
                    }
                }
                stamp.UnlockBits(pixels);
                if (maxX < 0) alpha[(stampSize / 2) * stampSize + stampSize / 2] = 192;
                glyphs[i] = alpha;
            }
        }
    }

    public unsafe void Draw(BitmapData image, float xCenter, float yCenter, int glyph, int red, int green, int blue)
    {
        int ox = (int)Math.Round(xCenter) - stampSize / 2;
        int oy = (int)Math.Round(yCenter) - stampSize / 2;
        byte[] pixels = glyphs[glyph];
        int x0 = Math.Max(0, -ox), x1 = Math.Min(stampSize, image.Width - ox);
        int y0 = Math.Max(0, -oy), y1 = Math.Min(stampSize, image.Height - oy);
        for (int y = y0; y < y1; y++)
        {
            int* row = (int*)((byte*)image.Scan0 + (oy + y) * image.Stride) + ox;
            for (int x = x0; x < x1; x++)
            {
                int alpha = pixels[y * stampSize + x];
                if (alpha == 0) continue;
                int existing = row[x];
                int r = Math.Max((existing >> 16) & 255, (red * alpha + 127) / 255);
                int g = Math.Max((existing >> 8) & 255, (green * alpha + 127) / 255);
                int b = Math.Max(existing & 255, (blue * alpha + 127) / 255);
                row[x] = unchecked((int)0xff000000) | (r << 16) | (g << 8) | b;
            }
        }
    }
}

internal sealed class Coin
{
    private readonly Vertex[] vertices;
    private readonly byte[] materials;
    private readonly GlyphAtlas atlas = new GlyphAtlas(FontStyle.Bold, .56);
    private int[] colors;
    private float[] depth;
    private byte[] surface;
    private int side, drawRadius;

    private struct Vertex
    {
        public float X,Y,Z,NX,NY,NZ,R,G,B;

        public Vertex(BinaryReader reader)
        {
            X=reader.ReadSingle(); Y=reader.ReadSingle(); Z=reader.ReadSingle();
            NX=reader.ReadSingle(); NY=reader.ReadSingle(); NZ=reader.ReadSingle();
            R=reader.ReadSingle(); G=reader.ReadSingle(); B=reader.ReadSingle();
        }
    }

    private struct Rotation
    {
        private readonly float cosYaw, sinYaw;

        public Rotation(double yaw)
        {
            cosYaw = (float)Math.Cos(yaw);
            sinYaw = (float)Math.Sin(yaw);
        }

        private void Turn(ref float x, ref float z)
        {
            float originalX = x;
            x = cosYaw * x + sinYaw * z;
            z = cosYaw * z - sinYaw * originalX;
        }

        public Vertex Project(Vertex v, float center, float radius)
        {
            Turn(ref v.X, ref v.Z);
            Turn(ref v.NX, ref v.NZ);
            float perspective = 6.8f / (6.8f - v.Z);
            v.X = center + radius * v.X * perspective;
            v.Y = center - radius * v.Y * perspective;
            return v;
        }
    }

    public Coin()
    {
        using (BinaryReader reader = Scene.OpenResource("model.bin"))
        {
            materials = new byte[reader.ReadInt32()];
            vertices = new Vertex[materials.Length * 3];
            for (int i=0;i<materials.Length;i++)
            {
                materials[i]=reader.ReadByte();
                for (int j=0;j<3;j++) vertices[i*3+j]=new Vertex(reader);
            }
        }
    }

    public void Paint(BitmapData image, float x, float y, float radius, double time)
    {
        if (radius < 2) return;
        int desiredRadius = Math.Min(216, Math.Max(32, (int)Math.Ceiling(radius * 1.24)));
        if (desiredRadius != drawRadius)
        {
            drawRadius = desiredRadius;
            side = drawRadius * 2 + 32;
            colors = new int[side*side];
            depth = new float[side*side];
            surface = new byte[side*side];
        }

        Array.Clear(colors, 0, colors.Length);
        Array.Clear(depth, 0, depth.Length);
        double rotation = time * 2 * Math.PI / 9.6;
        var transform = new Rotation(rotation - .15 * Math.Sin(2 * rotation));
        float center = side / 2f;

        for (int i=0;i<materials.Length;i++)
        {
            int j=i*3;
            Vertex a=transform.Project(vertices[j],center,drawRadius);
            Vertex b=transform.Project(vertices[j+1],center,drawRadius);
            Vertex c=transform.Project(vertices[j+2],center,drawRadius);
            Triangle(a,b,c,materials[i],center);
        }

        PaintGlyphs(image, x, y, radius, time);
    }

    private void PaintGlyphs(BitmapData image, float x, float y, float radius, double time)
    {
        float cellWidth = Math.Max(2.75f, radius * .040f);
        float cellHeight = cellWidth * 1.23f;
        atlas.Prepare(Math.Max(4, (int)Math.Round(cellHeight * 1.34)));
        float pixelsPerUnit = drawRadius / radius;
        int columns = (int)Math.Ceiling(radius * 1.13f / cellWidth);
        int rows = (int)Math.Ceiling(radius * 1.13f / cellHeight);

        for (int row = -rows; row <= rows; row++)
        {
            float yLocal = row * cellHeight;
            for (int col = -columns; col <= columns; col++)
            {
                float xLocal = col * cellWidth;
                float xScreen = x + xLocal * .969f;
                int r = 0, g = 0, b = 0, weight = 0, enamel = 0;
                for (int dy = -1; dy <= 1; dy++)
                {
                    int sampleY = (int)(side * .5f + (yLocal + dy * cellHeight * .28f) * pixelsPerUnit);
                    if (sampleY < 0 || sampleY >= side) continue;
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int sampleX = (int)(side * .5f + (xLocal + dx * cellWidth * .28f) * pixelsPerUnit);
                        if (sampleX < 0 || sampleX >= side) continue;
                        int index = sampleY * side + sampleX;
                        int color = colors[index];
                        if (color == 0) continue;
                        int sampleWeight = dx == 0 && dy == 0 ? 3 : 1;
                        weight += sampleWeight;
                        if (surface[index] == 5) enamel += sampleWeight;
                        r += ((color >> 16) & 255) * sampleWeight;
                        g += ((color >> 8) & 255) * sampleWeight;
                        b += (color & 255) * sampleWeight;
                    }
                }
                if (weight < 2) continue;

                uint hash = unchecked((uint)((col + 103) * 3266489917u ^ (row + 107) * 2246822519u));
                hash ^= hash >> 13;
                int palette = (int)(hash % 11);
                float flicker = (float)new GlyphShimmer(hash, .12, .28).At(time);
                bool isEnamel = (enamel >= 3 && enamel * 2 >= weight) || enamel >= 5;
                if (isEnamel)
                {
                    atlas.Draw(image, xScreen, y+yLocal, palette < 5 ? 6 : 8,
                        (int)(255*flicker), (int)(254*flicker), (int)(243*flicker));
                    continue;
                }

                float edge = weight >= 6 ? 1 : .48f + weight * .086f;
                float strength = flicker * edge * 1.17f / weight;
                int luminance = (r + g * 2 + b) / (4 * weight);
                int glyph;
                if (weight < 5) glyph = palette < 5 ? 1 : 2;
                else if (luminance < 82) glyph = palette < 4 ? 1 : palette < 8 ? 2 : 4;
                else if (luminance < 138) glyph = palette < 3 ? 2 : palette < 7 ? 4 : palette < 9 ? 5 : 7;
                else glyph = palette < 2 ? 3 : palette < 5 ? 5 : palette < 8 ? 6 : palette < 10 ? 7 : 8;
                atlas.Draw(image, xScreen, y+yLocal, glyph, Math.Min(255,(int)(r*strength)), Math.Min(255,(int)(g*strength)),
                    Math.Min(255,(int)(b*strength)));
            }
        }
    }

    private void Triangle(Vertex a, Vertex b, Vertex c, int material, float center)
    {
        float area=(b.X-a.X)*(c.Y-a.Y)-(b.Y-a.Y)*(c.X-a.X);
        if (area >= -.0005f) return;

        int x0=Math.Max(0,(int)Math.Floor(Math.Min(a.X,Math.Min(b.X,c.X))));
        int x1=Math.Min(side-1,(int)Math.Ceiling(Math.Max(a.X,Math.Max(b.X,c.X))));
        int y0=Math.Max(0,(int)Math.Floor(Math.Min(a.Y,Math.Min(b.Y,c.Y))));
        int y1=Math.Min(side-1,(int)Math.Ceiling(Math.Max(a.Y,Math.Max(b.Y,c.Y))));
        float inv=1/area;
        float uStep=(b.Y-c.Y)*inv, vStep=(c.Y-a.Y)*inv;
        float uCol=(c.X-b.X)*inv, vCol=(a.X-c.X)*inv;
        float uBase=((c.X-b.X)*(y0+.5f-b.Y)-(c.Y-b.Y)*(x0+.5f-b.X))*inv;
        float vBase=((a.X-c.X)*(y0+.5f-c.Y)-(a.Y-c.Y)*(x0+.5f-c.X))*inv;

        for(int y=y0; y<=y1; y++,uBase+=uCol,vBase+=vCol)
        {
            float u=uBase, v=vBase;
            int offset=y*side+x0;
            float height=(center-y)/drawRadius;
            for(int x=x0; x<=x1; x++,offset++,u+=uStep,v+=vStep)
            {
                float w=1-u-v;
                if(u<-.00002f || v<-.00002f || w<-.00002f) continue;
                float z=2+u*a.Z+v*b.Z+w*c.Z;
                if (z<=depth[offset]) continue;
                depth[offset]=z;
                surface[offset]=(byte)material;
                colors[offset]=Shade(material,
                    u*a.NX+v*b.NX+w*c.NX,u*a.NY+v*b.NY+w*c.NY,u*a.NZ+v*b.NZ+w*c.NZ,
                    u*a.R+v*b.R+w*c.R,u*a.G+v*b.G+w*c.G,u*a.B+v*b.B+w*c.B,height);
            }
        }
    }

    private static float Positive(float value) { return Math.Max(0, value); }
    private static int Tone(float value) { return (int)(255 * Math.Min(1, Positive(value)) + .5f); }

    private static int Shade(int material, float nx, float ny, float nz, float r, float g, float b, float height)
    {
        float unit=1f/(float)Math.Sqrt(nx*nx+ny*ny+nz*nz);
        nx*=unit; ny*=unit; nz*=unit;
        float diffuse=Positive(-.49f*nx+.54f*ny+.68f*nz);
        float rim=Positive(.78f*nx+.21f*ny+.38f*nz);
        float elevation=Positive(.47f+.54f*height);
        float rx=2*nz*nx, ry=2*nz*ny, rz=2*nz*nz-1;
        float reflected=Positive(-.44f*rx+.49f*ry+.75f*rz);
        float square=reflected*reflected;
        float tight=square*square;
        float window=Positive(1f-1.28f*Math.Abs(rx+.32f)-1.22f*Math.Abs(ry-.46f))*Positive(nz);

        float light=.32f+.51f*diffuse+.11f*rim+.16f*elevation;
        float cream=.072f*tight+.13f*window*window;
        if (material==0)
        {
            light+=.07f+.12f*elevation;
            cream+=.10f*elevation*elevation;
        }
        else if (material==1)
        {
            light+=.075f;
            cream+=.24f*tight*tight+.11f*window;
        }
        else if (material==2)
        {
            light=.32f+.50f*diffuse+.15f*elevation;
            cream=.045f*tight;
        }
        else if (material==3)
        {
            light=.40f+.49f*diffuse+.13f*rim+.12f*elevation;
            cream=.098f*tight+.19f*window*window;
        }
        else if (material==4)
        {
            light=.58f+.33f*diffuse+.11f*elevation+.11f*rim;
            cream=.14f*square+.24f*tight*tight+.17f*window*window;
        }
        else if (material==5)
        {
            light=.72f+.27f*diffuse+.14f*rim+.07f*elevation;
            cream=.04f;
        }

        int red=Tone(light*r+cream);
        int green=Tone(light*g+.89f*cream);
        int blue=Tone(light*b+.67f*cream);
        return unchecked((int)0xff000000)|(red<<16)|(green<<8)|blue;
    }

}

