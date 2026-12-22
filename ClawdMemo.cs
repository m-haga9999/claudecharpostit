// Clawd めも: a sticky note for tomorrow's plans, with a tiny Clawd charm in the corner.
// Build with build.ps1 (uses the C# compiler that ships with Windows).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("Clawd めも")]
[assembly: System.Reflection.AssemblyProduct("Clawd めも")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.0")]

static class Art
{
    public static readonly Color Paper = Color.FromArgb(255, 244, 178);
    public static readonly Color Strip = Color.FromArgb(248, 229, 140);
    public static readonly Color Edge = Color.FromArgb(226, 204, 110);
    public static readonly Color Ink = Color.FromArgb(43, 42, 40);
    public static readonly Color Soft = Color.FromArgb(150, 136, 90);
    public static readonly Color Orange = Color.FromArgb(217, 119, 87);

    // Clawd, as Claude Code draws him with block characters.
    static readonly string[] ART = { " ▐▛███▜▌", "▝▜█████▛▘", "  ▘▘ ▝▝" };
    public const int Cols = 18, Rows = 6; // in quarter cells

    static string Quarters(char c)
    {
        switch (c)
        {
            case '█': return "1111";
            case '▐': return "0101";
            case '▌': return "1010";
            case '▛': return "1110";
            case '▜': return "1101";
            case '▝': return "0100";
            case '▘': return "1000";
            default: return "0000";
        }
    }

    // Draws Clawd with his top-left corner at (x0, y0); each quarter is pw x ph.
    public static void Clawd(Graphics g, Brush b, float x0, float y0, float pw, float ph)
    {
        var old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.None;
        for (int r = 0; r < ART.Length; r++)
            for (int c = 0; c < ART[r].Length; c++)
            {
                string q = Quarters(ART[r][c]);
                for (int i = 0; i < 4; i++)
                    if (q[i] == '1')
                        g.FillRectangle(b, x0 + (c * 2 + i % 2) * pw, y0 + (r * 2 + i / 2) * ph, pw, ph);
            }
        g.SmoothingMode = old;
    }

    // The app icon: a sticky note with Clawd in its corner.
    public static Bitmap IconBitmap(int n)
    {
        var bmp = new Bitmap(n, n, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        using (var paper = new SolidBrush(Paper))
        using (var strip = new SolidBrush(Strip))
        using (var ink = new Pen(Soft, 10))
        using (var orange = new SolidBrush(Orange))
        {
            g.Clear(Color.Transparent);
            g.ScaleTransform(n / 256f, n / 256f);
            g.FillRectangle(paper, 16, 16, 224, 224);
            g.FillRectangle(strip, 16, 16, 224, 40);
            g.DrawLine(ink, 44, 92, 212, 92);
            g.DrawLine(ink, 44, 128, 190, 128);
            g.DrawLine(ink, 44, 164, 120, 164);
            Clawd(g, orange, 124, 168, 6, 10);
        }
        return bmp;
    }

    // Writes a .ico holding one 256px PNG image (supported since Windows Vista).
    public static void SaveIco(string path)
    {
        using (var bmp = IconBitmap(256))
        using (var ms = new MemoryStream())
        {
            bmp.Save(ms, ImageFormat.Png);
            byte[] png = ms.ToArray();
            using (var w = new BinaryWriter(File.Create(path)))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)1);
                w.Write((byte)0); w.Write((byte)0); w.Write((byte)0); w.Write((byte)0);
                w.Write((short)1); w.Write((short)32); w.Write(png.Length); w.Write(22);
                w.Write(png);
            }
        }
    }
}

class MemoForm : Form
{
    static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ClawdMemo");
    static readonly string MemoFile = Path.Combine(Dir, "memo.txt");
    static readonly string Cfg = Path.Combine(Dir, "settings.ini");
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string RunName = "ClawdMemo";
    const string FirstMemo = "明日の予定：契約台帳の作成タスク";

    readonly float dpi;
    readonly RichTextBox box = new RichTextBox();
    readonly System.Windows.Forms.Timer saveTimer = new System.Windows.Forms.Timer();
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    readonly ToolStripMenuItem topItem, startItem;
    readonly ToolStripMenuItem[] sizeItems;
    readonly float[] sizes = { 11f, 13f, 16f };
    readonly ToolTip tip = new ToolTip();
    Font smallFont;
    float fontSize = 13f;
    DateTime updated = DateTime.Now;
    int hover; // 0 none, 1 pin, 2 close, 3 minimize

    int Px(float v) { return (int)Math.Round(v * dpi); }
    int StripH { get { return Px(26); } }
    int FootH { get { return Px(38); } } // tall enough that the text box never covers Clawd
    int Pad { get { return Px(8); } }
    Rectangle CloseRect { get { return new Rectangle(ClientSize.Width - Px(28), 0, Px(28), StripH); } }
    Rectangle MinRect { get { return new Rectangle(ClientSize.Width - Px(54), 0, Px(26), StripH); } }
    Rectangle PinRect { get { return new Rectangle(ClientSize.Width - Px(80), 0, Px(26), StripH); } }

    public MemoForm()
    {
        using (var g = CreateGraphics()) dpi = g.DpiX / 96f;
        Text = "Clawd めも";
        FormBorderStyle = FormBorderStyle.None;
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Art.Paper;
        StartPosition = FormStartPosition.Manual;
        MinimumSize = new Size(Px(170), Px(130));
        smallFont = new Font("Yu Gothic UI", 8.5f);
        using (var b = Art.IconBitmap(64)) Icon = Icon.FromHandle(b.GetHicon());

        box.BorderStyle = BorderStyle.None;
        box.BackColor = Art.Paper;
        box.ForeColor = Art.Ink;
        box.ScrollBars = RichTextBoxScrollBars.Vertical;
        box.DetectUrls = false;
        box.AcceptsTab = true;
        box.TextChanged += (s, e) => { updated = DateTime.Now; saveTimer.Stop(); saveTimer.Start(); Invalidate(FootRect()); };
        box.KeyDown += OnBoxKeyDown;
        var boxMenu = new ContextMenuStrip();
        boxMenu.Items.Add("切り取り", null, (s, e) => box.Cut());
        boxMenu.Items.Add("コピー", null, (s, e) => box.Copy());
        boxMenu.Items.Add("貼り付け", null, (s, e) => PastePlain());
        boxMenu.Items.Add(new ToolStripSeparator());
        boxMenu.Items.Add("すべて選択", null, (s, e) => box.SelectAll());
        box.ContextMenuStrip = boxMenu;
        Controls.Add(box);

        topItem = new ToolStripMenuItem("最前面に表示", null, (s, e) => { TopMost = !TopMost; SaveSettings(); Invalidate(); });
        var sizeMenu = new ToolStripMenuItem("文字の大きさ");
        string[] names = { "小", "中", "大" };
        sizeItems = new ToolStripMenuItem[sizes.Length];
        for (int i = 0; i < sizes.Length; i++)
        {
            float v = sizes[i];
            sizeItems[i] = new ToolStripMenuItem(names[i], null, (s, e) => { SetFont(v); SaveSettings(); });
            sizeMenu.DropDownItems.Add(sizeItems[i]);
        }
        startItem = new ToolStripMenuItem("Windows の起動時に表示", null, (s, e) => ToggleStartup());
        menu.Items.Add(topItem);
        menu.Items.Add(sizeMenu);
        menu.Items.Add(startItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("閉じる", null, (s, e) => Close());
        menu.Opening += (s, e) =>
        {
            topItem.Checked = TopMost;
            startItem.Checked = IsStartup();
            for (int i = 0; i < sizes.Length; i++) sizeItems[i].Checked = sizes[i] == fontSize;
        };

        saveTimer.Interval = 700;
        saveTimer.Tick += (s, e) => { saveTimer.Stop(); SaveMemo(); };

        LoadSettings();
        LoadMemo();
        SetFont(fontSize);
        LayoutBox();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
            cp.Style |= 0x20000;      // WS_MINIMIZEBOX: clicking the taskbar button minimizes too
            return cp;
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        box.Focus();
        box.Select(box.TextLength, 0); // cursor at the end, ready to add a line
    }

    // ---------- text ----------

    void SetFont(float pt)
    {
        fontSize = pt;
        int start = box.SelectionStart, len = box.SelectionLength;
        box.Font = new Font("Yu Gothic UI", pt);
        box.SelectAll();
        box.SelectionFont = box.Font;
        box.SelectionColor = Art.Ink;
        box.Select(start, len);
    }

    void OnBoxKeyDown(object sender, KeyEventArgs e)
    {
        // paste as plain text, so the note keeps its own look
        if ((e.Control && e.KeyCode == Keys.V) || (e.Shift && e.KeyCode == Keys.Insert))
        {
            PastePlain();
            e.Handled = e.SuppressKeyPress = true;
        }
    }

    void PastePlain()
    {
        if (Clipboard.ContainsText()) box.SelectedText = Clipboard.GetText().Replace("\r\n", "\n");
    }

    void LoadMemo()
    {
        try
        {
            if (File.Exists(MemoFile))
            {
                box.Text = File.ReadAllText(MemoFile, Encoding.UTF8).Replace("\r\n", "\n");
                updated = File.GetLastWriteTime(MemoFile);
                return;
            }
        }
        catch { }
        box.Text = FirstMemo;
        updated = DateTime.Now;
        SaveMemo();
    }

    void SaveMemo()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(MemoFile, box.Text.Replace("\n", "\r\n"), new UTF8Encoding(false));
        }
        catch { }
    }

    // ---------- layout and drawing ----------

    void LayoutBox()
    {
        box.Bounds = new Rectangle(Pad + Px(2), StripH + Px(6), ClientSize.Width - 2 * Pad - Px(2), ClientSize.Height - StripH - Px(6) - FootH);
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); if (box != null && WindowState != FormWindowState.Minimized) LayoutBox(); }

    Rectangle FootRect() { return new Rectangle(0, ClientSize.Height - FootH, ClientSize.Width, FootH); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        int w = ClientSize.Width, h = ClientSize.Height;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        using (var sb = new SolidBrush(Art.Strip)) g.FillRectangle(sb, 0, 0, w, StripH);
        using (var ep = new Pen(Art.Edge)) g.DrawRectangle(ep, 0, 0, w - 1, h - 1);

        // pin (stay on top), minimize and close buttons
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var hb = new SolidBrush(Art.Edge))
        {
            if (hover == 1) g.FillRectangle(hb, PinRect);
            if (hover == 2) g.FillRectangle(hb, CloseRect);
            if (hover == 3) g.FillRectangle(hb, MinRect);
        }
        var pc = new PointF(PinRect.X + PinRect.Width / 2f, PinRect.Y + PinRect.Height / 2f);
        float pr = Px(4.5f);
        if (TopMost)
            using (var ob = new SolidBrush(Art.Orange)) g.FillEllipse(ob, pc.X - pr, pc.Y - pr, 2 * pr, 2 * pr);
        else
            using (var op = new Pen(Art.Soft, Px(1.4f))) g.DrawEllipse(op, pc.X - pr, pc.Y - pr, 2 * pr, 2 * pr);
        var cc = new PointF(CloseRect.X + CloseRect.Width / 2f, CloseRect.Y + CloseRect.Height / 2f);
        float cr = Px(4.5f);
        using (var xp = new Pen(Art.Soft, Px(1.6f)))
        {
            g.DrawLine(xp, cc.X - cr, cc.Y - cr, cc.X + cr, cc.Y + cr);
            g.DrawLine(xp, cc.X - cr, cc.Y + cr, cc.X + cr, cc.Y - cr);
            float mx = MinRect.X + MinRect.Width / 2f;
            g.DrawLine(xp, mx - cr, cc.Y, mx + cr, cc.Y);
        }

        // footer: when it was last edited, and the little Clawd charm in the corner
        using (var tb = new SolidBrush(Art.Soft))
            g.DrawString(updated.ToString("M/d HH:mm") + " 更新", smallFont, tb, Pad, h - Px(22));
        float pw = Math.Max(2, Px(2)), ph = pw * 2; // whole pixels, same 1:2 dots as the clock
        using (var ob = new SolidBrush(Art.Orange))
            Art.Clawd(g, ob, w - Px(10) - pw * Art.Cols, h - Px(8) - ph * Art.Rows, pw, ph);
    }

    // ---------- window behaviour: drag by the strip, resize at the edges ----------

    protected override void WndProc(ref Message m)
    {
        const int WM_NCHITTEST = 0x84, WM_NCRBUTTONUP = 0xA5;
        if (m.Msg == WM_NCHITTEST)
        {
            long lp = m.LParam.ToInt64();
            var p = PointToClient(new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF)));
            int gr = Px(6), w = ClientSize.Width, h = ClientSize.Height;
            bool l = p.X < gr, r = p.X >= w - gr, t = p.Y < gr, b = p.Y >= h - gr;
            int hit;
            if (t && l) hit = 13; else if (t && r) hit = 14; else if (b && l) hit = 16; else if (b && r) hit = 17;
            else if (l) hit = 10; else if (r) hit = 11; else if (t) hit = 12; else if (b) hit = 15;
            else if (p.Y < StripH && !PinRect.Contains(p) && !MinRect.Contains(p) && !CloseRect.Contains(p)) hit = 2; // HTCAPTION
            else hit = 1; // HTCLIENT
            m.Result = (IntPtr)hit;
            return;
        }
        if (m.Msg == WM_NCRBUTTONUP && m.WParam.ToInt64() == 2) { menu.Show(Cursor.Position); return; }
        base.WndProc(ref m);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = PinRect.Contains(e.Location) ? 1 : CloseRect.Contains(e.Location) ? 2 : MinRect.Contains(e.Location) ? 3 : 0;
        if (h != hover)
        {
            hover = h;
            Invalidate(new Rectangle(PinRect.X, 0, PinRect.Width + MinRect.Width + CloseRect.Width, StripH));
            tip.SetToolTip(this, h == 1 ? (TopMost ? "最前面: オン" : "最前面: オフ") : h == 2 ? "閉じる（メモは保存されます）" : h == 3 ? "最小化" : "");
        }
    }

    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (hover != 0) { hover = 0; Invalidate(); } }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Right) { menu.Show(this, e.Location); return; }
        if (e.Button != MouseButtons.Left) return;
        if (PinRect.Contains(e.Location)) { TopMost = !TopMost; SaveSettings(); Invalidate(); tip.SetToolTip(this, TopMost ? "最前面: オン" : "最前面: オフ"); }
        else if (MinRect.Contains(e.Location)) WindowState = FormWindowState.Minimized;
        else if (CloseRect.Contains(e.Location)) Close();
    }

    // ---------- settings ----------

    bool IsStartup()
    {
        using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue(RunName) != null;
    }

    void ToggleStartup()
    {
        try
        {
            using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                if (IsStartup()) k.DeleteValue(RunName, false);
                else k.SetValue(RunName, "\"" + Application.ExecutablePath + "\"");
        }
        catch { }
    }

    void LoadSettings()
    {
        int w = Px(280), h = Px(220), sx = int.MinValue, sy = int.MinValue;
        bool top = true;
        try
        {
            if (File.Exists(Cfg))
                foreach (var line in File.ReadAllLines(Cfg))
                {
                    var kv = line.Split(new[] { '=' }, 2);
                    float n;
                    if (kv.Length != 2 || !float.TryParse(kv[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out n)) continue;
                    if (kv[0] == "x") sx = (int)n;
                    else if (kv[0] == "y") sy = (int)n;
                    else if (kv[0] == "w") w = (int)n;
                    else if (kv[0] == "h") h = (int)n;
                    else if (kv[0] == "top") top = n == 1;
                    else if (kv[0] == "font" && sizes.Contains(n)) fontSize = n;
                }
        }
        catch { }
        var area = Screen.PrimaryScreen.WorkingArea;
        var r = new Rectangle(sx, sy, w, h);
        if (sx == int.MinValue || !Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(r)))
            r = new Rectangle(area.Right - w - Px(24), area.Top + Px(24), w, h);
        Bounds = r;
        TopMost = top;
    }

    void SaveSettings()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            // while minimized, Left/Top are off-screen placeholders, so save the normal position
            var r = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            File.WriteAllLines(Cfg, new[] {
                "x=" + r.Left, "y=" + r.Top, "w=" + r.Width, "h=" + r.Height,
                "top=" + (TopMost ? "1" : "0"), "font=" + fontSize.ToString(ci) });
        }
        catch { }
    }

    protected override void OnResizeEnd(EventArgs e) { base.OnResizeEnd(e); SaveSettings(); }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        saveTimer.Stop();
        SaveMemo();
        SaveSettings();
        base.OnFormClosing(e);
    }

    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--make-icon") { Art.SaveIco(args[1]); return; }
        SetProcessDPIAware();
        bool created;
        using (var mutex = new Mutex(true, "ClawdMemo.SingleInstance", out created))
        {
            if (!created) return; // already open
            Application.EnableVisualStyles();
            Application.Run(new MemoForm());
        }
    }
}
