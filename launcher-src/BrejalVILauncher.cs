using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace BrejalVILauncher
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    internal static class Native
    {
        public const int WM_NCLBUTTONDOWN = 0xA1;
        public const int HTCAPTION = 0x2;
        public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        public const int DWMWCP_ROUND = 2;

        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
    }

    internal sealed class RoundedPanel : Panel
    {
        public int Radius { get; set; }
        public Color FillColor { get; set; }
        public Color FillColor2 { get; set; }
        public Color BorderColor { get; set; }
        public int BorderWidth { get; set; }

        public RoundedPanel()
        {
            DoubleBuffered = true;
            Radius = 14;
            FillColor = Color.FromArgb(20, 23, 33);
            FillColor2 = Color.Empty;
            BorderColor = Color.FromArgb(39, 45, 64);
            BorderWidth = 1;
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Gfx.RoundedRect(rect, Radius))
            {
                if (FillColor2 != Color.Empty)
                {
                    using (var brush = new LinearGradientBrush(ClientRectangle, FillColor, FillColor2, 22f))
                        e.Graphics.FillPath(brush, path);
                }
                else
                {
                    using (var brush = new SolidBrush(FillColor))
                        e.Graphics.FillPath(brush, path);
                }
                if (BorderWidth > 0 && BorderColor != Color.Transparent)
                {
                    using (var pen = new Pen(BorderColor, BorderWidth))
                        e.Graphics.DrawPath(pen, path);
                }
            }
            base.OnPaint(e);
        }
    }

    internal sealed class ModernButton : Control
    {
        public int Radius { get; set; }
        public Color NormalColor { get; set; }
        public Color NormalColor2 { get; set; }
        public Color HoverColor { get; set; }
        public Color BorderCol { get; set; }
        public bool IsActive { get; set; }

        private bool _hover;
        private bool _down;

        public ModernButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            Radius = 10;
            NormalColor = Color.FromArgb(30, 35, 50);
            NormalColor2 = Color.Empty;
            HoverColor = Color.FromArgb(42, 49, 69);
            BorderCol = Color.FromArgb(50, 58, 82);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Gfx.RoundedRect(rect, Radius))
            {
                Color c1 = _down ? ControlPaint.Dark(HoverColor, 0.08f)
                         : (_hover ? HoverColor : NormalColor);

                if (!_hover && !_down && NormalColor2 != Color.Empty)
                {
                    using (var brush = new LinearGradientBrush(ClientRectangle, NormalColor, NormalColor2, 0f))
                        e.Graphics.FillPath(brush, path);
                }
                else
                {
                    using (var brush = new SolidBrush(c1))
                        e.Graphics.FillPath(brush, path);
                }

                if (BorderCol != Color.Transparent)
                {
                    using (var pen = new Pen(IsActive ? Color.FromArgb(148, 120, 255) : BorderCol, 1))
                        e.Graphics.DrawPath(pen, path);
                }
            }

            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    internal sealed class LogoBox : Control
    {
        public Image LogoImage { get; set; }
        public int Radius { get; set; }

        public LogoBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Radius = 18;
            Cursor = Cursors.Default;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            var rect = new RectangleF(1f, 1f, Width - 2f, Height - 2f);

            using (var path = Gfx.RoundedRect(rect, Radius))
            {
                if (LogoImage != null)
                {
                    float scale = Math.Min((float)Width / LogoImage.Width, (float)Height / LogoImage.Height);
                    float dw = LogoImage.Width * scale;
                    float dh = LogoImage.Height * scale;
                    e.Graphics.DrawImage(LogoImage, (Width - dw) / 2f, (Height - dh) / 2f, dw, dh);
                }
                else
                {
                    using (var brush = new LinearGradientBrush(ClientRectangle, Color.FromArgb(124, 92, 255), Color.FromArgb(56, 189, 248), 135f))
                        e.Graphics.FillPath(brush, path);
                    using (var pen = new Pen(Color.FromArgb(140, 255, 255, 255), 1.2f))
                        e.Graphics.DrawPath(pen, path);
                    using (var font = new Font("Segoe UI", Height * 0.27f, FontStyle.Bold))
                    {
                        TextRenderer.DrawText(e.Graphics, "BVI", font, ClientRectangle, Color.White,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    }
                }
            }
        }
    }

    internal static class Gfx
    {
        public static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            float d = radius * 2f;
            var path = new GraphicsPath();
            if (radius <= 0f) { path.AddRectangle(r); return path; }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly string _rootDir;
        private readonly string _launcherSrcDir;
        private readonly string _settingsFile;

        private const string CurrentVersionTag = "v0.7.1-beta";
        private const string RepoReleasesUrl = "https://github.com/BrejalVI/BrejalVI-Beta/releases/latest";
        private const string RepoLatestApiUrl = "https://api.github.com/repos/BrejalVI/BrejalVI-Beta/releases/latest";
        private const string DonateUrl = "https://tipa.ai/BrejalVI";

        // Navigation
        private ModernButton _tabHome;
        private ModernButton _tabGraphics;
        private ModernButton _tabMods;
        private ModernButton _tabUpdate;
        private ModernButton _tabTools;
        private Panel _pageHome;
        private Panel _pageGraphics;
        private Panel _pageMods;
        private Panel _pageUpdate;
        private Panel _pageTools;

        // Mods Controls
        private ListView _lvMods;
        private CheckBox _chkNoMods;
        private Label _lblModsInfo;

        // Update & Scan Controls
        private ListView _lvScan;
        private Label _lblUpdateStatus;
        private Label _lblScanSummary;

        // Logo & Header
        private LogoBox _logoHero;
        private LogoBox _logoMini;
        private Label _lblExeStatus;
        private Label _lblProfileSummary;
        private Label _lblFooter;

        // Controls
        private TextBox _txtGameDir;
        private ComboBox _cmbEngine;
        private ComboBox _cmbUpscaler;
        private ComboBox _cmbFg;
        private ComboBox _cmbConsole;
        private ComboBox _cmbFps;
        private ComboBox _cmbAniso;
        private NumericUpDown _numStream;
        private NumericUpDown _numCard;
        private CheckBox _chkShaderExtra;
        private CheckBox _chkAmdShaderOpt;
        private CheckBox _chkMeasure;
        private CheckBox _chkSkipIntro;
        private CheckBox _chkNoKeepDrawn;
        private CheckBox _chkHdr;
        private CheckBox _chkVsync;
        private CheckBox _chkMenus60;
        private CheckBox _chkFrameWarp;
        private CheckBox _chkAntiLag;
        private CheckBox _chkBoost;
        private ComboBox _cmbHostCache;
        private readonly List<string> _boostClosedPaths = new List<string>();

        // Stats
        private Label _lblStatFps;
        private Label _lblStatP50;
        private Label _lblStatVram;
        private Label _lblStatRam;
        private Label _lblStatMeta;

        // Palette
        private static readonly Color BgDark = Color.FromArgb(11, 13, 19);
        private static readonly Color HeaderDark = Color.FromArgb(16, 18, 28);
        private static readonly Color CardBg = Color.FromArgb(19, 22, 32);
        private static readonly Color CardBg2 = Color.FromArgb(24, 21, 40);
        private static readonly Color CardBorder = Color.FromArgb(39, 45, 64);
        private static readonly Color InputBg = Color.FromArgb(28, 32, 46);
        private static readonly Color TextPrimary = Color.FromArgb(244, 246, 251);
        private static readonly Color TextMuted = Color.FromArgb(148, 163, 184);
        private static readonly Color Accent = Color.FromArgb(124, 92, 255);
        private static readonly Color AccentHover = Color.FromArgb(140, 112, 255);
        private static readonly Color CyanAccent = Color.FromArgb(56, 189, 248);
        private static readonly Color PlayGreen1 = Color.FromArgb(22, 199, 108);
        private static readonly Color PlayGreen2 = Color.FromArgb(16, 163, 127);
        private static readonly Color PlayGreenHover = Color.FromArgb(34, 216, 124);
        private static readonly Color WarnAmber = Color.FromArgb(251, 191, 36);

        private sealed class OptionItem
        {
            public string Value { get; private set; }
            public string Label { get; private set; }
            public OptionItem(string value, string label) { Value = value; Label = label; }
            public override string ToString() { return Label; }
        }

        public MainForm()
        {
            _rootDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            _launcherSrcDir = Path.Combine(_rootDir, "launcher-src");
            _settingsFile = Path.Combine(_rootDir, "launcher-settings.ini");

            Text = "BrejalVI Beta 0.7.3";
            ClientSize = new Size(860, 560);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgDark;
            ForeColor = TextPrimary;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            DoubleBuffered = true;

            BuildChrome();
            BuildHomePage();
            BuildGraphicsPage();
            BuildModsPage();
            BuildUpdatePage();
            BuildToolsPage();

            LoadSettings();
            LoadLogo();
            RefreshExeStatus();
            RefreshLatestMetrics();
            RefreshModsList();
            RunFileScan();
            UpdateProfileSummary();
            SwitchTab(0);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int val = Native.DWMWCP_ROUND;
                Native.DwmSetWindowAttribute(Handle, Native.DWMWA_WINDOW_CORNER_PREFERENCE, ref val, sizeof(int));
            }
            catch { /* Windows 10 fallback */ }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(Color.FromArgb(46, 52, 74), 1))
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            using (var lg = new LinearGradientBrush(new Rectangle(0, 0, Width, 3), Color.FromArgb(255, 68, 152), Color.FromArgb(34, 211, 238), 0f))
                e.Graphics.FillRectangle(lg, 0, 0, Width, 3);
        }

        private void DragWindow(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Native.ReleaseCapture();
                Native.SendMessage(Handle, Native.WM_NCLBUTTONDOWN, Native.HTCAPTION, 0);
            }
        }

        private void BuildChrome()
        {
            // Top bar
            var topBar = new Panel { Location = new Point(1, 2), Size = new Size(Width - 2, 58), BackColor = HeaderDark };
            topBar.MouseDown += DragWindow;

            _logoMini = new LogoBox { Location = new Point(16, 10), Size = new Size(106, 39), Radius = 0 };
            _logoMini.MouseDown += DragWindow;
            topBar.Controls.Add(_logoMini);

            var badge = new RoundedPanel
            {
                Location = new Point(128, 20),
                Size = new Size(44, 20),
                Radius = 6,
                FillColor = Color.FromArgb(220, 56, 138),
                FillColor2 = Accent,
                BorderWidth = 0
            };
            badge.Controls.Add(new Label
            {
                Text = "BETA",
                Font = new Font("Segoe UI", 7.3f, FontStyle.Bold),
                ForeColor = Color.White,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent
            });
            topBar.Controls.Add(badge);

            // Nav tabs
            _tabHome = CreateNavButton("Início", 190, 13, 78);
            _tabGraphics = CreateNavButton("Gráficos", 274, 13, 88);
            _tabMods = CreateNavButton("Mods", 368, 13, 76);
            _tabUpdate = CreateNavButton("Update", 450, 13, 84);
            _tabTools = CreateNavButton("Ferramentas", 540, 13, 112);
            _tabHome.Click += (s, e) => SwitchTab(0);
            _tabGraphics.Click += (s, e) => SwitchTab(1);
            _tabMods.Click += (s, e) => SwitchTab(2);
            _tabUpdate.Click += (s, e) => SwitchTab(3);
            _tabTools.Click += (s, e) => SwitchTab(4);
            topBar.Controls.AddRange(new Control[] { _tabHome, _tabGraphics, _tabMods, _tabUpdate, _tabTools });

            // Window controls
            var btnMin = new ModernButton
            {
                Text = "—",
                Location = new Point(Width - 88, 14),
                Size = new Size(34, 30),
                Radius = 8,
                NormalColor = Color.Transparent,
                HoverColor = Color.FromArgb(40, 46, 66),
                BorderCol = Color.Transparent
            };
            btnMin.Click += (s, e) => WindowState = FormWindowState.Minimized;
            topBar.Controls.Add(btnMin);

            var btnClose = new ModernButton
            {
                Text = "✕",
                Location = new Point(Width - 48, 14),
                Size = new Size(34, 30),
                Radius = 8,
                NormalColor = Color.Transparent,
                HoverColor = Color.FromArgb(220, 53, 69),
                BorderCol = Color.Transparent
            };
            btnClose.Click += (s, e) => { SaveSettings(); Close(); };
            topBar.Controls.Add(btnClose);

            var sep = new Panel { Location = new Point(0, 57), Size = new Size(Width - 2, 1), BackColor = CardBorder };
            topBar.Controls.Add(sep);
            Controls.Add(topBar);

            // Footer
            _lblFooter = new Label
            {
                Text = "F9: painel de desempenho   •   F10: menu gráfico no jogo   •   Alt+Enter: tela cheia",
                Font = new Font("Segoe UI", 8f),
                ForeColor = TextMuted,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(Width - 48, 22),
                Location = new Point(24, Height - 28)
            };
            Controls.Add(_lblFooter);
        }

        private ModernButton CreateNavButton(string text, int x, int y, int w)
        {
            return new ModernButton
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, 32),
                Radius = 9,
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                NormalColor = Color.Transparent,
                HoverColor = Color.FromArgb(34, 40, 58),
                BorderCol = Color.Transparent,
                ForeColor = TextMuted
            };
        }

        private void SwitchTab(int index)
        {
            _pageHome.Visible = (index == 0);
            _pageGraphics.Visible = (index == 1);
            _pageMods.Visible = (index == 2);
            _pageUpdate.Visible = (index == 3);
            _pageTools.Visible = (index == 4);

            ModernButton[] tabs = { _tabHome, _tabGraphics, _tabMods, _tabUpdate, _tabTools };
            for (int i = 0; i < tabs.Length; i++)
            {
                bool active = (i == index);
                tabs[i].IsActive = active;
                tabs[i].NormalColor = active ? Color.FromArgb(36, 30, 62) : Color.Transparent;
                tabs[i].BorderCol = active ? Accent : Color.Transparent;
                tabs[i].ForeColor = active ? TextPrimary : TextMuted;
                tabs[i].Invalidate();
            }
            if (index == 2) RefreshModsList();
            if (index == 3) RunFileScan();
            UpdateProfileSummary();
        }

        private void BuildHomePage()
        {
            _pageHome = new Panel { Location = new Point(24, 76), Size = new Size(812, 448), BackColor = Color.Transparent };

            // Hero Card (Vice City subtle gradient glow)
            var hero = new RoundedPanel
            {
                Location = new Point(0, 0),
                Size = new Size(812, 186),
                Radius = 18,
                FillColor = Color.FromArgb(30, 16, 38),
                FillColor2 = Color.FromArgb(14, 24, 42),
                BorderColor = Color.FromArgb(92, 54, 126)
            };

            _logoHero = new LogoBox { Location = new Point(26, 28), Size = new Size(344, 128), Radius = 0 };
            hero.Controls.Add(_logoHero);

            var lblHeroTitle = new Label
            {
                Text = "BETA 0.7.3  •  MOTOR NATIVO v3.1.18",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(255, 118, 178),
                AutoSize = true,
                Location = new Point(394, 18),
                BackColor = Color.Transparent
            };
            hero.Controls.Add(lblHeroTitle);

            var lblHeroSub = new Label
            {
                Text = "Xbox Series → Windows  •  Otimizado para AMD RX 7600",
                Font = new Font("Segoe UI", 9.6f),
                ForeColor = TextMuted,
                AutoSize = true,
                Location = new Point(394, 42),
                BackColor = Color.Transparent
            };
            hero.Controls.Add(lblHeroSub);

            _lblProfileSummary = new Label
            {
                Text = "FSR 4 Quality+ (0.72x)  •  XeSS FG 2x + XeLL  •  Series S  •  16x AF",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = CyanAccent,
                AutoSize = false,
                Size = new Size(394, 20),
                Location = new Point(394, 66),
                BackColor = Color.Transparent
            };
            hero.Controls.Add(_lblProfileSummary);

            _lblExeStatus = new Label
            {
                Text = "verificando...",
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold),
                ForeColor = PlayGreen1,
                AutoSize = false,
                Size = new Size(394, 20),
                Location = new Point(394, 90),
                BackColor = Color.Transparent
            };
            hero.Controls.Add(_lblExeStatus);

            var lblDonate = new Label
            {
                Text = "Deixe sua ajuda pelo trabalho de otimizar",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(255, 198, 224),
                AutoSize = true,
                Location = new Point(394, 117),
                BackColor = Color.Transparent
            };
            hero.Controls.Add(lblDonate);

            var btnDonate = new ModernButton
            {
                Text = "Faça sua doação",
                Location = new Point(394, 138),
                Size = new Size(192, 34),
                Radius = 10,
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                NormalColor = Color.FromArgb(220, 56, 138),
                NormalColor2 = Accent,
                HoverColor = Color.FromArgb(245, 76, 160),
                BorderCol = Color.FromArgb(255, 130, 192),
                ForeColor = Color.White
            };
            btnDonate.Click += (s, e) => OpenUrl(DonateUrl);
            var tipDonate = new ToolTip();
            tipDonate.SetToolTip(btnDonate, DonateUrl);
            hero.Controls.Add(btnDonate);

            _pageHome.Controls.Add(hero);

            // KPI Row (4 cards)
            int kw = 191, gap = 16, ky = 204;
            _lblStatFps = CreateKpiCard(_pageHome, 0, ky, kw, 98, "FPS MÉDIO (BASE)", "-", PlayGreen1);
            _lblStatP50 = CreateKpiCard(_pageHome, kw + gap, ky, kw, 98, "FPS MEDIANO (p50)", "-", CyanAccent);
            _lblStatVram = CreateKpiCard(_pageHome, (kw + gap) * 2, ky, kw, 98, "VRAM PICO", "-", TextPrimary);
            _lblStatRam = CreateKpiCard(_pageHome, (kw + gap) * 3, ky, kw, 98, "RAM COMMIT PICO", "-", TextPrimary);

            _lblStatMeta = new Label
            {
                Text = "Última sessão: carregando...",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = TextMuted,
                Location = new Point(4, 310),
                Size = new Size(640, 20)
            };
            _pageHome.Controls.Add(_lblStatMeta);

            var btnRefresh = new ModernButton
            {
                Text = "Atualizar Métricas",
                Location = new Point(664, 306),
                Size = new Size(148, 28),
                Radius = 8,
                Font = new Font("Segoe UI", 8.2f, FontStyle.Bold),
                NormalColor = CardBg,
                HoverColor = InputBg,
                BorderCol = CardBorder,
                ForeColor = TextMuted
            };
            btnRefresh.Click += (s, e) => { RefreshExeStatus(); RefreshLatestMetrics(); };
            _pageHome.Controls.Add(btnRefresh);

            // Bottom Launch Bar
            var launchCard = new RoundedPanel
            {
                Location = new Point(0, 344),
                Size = new Size(812, 96),
                Radius = 16,
                FillColor = CardBg,
                BorderColor = CardBorder
            };

            launchCard.Controls.Add(new Label
            {
                Text = "PASTA DO JOGO",
                Font = new Font("Segoe UI", 7.6f, FontStyle.Bold),
                ForeColor = Accent,
                AutoSize = true,
                Location = new Point(18, 14),
                BackColor = Color.Transparent
            });

            _txtGameDir = new TextBox
            {
                Location = new Point(18, 38),
                Size = new Size(368, 28),
                BackColor = InputBg,
                ForeColor = TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.5f),
                Text = ""
            };
            launchCard.Controls.Add(_txtGameDir);

            var btnBrowse = new ModernButton
            {
                Text = "Procurar",
                Location = new Point(394, 35),
                Size = new Size(86, 32),
                Radius = 9,
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold),
                NormalColor = InputBg,
                HoverColor = Color.FromArgb(42, 48, 68),
                BorderCol = CardBorder
            };
            btnBrowse.Click += (s, e) =>
            {
                using (var dlg = new FolderBrowserDialog { Description = "Selecione a pasta que contem game_scarlett_master.exe", SelectedPath = _txtGameDir.Text })
                {
                    if (dlg.ShowDialog() == DialogResult.OK) _txtGameDir.Text = dlg.SelectedPath;
                }
            };
            launchCard.Controls.Add(btnBrowse);

            var btnShaders = new ModernButton
            {
                Text = "Shaders",
                Location = new Point(490, 20),
                Size = new Size(122, 56),
                Radius = 14,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                NormalColor = Color.FromArgb(40, 32, 72),
                NormalColor2 = Color.FromArgb(24, 48, 76),
                HoverColor = Color.FromArgb(58, 44, 98),
                BorderCol = CyanAccent,
                ForeColor = CyanAccent
            };
            btnShaders.Click += (s, e) => LaunchGame(true);
            var tipShaders = new ToolTip();
            tipShaders.SetToolTip(btnShaders, "Compila e salva o cache de shaders e pipelines com suas configuracoes atuais e fecha sozinho ao concluir.");
            launchCard.Controls.Add(btnShaders);

            var btnPlay = new ModernButton
            {
                Text = "▶   JOGAR",
                Location = new Point(622, 20),
                Size = new Size(172, 56),
                Radius = 14,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                NormalColor = PlayGreen1,
                NormalColor2 = PlayGreen2,
                HoverColor = PlayGreenHover,
                BorderCol = Color.Transparent,
                ForeColor = Color.White
            };
            btnPlay.Click += (s, e) => LaunchGame(false);
            launchCard.Controls.Add(btnPlay);

            _pageHome.Controls.Add(launchCard);
            Controls.Add(_pageHome);
        }

        private Label CreateKpiCard(Control parent, int x, int y, int w, int h, string title, string value, Color valColor)
        {
            var card = new RoundedPanel { Location = new Point(x, y), Size = new Size(w, h), Radius = 14, FillColor = CardBg, BorderColor = CardBorder };
            card.Controls.Add(new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 7.3f, FontStyle.Bold),
                ForeColor = TextMuted,
                Location = new Point(16, 16),
                Size = new Size(w - 32, 16),
                BackColor = Color.Transparent
            });
            var lblVal = new Label
            {
                Text = value,
                Font = new Font("Segoe UI", 21f, FontStyle.Bold),
                ForeColor = valColor,
                Location = new Point(14, 38),
                Size = new Size(w - 28, 42),
                BackColor = Color.Transparent
            };
            card.Controls.Add(lblVal);
            parent.Controls.Add(card);
            return lblVal;
        }

        private void BuildGraphicsPage()
        {
            _pageGraphics = new Panel { Location = new Point(24, 76), Size = new Size(812, 448), BackColor = Color.Transparent, Visible = false };

            // Quick Quality Presets strip
            var presetBar = new RoundedPanel { Location = new Point(0, 0), Size = new Size(812, 54), Radius = 14, FillColor = CardBg, BorderColor = CardBorder };
            presetBar.Controls.Add(new Label
            {
                Text = "PERFIL RÁPIDO",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = Accent,
                AutoSize = true,
                Location = new Point(18, 19),
                BackColor = Color.Transparent
            });

            var btnPresetFps = CreatePresetButton("8 GB Campeão", 124, 10, 142, CyanAccent);
            btnPresetFps.Click += (s, e) => ApplyQualityPreset("max-fps");
            var btnPresetBal = CreatePresetButton("Equilibrado", 274, 10, 144, PlayGreen1);
            btnPresetBal.Click += (s, e) => ApplyQualityPreset("balanced");
            var btnPresetHigh = CreatePresetButton("Visual Alto", 426, 10, 144, Accent);
            btnPresetHigh.Click += (s, e) => ApplyQualityPreset("high-visual");
            presetBar.Controls.AddRange(new Control[] { btnPresetFps, btnPresetBal, btnPresetHigh });

            presetBar.Controls.Add(new Label
            {
                Text = "Aplica settings.ini + opções abaixo",
                Font = new Font("Segoe UI", 8f),
                ForeColor = TextMuted,
                Location = new Point(580, 18),
                Size = new Size(216, 20),
                TextAlign = ContentAlignment.MiddleRight,
                BackColor = Color.Transparent
            });
            _pageGraphics.Controls.Add(presetBar);

            var cardLeft = new RoundedPanel { Location = new Point(0, 66), Size = new Size(462, 294), Radius = 16, FillColor = CardBg, BorderColor = CardBorder };
            cardLeft.Controls.Add(CreateSectionTitle("RENDERIZAÇÃO & UPSCALING", 20, 14));

            int y = 44;
            AddComboRow(cardLeft, "Upscaler:", y, out _cmbUpscaler, new[]
            {
                new OptionItem("fsr4-quality", "FSR 4 — Quality (0.667x — ideal 8 GB / +FPS)"),
                new OptionItem("fsr4-72", "FSR 4 — Quality+ (0.72x / 1376×784 — nitidez 8 GB)"),
                new OptionItem("fsr4-ultraq", "FSR 4 — Ultra Quality (0.77x)"),
                new OptionItem("fsr4-85", "FSR 4 — 0.85x (1632×918 → 1080p)"),
                new OptionItem("fsr4-native", "FSR 4 — Native AA (1080p real)"),
                new OptionItem("xbox-native", "Xbox Nativo (TAA original)"),
                new OptionItem("fsr3-quality", "FSR 3.1 — Quality")
            }); y += 46;

            AddComboRow(cardLeft, "Frame Gen:", y, out _cmbFg, new[]
            {
                new OptionItem("xess-fg", "Intel XeSS FG 2x + XeLL (sem recorte sob carros — ideal 8 GB)"),
                new OptionItem("amd-proxy", "AMD FSR 3.1 FG 2x (104 MB VRAM)"),
                new OptionItem("off", "Desligado (sem FG)")
            }); y += 46;

            AddComboRow(cardLeft, "Console:", y, out _cmbConsole, new[]
            {
                new OptionItem("series-s", "Xbox Series S (seguro 8 GB)"),
                new OptionItem("series-x", "Xbox Series X (experimental 1080p)")
            }); y += 46;

            AddComboRow(cardLeft, "FPS base:", y, out _cmbFps, new[]
            {
                new OptionItem("30", "30 FPS (~60 mostrados com FG 2x)"),
                new OptionItem("40", "40 FPS"),
                new OptionItem("60", "60 FPS (destravado)")
            }); y += 46;

            AddComboRow(cardLeft, "Anisotropia:", y, out _cmbAniso, new[]
            {
                new OptionItem("16", "16x (texturas nítidas, custo quase zero)"),
                new OptionItem("8", "8x"),
                new OptionItem("4", "4x"),
                new OptionItem("title", "Padrão do jogo")
            });

            _pageGraphics.Controls.Add(cardLeft);

            var cardRight = new RoundedPanel { Location = new Point(480, 66), Size = new Size(332, 294), Radius = 16, FillColor = CardBg, BorderColor = CardBorder };
            cardRight.Controls.Add(CreateSectionTitle("MOTOR NATIVO & MEMÓRIA", 20, 14));

            cardRight.Controls.Add(CreateFieldLabel("Stream Budget (MB):", 20, 42));
            _numStream = CreateNumeric(192, 38, 118, 0, 6236, 2200, 100);
            cardRight.Controls.Add(_numStream);

            cardRight.Controls.Add(CreateFieldLabel("Card Budget (MB):", 20, 74));
            _numCard = CreateNumeric(192, 70, 118, 3000, 16384, 6800, 100);
            cardRight.Controls.Add(_numCard);

            cardRight.Controls.Add(CreateFieldLabel("Motor:", 20, 106));
            _cmbEngine = new ComboBox
            {
                Location = new Point(108, 102),
                Size = new Size(202, 26),
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(28, 32, 46),
                ForeColor = TextPrimary,
                Font = new Font("Segoe UI", 8.8f)
            };
            _cmbEngine.Items.Add(new OptionItem("native", "Nativo v3.1.18 (D3D12 direto)"));
            _cmbEngine.Items.Add(new OptionItem("normal", "Normal (clancy.exe)"));
            _cmbEngine.SelectedIndex = (File.Exists(Path.Combine(_rootDir, @"bin\native\clancy-game.exe")) || File.Exists(Path.Combine(_rootDir, @"bin\native\clancy-native.exe"))) ? 0 : 1;
            cardRight.Controls.Add(_cmbEngine);

            _chkShaderExtra = CreateCheck("Shader-Extra (AMD)", 20, 140, true);
            _chkShaderExtra.Size = new Size(150, 22);
            _chkHdr = CreateCheck("HDR10", 180, 140, false);
            _chkHdr.Size = new Size(132, 22);

            _chkAmdShaderOpt = CreateCheck("Leituras avanç. (NV)", 20, 166, false);
            _chkAmdShaderOpt.Size = new Size(155, 22);
            _chkVsync = CreateCheck("V-Sync", 180, 166, false);
            _chkVsync.Size = new Size(132, 22);

            _chkSkipIntro = CreateCheck("Pular intro", 20, 192, true);
            _chkSkipIntro.Size = new Size(150, 22);
            _chkMenus60 = CreateCheck("Menus 60 FPS", 180, 192, false);
            _chkMenus60.Size = new Size(132, 22);

            _chkFrameWarp = CreateCheck("Frame Warp", 20, 218, false);
            _chkFrameWarp.Size = new Size(150, 22);
            _chkAntiLag = CreateCheck("Anti-Lag 2 (AMD)", 180, 218, false);
            _chkAntiLag.Size = new Size(132, 22);

            _chkMeasure = CreateCheck("Medir tempo por shader (CSV)", 20, 244, false);
            _chkMeasure.Size = new Size(280, 22);

            cardRight.Controls.AddRange(new Control[] { _chkShaderExtra, _chkHdr, _chkAmdShaderOpt, _chkVsync, _chkSkipIntro, _chkMenus60, _chkFrameWarp, _chkAntiLag, _chkMeasure });

            cardRight.Controls.Add(new Label
            {
                Text = "Nativo v3.1.18: 6800 MB = Automático Windows (ideal 8 GB).",
                Font = new Font("Segoe UI", 7.8f),
                ForeColor = TextMuted,
                Location = new Point(20, 269),
                Size = new Size(292, 20),
                BackColor = Color.Transparent
            });

            _pageGraphics.Controls.Add(cardRight);

            // Save + Boost + HostCache + Play bar
            var bar = new RoundedPanel { Location = new Point(0, 372), Size = new Size(812, 68), Radius = 16, FillColor = CardBg, BorderColor = CardBorder };
            var btnSave = new ModernButton
            {
                Text = "Salvar Configurações",
                Location = new Point(18, 15),
                Size = new Size(192, 38),
                Radius = 10,
                NormalColor = Color.FromArgb(46, 38, 80),
                HoverColor = AccentHover,
                BorderCol = Accent
            };
            btnSave.Click += (s, e) => { SaveSettings(); UpdateProfileSummary(); _lblFooter.Text = "Configurações salvas em launcher-settings.ini!"; };
            bar.Controls.Add(btnSave);

            _chkBoost = CreateCheck("Modo Boost (fecha apps/Steam/Adrenalin)", 224, 9, true);
            _chkBoost.Size = new Size(326, 22);
            bar.Controls.Add(_chkBoost);

            bar.Controls.Add(new Label
            {
                Text = "Cache RAM→VRAM:",
                Font = new Font("Segoe UI", 8.4f, FontStyle.Bold),
                ForeColor = TextMuted,
                Location = new Point(224, 38),
                Size = new Size(120, 20),
                BackColor = Color.Transparent
            });
            _cmbHostCache = new ComboBox
            {
                Location = new Point(346, 35),
                Size = new Size(202, 24),
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(28, 32, 46),
                ForeColor = TextPrimary,
                Font = new Font("Segoe UI", 8.4f)
            };
            _cmbHostCache.Items.Add(new OptionItem("512", "512 MB (ideal 16 GB RAM)"));
            _cmbHostCache.Items.Add(new OptionItem("auto", "Automático (até 1024 MB)"));
            _cmbHostCache.Items.Add(new OptionItem("256", "256 MB (mínimo RAM)"));
            _cmbHostCache.Items.Add(new OptionItem("1024", "1024 MB"));
            _cmbHostCache.Items.Add(new OptionItem("0", "Desligado"));
            _cmbHostCache.SelectedIndex = 0;
            bar.Controls.Add(_cmbHostCache);

            var btnPlay2 = new ModernButton
            {
                Text = "▶   SALVAR E JOGAR",
                Location = new Point(564, 13),
                Size = new Size(230, 42),
                Radius = 11,
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                NormalColor = PlayGreen1,
                NormalColor2 = PlayGreen2,
                HoverColor = PlayGreenHover,
                BorderCol = Color.Transparent
            };
            btnPlay2.Click += (s, e) => LaunchGame();
            bar.Controls.Add(btnPlay2);

            _pageGraphics.Controls.Add(bar);
            Controls.Add(_pageGraphics);
        }

        private ModernButton CreatePresetButton(string text, int x, int y, int w, Color border)
        {
            return new ModernButton
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, 34),
                Radius = 9,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                NormalColor = Color.FromArgb(29, 34, 50),
                HoverColor = Color.FromArgb(44, 50, 74),
                BorderCol = border,
                ForeColor = TextPrimary
            };
        }

        private static Dictionary<string, string> BuildWinning8GbPatch()
        {
            var patch = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            patch["frame_rate"] = "60";
            patch["upscaler"] = "fsr";
            patch["upscaler_mode"] = "quality"; // CLANCY_UPSCALER_SCALE=0.72 applies 0.72x without INI warning
            patch["fsr4_model"] = "int8";
            patch["upscaler_sharpening"] = "0.9";
            patch["hdr"] = "off";
            patch["frame_generation"] = "2x";
            patch["frame_generator"] = "xess";
            patch["antilag2"] = "off";
            patch["texture_detail"] = "default";
            patch["sharper_textures"] = "on";
            patch["supersampling"] = "off";
            patch["ray_tracing"] = "hardware";
            patch["full_reflections"] = "default";
            patch["crowd_density"] = "50%";
            patch["traffic_density"] = "50%";
            patch["draw_distance"] = "90%";
            patch["car_detail_distance"] = "75%";
            patch["neutral_probe"] = "off";
            patch["color_clarity"] = "0.2";
            patch["color_contrast"] = "1.1";
            patch["color_saturation"] = "1.1";
            patch["vsync"] = "off";
            patch["vignette"] = "off";
            patch["film_grain"] = "off";
            patch["lens_flares"] = "off";
            patch["depth_of_field"] = "off";
            patch["heat_haze"] = "off";
            patch["motion_blur"] = "off";
            // Proven 8 GB VRAM + 16 GB RAM profile on v3.1.18 (0.72x FSR 4 INT8 + XeSS FG 2x + Pack Series X Leve)
            patch["global_illumination_quality"] = "low";
            patch["bvh_quality"] = "low";
            patch["mirror_quality"] = "low";
            patch["reflection_quality"] = "medium";
            patch["lighting_quality"] = "high";
            patch["subsurface_scatter_quality"] = "high";
            patch["pom_quality"] = "high";
            patch["volumetrics_quality"] = "default";
            patch["deepsurface_quality"] = "low";
            patch["hair_gpu_memory_budget"] = "low";
            patch["grass_lod"] = "0.5";
            patch["object_detail_distance"] = "1";
            patch["texture_distance_all"] = "0.75";
            patch["texture_distance_hd_models"] = "1";
            patch["rt_lod_light_shadows"] = "off";
            patch["rt_dynamic_shadows"] = "default";
            patch["shadow_grass_shadows"] = "low";
            patch["shadow_long_shadows"] = "off";
            patch["shadow_particle_shadows"] = "off";
            patch["small_cull_threshold"] = "default";
            patch["shadow_soft_shadows"] = "high";
            patch["shadow_alpha_shadow_quality"] = "medium";
            patch["directional_shadow_quality"] = "high";
            patch["tree_quality"] = "medium";
            patch["imposter_quality"] = "default";
            patch["vehicle_texture_limit"] = "default";
            patch["weapon_texture_limit"] = "default";
            patch["people_texture_limit"] = "default";
            patch["people_props_texture_limit"] = "default";
            patch["alpha_transmission"] = "high";
            patch["decal_quality"] = "high";
            patch["ssro_sample_count"] = "2";
            patch["texture_upgrades_a_frame"] = "default";
            patch["texture_level_bias"] = "default";
            patch["volumetrics_lighting_quality"] = "default";
            patch["water_lighting_quality"] = "high";
            patch["water_simulation_quality"] = "default";
            patch["water_surface_wave_sim_quality"] = "high";
            patch["map_msaa"] = "on";
            patch["vrs_enabled"] = "default";
            patch["tree_tessellation_enabled"] = "default";
            return patch;
        }

        private static void WriteDefault8GbSettingsIfMissing(string settingsPath)
        {
            if (File.Exists(settingsPath)) return;
            try
            {
                string dir = Path.GetDirectoryName(settingsPath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                var sb = new StringBuilder();
                sb.AppendLine("; BrejalVI Beta 0.7.3 — Perfil 8 GB Campeao + Pack Series X Leve (gerado automaticamente na 1a execucao)");
                sb.AppendLine("[picture]");
                sb.AppendLine("frame_rate = 60");
                sb.AppendLine("upscaler = fsr");
                sb.AppendLine("upscaler_mode = quality");
                sb.AppendLine("fsr4_model = int8");
                sb.AppendLine("upscaler_sharpening = 0.9");
                sb.AppendLine("hdr = off");
                sb.AppendLine("frame_generation = 2x");
                sb.AppendLine("frame_generator = xess");
                sb.AppendLine("antilag2 = off");
                sb.AppendLine("texture_detail = default");
                sb.AppendLine("sharper_textures = on");
                sb.AppendLine("supersampling = off");
                sb.AppendLine("ray_tracing = hardware");
                sb.AppendLine("full_reflections = default");
                sb.AppendLine("crowd_density = 50%");
                sb.AppendLine("traffic_density = 50%");
                sb.AppendLine("draw_distance = 90%");
                sb.AppendLine("car_detail_distance = 75%");
                sb.AppendLine("neutral_probe = off");
                sb.AppendLine("color_clarity = 0.2");
                sb.AppendLine("color_contrast = 1.1");
                sb.AppendLine("color_saturation = 1.1");
                sb.AppendLine("vsync = off");
                sb.AppendLine("vignette = off");
                sb.AppendLine("film_grain = off");
                sb.AppendLine("lens_flares = off");
                sb.AppendLine("depth_of_field = off");
                sb.AppendLine("heat_haze = off");
                sb.AppendLine("motion_blur = off");
                sb.AppendLine();
                sb.AppendLine("[untested]");
                sb.AppendLine("global_illumination_quality = low");
                sb.AppendLine("bvh_quality = low");
                sb.AppendLine("mirror_quality = low");
                sb.AppendLine("reflection_quality = medium");
                sb.AppendLine("lighting_quality = high");
                sb.AppendLine("subsurface_scatter_quality = high");
                sb.AppendLine("pom_quality = high");
                sb.AppendLine("alpha_transmission = high");
                sb.AppendLine("decal_quality = high");
                sb.AppendLine("ssro_sample_count = 2");
                sb.AppendLine("tree_quality = medium");
                sb.AppendLine("water_lighting_quality = high");
                sb.AppendLine("water_surface_wave_sim_quality = high");
                sb.AppendLine("map_msaa = on");
                sb.AppendLine("volumetrics_quality = default");
                sb.AppendLine("deepsurface_quality = low");
                sb.AppendLine("hair_gpu_memory_budget = low");
                sb.AppendLine("grass_lod = 0.5");
                sb.AppendLine("object_detail_distance = 1");
                sb.AppendLine("texture_distance_all = 0.75");
                sb.AppendLine("texture_distance_hd_models = 1");
                sb.AppendLine("rt_lod_light_shadows = off");
                sb.AppendLine("rt_dynamic_shadows = default");
                sb.AppendLine("shadow_grass_shadows = low");
                sb.AppendLine("shadow_long_shadows = off");
                sb.AppendLine("shadow_particle_shadows = off");
                sb.AppendLine("small_cull_threshold = default");
                sb.AppendLine("shadow_soft_shadows = high");
                sb.AppendLine("shadow_alpha_shadow_quality = medium");
                sb.AppendLine("directional_shadow_quality = high");
                File.WriteAllText(settingsPath, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }

        private void ApplyQualityPreset(string id)
        {
            var patch = BuildWinning8GbPatch();
            string label;
            switch (id)
            {
                case "max-fps":
                    if (_cmbEngine != null) SetSelected(_cmbEngine, "native");
                    SetSelected(_cmbUpscaler, "fsr4-72");
                    SetSelected(_cmbFg, "xess-fg");
                    SetSelected(_cmbConsole, "series-s");
                    SetSelected(_cmbFps, "60");
                    SetSelected(_cmbAniso, "16");
                    _numStream.Value = 2200;
                    _numCard.Value = 6800;
                    if (_cmbHostCache != null) SetSelected(_cmbHostCache, "512");
                    if (_chkHdr != null) _chkHdr.Checked = false;
                    if (_chkAntiLag != null) _chkAntiLag.Checked = false;
                    if (_chkBoost != null) _chkBoost.Checked = true;
                    _chkShaderExtra.Checked = true;
                    _chkAmdShaderOpt.Checked = false;
                    if (_chkNoKeepDrawn != null) _chkNoKeepDrawn.Checked = true;
                    label = "8 GB Campeão (FSR 4 0.72x + XeSS FG 2x + Pack Series X Leve)";
                    break;

                case "high-visual":
                    SetSelected(_cmbUpscaler, "fsr4-native");
                    SetSelected(_cmbFg, "amd-proxy");
                    SetSelected(_cmbConsole, "series-s");
                    SetSelected(_cmbFps, "30");
                    SetSelected(_cmbAniso, "16");
                    if (_chkHdr != null) _chkHdr.Checked = false;
                    if (_chkAntiLag != null) _chkAntiLag.Checked = false;
                    _chkShaderExtra.Checked = true;
                    _chkAmdShaderOpt.Checked = false;
                    patch["upscaler_mode"] = "native";
                    patch["texture_detail"] = "full";
                    patch["global_illumination_quality"] = "default";
                    patch["bvh_quality"] = "default";
                    patch["mirror_quality"] = "high";
                    patch["reflection_quality"] = "medium";
                    patch["volumetrics_quality"] = "medium";
                    patch["deepsurface_quality"] = "default";
                    patch["hair_gpu_memory_budget"] = "default";
                    patch["object_detail_distance"] = "1";
                    patch["grass_lod"] = "0.75";
                    patch["texture_distance_all"] = "1";
                    patch["texture_distance_hd_models"] = "1.5";
                    patch["shadow_grass_shadows"] = "default";
                    patch["crowd_density"] = "75%";
                    patch["traffic_density"] = "75%";
                    label = "Visual Alto (12 GB+ • FSR 4 Native AA + FSR 3.1 FG)";
                    break;

                default:
                    SetSelected(_cmbUpscaler, "fsr4-ultraq");
                    SetSelected(_cmbFg, "amd-proxy");
                    SetSelected(_cmbConsole, "series-s");
                    SetSelected(_cmbFps, "30");
                    SetSelected(_cmbAniso, "16");
                    _numStream.Value = 2200;
                    _numCard.Value = 6800;
                    if (_cmbHostCache != null) SetSelected(_cmbHostCache, "512");
                    if (_chkHdr != null) _chkHdr.Checked = false;
                    if (_chkAntiLag != null) _chkAntiLag.Checked = false;
                    _chkShaderExtra.Checked = true;
                    _chkAmdShaderOpt.Checked = false;
                    if (_chkNoKeepDrawn != null) _chkNoKeepDrawn.Checked = true;
                    patch["upscaler_mode"] = "ultra quality";
                    patch["texture_detail"] = "default";
                    patch["mirror_quality"] = "medium";
                    patch["hair_gpu_memory_budget"] = "default";
                    patch["object_detail_distance"] = "1";
                    patch["grass_lod"] = "0.5";
                    patch["texture_distance_all"] = "0.75";
                    patch["texture_distance_hd_models"] = "1";
                    label = "Equilibrado (10–12 GB • FSR 4 Ultra Quality + FSR 3.1 FG)";
                    break;
            }

            int updated = ApplyIniPatch(patch);
            SaveSettings();
            UpdateProfileSummary();
            _lblFooter.Text = string.Format("Perfil {0} aplicado ({1} chaves no settings.ini)!", label, updated);
        }

        private int ApplyIniPatch(Dictionary<string, string> patch)
        {
            var dataIni = Path.Combine(_rootDir, @"data\7952987A\settings.ini");
            var runIni = Path.Combine(_rootDir, @"run-data\7952987A\settings.ini");
            string ini = File.Exists(dataIni) ? dataIni : (File.Exists(runIni) ? runIni : dataIni);
            if (!File.Exists(ini))
            {
                WriteDefault8GbSettingsIfMissing(ini);
            }
            return ApplyIniPatch(ini, patch);
        }

        private int ApplyIniPatch(string ini, Dictionary<string, string> patch)
        {

            var lines = File.ReadAllLines(ini).ToList();
            var applied = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int count = 0;

            for (int i = 0; i < lines.Count; i++)
            {
                var trimmed = lines[i].Trim();
                if (trimmed.Length == 0 || trimmed.StartsWith(";") || trimmed.StartsWith("#") || trimmed.StartsWith("["))
                    continue;
                int eq = trimmed.IndexOf('=');
                if (eq <= 0) continue;
                var key = trimmed.Substring(0, eq).Trim();
                string newVal;
                if (patch.TryGetValue(key, out newVal))
                {
                    lines[i] = key + " = " + newVal;
                    applied.Add(key);
                    count++;
                }
            }

            foreach (var kv in patch)
            {
                if (!applied.Contains(kv.Key))
                {
                    lines.Add(kv.Key + " = " + kv.Value);
                    count++;
                }
            }

            File.WriteAllLines(ini, lines, new UTF8Encoding(false));
            return count;
        }

        private void BuildModsPage()
        {
            _pageMods = new Panel { Location = new Point(24, 76), Size = new Size(812, 448), BackColor = Color.Transparent, Visible = false };

            var header = new RoundedPanel { Location = new Point(0, 0), Size = new Size(812, 74), Radius = 14, FillColor = CardBg, BorderColor = CardBorder };
            header.Controls.Add(CreateSectionTitle("MODS NATIVOS (.ASI / .DLL / .ZIP)", 20, 14));
            _lblModsInfo = new Label
            {
                Text = "Carrega mods (.asi / .dll / .zip completo) da pasta unificada mods\\ — funciona no Motor Nativo e Normal.",
                Font = new Font("Segoe UI", 8.2f),
                ForeColor = TextMuted,
                Location = new Point(20, 38),
                Size = new Size(515, 22),
                BackColor = Color.Transparent
            };
            header.Controls.Add(_lblModsInfo);

            _chkNoMods = new CheckBox
            {
                Text = "Desativar todos os mods (BrejalVI)",
                Location = new Point(542, 34),
                AutoSize = true,
                ForeColor = TextPrimary,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.4f, FontStyle.Bold)
            };
            _chkNoMods.CheckedChanged += (s, e) => RefreshModsList();
            header.Controls.Add(_chkNoMods);
            _pageMods.Controls.Add(header);

            var listCard = new RoundedPanel { Location = new Point(0, 86), Size = new Size(812, 276), Radius = 14, FillColor = CardBg, BorderColor = CardBorder };
            _lvMods = new ListView
            {
                Location = new Point(14, 14),
                Size = new Size(784, 248),
                View = View.Details,
                FullRowSelect = true,
                MultiSelect = false,
                HideSelection = false,
                BackColor = InputBg,
                ForeColor = TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9f)
            };
            _lvMods.Columns.Add("Status", 86);
            _lvMods.Columns.Add("Arquivo do Mod", 204);
            _lvMods.Columns.Add("Tamanho", 68);
            _lvMods.Columns.Add("Pasta", 124);
            _lvMods.Columns.Add("Compatibilidade (Motor)", 280);
            _lvMods.DoubleClick += (s, e) => ToggleSelectedMod();
            listCard.Controls.Add(_lvMods);
            _pageMods.Controls.Add(listCard);

            var bar = new RoundedPanel { Location = new Point(0, 374), Size = new Size(812, 66), Radius = 14, FillColor = CardBg, BorderColor = CardBorder };
            var btnAdd = CreateActionButton("+ Adicionar Mod", 16, 15, 162, PlayGreen1);
            btnAdd.Click += (s, e) => AddModDialog();
            var btnToggle = CreateActionButton("Ativar / Desativar", 188, 15, 154, Accent);
            btnToggle.Click += (s, e) => ToggleSelectedMod();
            var btnRemove = CreateActionButton("Remover", 352, 15, 112, Color.FromArgb(220, 76, 100));
            btnRemove.Click += (s, e) => RemoveSelectedMod();
            var btnOpen = CreateActionButton("Abrir Pasta", 474, 15, 130, CyanAccent);
            btnOpen.Click += (s, e) =>
            {
                string dir = GetPrimaryModsDir();
                Directory.CreateDirectory(dir);
                OpenPath(dir);
            };
            var btnVerify = CreateActionButton("Verificar Mods", 614, 15, 180, PlayGreen1);
            btnVerify.Click += (s, e) => ShowModsCompatibilityReport();
            bar.Controls.AddRange(new Control[] { btnAdd, btnToggle, btnRemove, btnOpen, btnVerify });

            _pageMods.Controls.Add(bar);
            Controls.Add(_pageMods);
        }

        private void BuildUpdatePage()
        {
            _pageUpdate = new Panel { Location = new Point(24, 76), Size = new Size(812, 448), BackColor = Color.Transparent, Visible = false };

            var top = new RoundedPanel { Location = new Point(0, 0), Size = new Size(812, 84), Radius = 14, FillColor = CardBg, BorderColor = CardBorder };
            top.Controls.Add(CreateSectionTitle("ATUALIZAÇÃO DO BREJALVI (GITHUB)", 20, 14));
            _lblUpdateStatus = new Label
            {
                Text = "Versão instalada: " + CurrentVersionTag + "  •  Clique em 'Verificar Atualização' para consultar o GitHub.",
                Font = new Font("Segoe UI", 9f),
                ForeColor = TextPrimary,
                Location = new Point(20, 39),
                Size = new Size(462, 32),
                BackColor = Color.Transparent
            };
            top.Controls.Add(_lblUpdateStatus);

            var btnCheck = CreateActionButton("Verificar Atualização", 492, 24, 166, Accent);
            btnCheck.Click += (s, e) => CheckForUpdatesAsync();
            var btnOpenRel = CreateActionButton("Abrir Releases", 668, 24, 126, CyanAccent);
            btnOpenRel.Click += (s, e) => OpenUrl(RepoReleasesUrl);
            top.Controls.AddRange(new Control[] { btnCheck, btnOpenRel });
            _pageUpdate.Controls.Add(top);

            var scanCard = new RoundedPanel { Location = new Point(0, 96), Size = new Size(812, 268), Radius = 14, FillColor = CardBg, BorderColor = CardBorder };
            scanCard.Controls.Add(CreateSectionTitle("VARREDURA DE ARQUIVOS (FSR / DLSS / XESS / ENGINE)", 20, 13));
            _lblScanSummary = new Label
            {
                Text = "Aguardando varredura...",
                Font = new Font("Segoe UI", 8.2f, FontStyle.Bold),
                ForeColor = CyanAccent,
                Location = new Point(430, 11),
                Size = new Size(364, 20),
                TextAlign = ContentAlignment.MiddleRight,
                BackColor = Color.Transparent
            };
            scanCard.Controls.Add(_lblScanSummary);

            _lvScan = new ListView
            {
                Location = new Point(14, 38),
                Size = new Size(784, 216),
                View = View.Details,
                FullRowSelect = true,
                HideSelection = false,
                BackColor = InputBg,
                ForeColor = TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9f)
            };
            _lvScan.Columns.Add("Componente", 210);
            _lvScan.Columns.Add("Status", 128);
            _lvScan.Columns.Add("Detalhe / Localização", 424);
            scanCard.Controls.Add(_lvScan);
            _pageUpdate.Controls.Add(scanCard);

            var bar = new RoundedPanel { Location = new Point(0, 376), Size = new Size(812, 64), Radius = 14, FillColor = CardBg, BorderColor = CardBorder };
            var btnScan = CreateActionButton("Fazer Varredura", 16, 14, 146, PlayGreen1);
            btnScan.Click += (s, e) => RunFileScan();
            var btnDownloadDeps = CreateActionButton("Baixar FSR / XeSS / DLSS", 172, 14, 224, Accent);
            btnDownloadDeps.Click += (s, e) => DownloadDepsAsync(btnDownloadDeps);
            var btnBin = CreateActionButton("Abrir pasta bin\\", 406, 14, 148, CyanAccent);
            btnBin.Click += (s, e) =>
            {
                string bin = Path.Combine(_rootDir, "bin");
                Directory.CreateDirectory(Path.Combine(bin, "fsr"));
                Directory.CreateDirectory(Path.Combine(bin, "dlss"));
                Directory.CreateDirectory(Path.Combine(bin, "xess"));
                OpenPath(bin);
            };
            bar.Controls.Add(new Label
            {
                Text = "Fontes oficiais AMD / Intel / NVIDIA",
                Font = new Font("Segoe UI", 8.2f),
                ForeColor = TextMuted,
                Location = new Point(564, 22),
                Size = new Size(232, 22),
                TextAlign = ContentAlignment.MiddleRight,
                BackColor = Color.Transparent
            });
            bar.Controls.AddRange(new Control[] { btnScan, btnDownloadDeps, btnBin });
            _pageUpdate.Controls.Add(bar);

            Controls.Add(_pageUpdate);
        }

        private ModernButton CreateActionButton(string text, int x, int y, int w, Color border)
        {
            return new ModernButton
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, 36),
                Radius = 9,
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold),
                NormalColor = Color.FromArgb(30, 35, 52),
                HoverColor = Color.FromArgb(46, 52, 76),
                BorderCol = border,
                ForeColor = TextPrimary
            };
        }

        private string GetActiveExePath()
        {
            var nativeExe = Path.Combine(_rootDir, @"bin\native\clancy-game.exe");
            if (_cmbEngine != null && GetSelected(_cmbEngine) == "native" && File.Exists(nativeExe)) return nativeExe;
            var binExe = Path.Combine(_rootDir, @"bin\clancy.exe");
            var localExe = Path.Combine(_rootDir, "brejalvi.exe");
            var devExe = Path.Combine(_rootDir, @"clancy-src\target\release\brejalvi.exe");
            if (File.Exists(localExe)) return localExe;
            if (File.Exists(binExe)) return binExe;
            if (File.Exists(nativeExe)) return nativeExe;
            return devExe;
        }

        private string GetPrimaryModsDir()
        {
            return Path.Combine(_rootDir, "mods");
        }

        private List<string> GetAllModDirs()
        {
            var dirs = new List<string>();
            Action<string> addUnique = d =>
            {
                if (string.IsNullOrEmpty(d)) return;
                string full;
                try { full = Path.GetFullPath(d); } catch { full = d; }
                if (!dirs.Contains(full, StringComparer.OrdinalIgnoreCase)) dirs.Add(full);
            };

            // Ordem exata lida pelo Motor Nativo (clancy-game.exe) e Motor Normal (brejalvi.exe)
            addUnique(Path.Combine(_rootDir, "mods"));
            addUnique(Path.Combine(_rootDir, @"bin\mods"));
            addUnique(Path.Combine(_rootDir, @"bin\native\mods"));

            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrEmpty(localApp))
                addUnique(Path.Combine(localApp, @"clancy\mods"));

            var exe = GetActiveExePath();
            var exeDir = Path.GetDirectoryName(exe);
            if (!string.IsNullOrEmpty(exeDir))
                addUnique(Path.Combine(exeDir, "mods"));

            return dirs;
        }

        private string FormatModDirLabel(string dir)
        {
            string norm;
            try { norm = Path.GetFullPath(dir); } catch { norm = dir; }
            if (string.Equals(norm, Path.GetFullPath(Path.Combine(_rootDir, "mods")), StringComparison.OrdinalIgnoreCase))
                return @"mods\";
            if (string.Equals(norm, Path.GetFullPath(Path.Combine(_rootDir, @"bin\mods")), StringComparison.OrdinalIgnoreCase))
                return @"bin\mods\";
            if (string.Equals(norm, Path.GetFullPath(Path.Combine(_rootDir, @"bin\native\mods")), StringComparison.OrdinalIgnoreCase))
                return @"bin\native\mods\";
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrEmpty(localApp) &&
                string.Equals(norm, Path.GetFullPath(Path.Combine(localApp, @"clancy\mods")), StringComparison.OrdinalIgnoreCase))
                return @"AppData\clancy\mods\";
            return dir;
        }

        private enum ModCompatLevel
        {
            Verified,
            UnknownX64,
            Warning,
            Incompatible,
            Disabled
        }

        private sealed class PeModInfo
        {
            public bool ValidPe;
            public bool Is64Bit;
            public bool Is32Bit;
            public string ArchName = "Desconhecida";
            public List<string> Imports = new List<string>();
            public string Error;
        }

        private sealed class ModLogStatus
        {
            public bool HasLog;
            public bool ModsDisabledInLastRun;
            public string LogName = "native.log";
            public Dictionary<string, string> Loaded = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            public Dictionary<string, string> Failed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            public List<string> MisplacedProxies = new List<string>();
        }

        private sealed class ModCompatResult
        {
            public ModCompatLevel Level;
            public string Badge;
            public string Detail;
            public Color Color;
        }

        private static readonly HashSet<string> VerifiedNativeMods = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Kerosene.asi", "ViceHook.dll", "vicex.dll", "vi_radio.asi",
            "Achievements.dll", "x3GPS.dll", "VicePatch.dll", @"vise\vise_core.dll"
        };

        private static readonly HashSet<string> GraphicProxyDlls = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "dxgi.dll", "version.dll", "d3d12.dll", "d3d11.dll", "dinput8.dll"
        };

        private static readonly HashSet<string> KnownSystemDlls = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "kernel32.dll", "kernelbase.dll", "ntdll.dll", "user32.dll", "gdi32.dll",
            "advapi32.dll", "shell32.dll", "ole32.dll", "oleaut32.dll", "combase.dll",
            "ucrtbase.dll", "msvcrt.dll", "ws2_32.dll", "winmm.dll", "version.dll",
            "shlwapi.dll", "crypt32.dll", "bcrypt.dll", "rpcrt4.dll", "imm32.dll",
            "setupapi.dll", "cfgmgr32.dll", "dbghelp.dll", "psapi.dll", "secur32.dll",
            "iphlpapi.dll", "winhttp.dll", "wininet.dll", "dxgi.dll", "d3d11.dll",
            "d3d12.dll", "d3d9.dll", "dinput8.dll", "xinput1_4.dll", "xinput1_3.dll",
            "xinput9_1_0.dll", "dwmapi.dll", "uxtheme.dll", "comctl32.dll", "comdlg32.dll",
            "wintrust.dll", "netapi32.dll", "powrprof.dll", "avrt.dll", "mmdevapi.dll",
            "oleacc.dll", "uiautomationcore.dll", "propsys.dll", "shcore.dll", "gdiplus.dll",
            "opengl32.dll", "glu32.dll", "userenv.dll", "wtsapi32.dll", "hid.dll",
            "dsound.dll", "xaudio2_9.dll", "mfplat.dll", "mfreadwrite.dll", "msimg32.dll"
        };

        private static uint ReadUInt32Safe(byte[] buf, int offset)
        {
            if (offset < 0 || offset + 4 > buf.Length) return 0;
            return BitConverter.ToUInt32(buf, offset);
        }

        private static ushort ReadUInt16Safe(byte[] buf, int offset)
        {
            if (offset < 0 || offset + 2 > buf.Length) return 0;
            return BitConverter.ToUInt16(buf, offset);
        }

        private static string ReadAsciiZ(BinaryReader br, long fileLen, long offset)
        {
            if (offset <= 0 || offset >= fileLen) return null;
            br.BaseStream.Seek(offset, SeekOrigin.Begin);
            var sb = new StringBuilder();
            for (int i = 0; i < 256 && br.BaseStream.Position < fileLen; i++)
            {
                byte b = br.ReadByte();
                if (b == 0) break;
                if (b < 32 || b > 126) return null;
                sb.Append((char)b);
            }
            return sb.Length > 0 ? sb.ToString() : null;
        }

        private static PeModInfo InspectPeMod(string filePath)
        {
            var info = new PeModInfo();
            try
            {
                using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var br = new BinaryReader(fs))
                {
                    long fileLen = fs.Length;
                    if (fileLen < 128)
                    {
                        info.Error = "Arquivo muito pequeno ou vazio";
                        return info;
                    }

                    int headLen = (int)Math.Min(fileLen, 65536);
                    byte[] head = br.ReadBytes(headLen);
                    if (head.Length < 64 || head[0] != (byte)'M' || head[1] != (byte)'Z')
                    {
                        info.Error = "Não é uma DLL/ASI válida (sem assinatura MZ)";
                        return info;
                    }

                    int peOff = (int)ReadUInt32Safe(head, 0x3C);
                    if (peOff < 64 || peOff + 26 > head.Length)
                    {
                        info.Error = "Cabeçalho PE inválido";
                        return info;
                    }
                    if (head[peOff] != (byte)'P' || head[peOff + 1] != (byte)'E' || head[peOff + 2] != 0 || head[peOff + 3] != 0)
                    {
                        info.Error = "Sem assinatura PE válida";
                        return info;
                    }

                    ushort machine = ReadUInt16Safe(head, peOff + 4);
                    ushort numSections = ReadUInt16Safe(head, peOff + 6);
                    ushort optSize = ReadUInt16Safe(head, peOff + 20);
                    int optOff = peOff + 24;
                    ushort magic = ReadUInt16Safe(head, optOff);

                    info.ValidPe = true;
                    if (machine == 0x8664 && magic == 0x020B)
                    {
                        info.Is64Bit = true;
                        info.ArchName = "x64 (64-bit)";
                    }
                    else if (machine == 0x014C || magic == 0x010B)
                    {
                        info.Is32Bit = true;
                        info.ArchName = "32-bit";
                    }
                    else if (machine == 0xAA64)
                    {
                        info.ArchName = "ARM64";
                    }
                    else
                    {
                        info.ArchName = string.Format("0x{0:X4}", machine);
                    }

                    // Lê tabela de seções para mapear RVA -> offset do arquivo e extrair imports
                    int secOff = optOff + optSize;
                    int secCount = Math.Min((int)numSections, 96);
                    var secVaddr = new uint[secCount];
                    var secVsize = new uint[secCount];
                    var secRsize = new uint[secCount];
                    var secRptr = new uint[secCount];

                    for (int i = 0; i < secCount; i++)
                    {
                        int s = secOff + i * 40;
                        if (s + 40 > head.Length) { secCount = i; break; }
                        secVsize[i] = ReadUInt32Safe(head, s + 8);
                        secVaddr[i] = ReadUInt32Safe(head, s + 12);
                        secRsize[i] = ReadUInt32Safe(head, s + 16);
                        secRptr[i] = ReadUInt32Safe(head, s + 20);
                    }

                    Func<uint, long> rvaToOff = rva =>
                    {
                        if (rva == 0) return -1;
                        for (int i = 0; i < secCount; i++)
                        {
                            uint span = Math.Max(secVsize[i], secRsize[i]);
                            if (rva >= secVaddr[i] && rva < secVaddr[i] + span)
                                return (long)secRptr[i] + (rva - secVaddr[i]);
                        }
                        return -1;
                    };

                    int ddOff = magic == 0x020B ? (optOff + 112) : (magic == 0x010B ? (optOff + 96) : -1);
                    if (ddOff > 0 && ddOff + 112 <= head.Length)
                    {
                        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                        // Import Table (DataDirectory[1])
                        uint impRva = ReadUInt32Safe(head, ddOff + 8);
                        long impOff = rvaToOff(impRva);
                        if (impOff > 0 && impOff + 20 <= fileLen)
                        {
                            for (int i = 0; i < 256; i++)
                            {
                                long entryOff = impOff + i * 20;
                                if (entryOff + 20 > fileLen) break;
                                fs.Seek(entryOff, SeekOrigin.Begin);
                                byte[] desc = br.ReadBytes(20);
                                uint origFirst = ReadUInt32Safe(desc, 0);
                                uint nameRva = ReadUInt32Safe(desc, 12);
                                uint firstThunk = ReadUInt32Safe(desc, 16);
                                if (origFirst == 0 && nameRva == 0 && firstThunk == 0) break;
                                long nameOff = rvaToOff(nameRva);
                                string dllName = ReadAsciiZ(br, fileLen, nameOff);
                                if (!string.IsNullOrEmpty(dllName) && seen.Add(dllName))
                                    info.Imports.Add(dllName);
                            }
                        }

                        // Delay-Load Import Table (DataDirectory[13])
                        uint delayRva = ReadUInt32Safe(head, ddOff + 13 * 8);
                        long delayOff = rvaToOff(delayRva);
                        if (delayOff > 0 && delayOff + 32 <= fileLen)
                        {
                            for (int i = 0; i < 128; i++)
                            {
                                long entryOff = delayOff + i * 32;
                                if (entryOff + 32 > fileLen) break;
                                fs.Seek(entryOff, SeekOrigin.Begin);
                                byte[] desc = br.ReadBytes(32);
                                uint attrs = ReadUInt32Safe(desc, 0);
                                uint nameRva = ReadUInt32Safe(desc, 4);
                                if (attrs == 0 && nameRva == 0) break;
                                long nameOff = rvaToOff(nameRva);
                                string dllName = ReadAsciiZ(br, fileLen, nameOff);
                                if (!string.IsNullOrEmpty(dllName) && seen.Add(dllName))
                                    info.Imports.Add(dllName);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                info.Error = "Erro ao ler arquivo: " + ex.Message;
            }
            return info;
        }

        private ModLogStatus ReadLastModLog(bool isNative)
        {
            var st = new ModLogStatus();
            st.LogName = isNative ? "native.log" : "play.log";
            string logPath = Path.Combine(_rootDir, @"logs\" + st.LogName);
            if (!File.Exists(logPath))
            {
                string alt = Path.Combine(_rootDir, isNative ? @"logs\play.log" : @"logs\native.log");
                if (File.Exists(alt)) { logPath = alt; st.LogName = Path.GetFileName(alt); }
                else return st;
            }

            st.HasLog = true;
            try
            {
                using (var fs = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var sr = new StreamReader(fs, Encoding.UTF8))
                {
                    // Os mods sempre carregam nos primeiros ~300 eventos do boot
                    for (int i = 0; i < 400 && !sr.EndOfStream; i++)
                    {
                        string line = sr.ReadLine();
                        if (string.IsNullOrEmpty(line)) continue;

                        if (line.IndexOf("CLANCY_NO_MODS=1", StringComparison.OrdinalIgnoreCase) >= 0)
                            st.ModsDisabledInLastRun = true;

                        if (line.IndexOf("the game does not load it from there", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            var mp = Regex.Match(line, @"mods:\s*(.+?)\s+beside clancy\.exe", RegexOptions.IgnoreCase);
                            if (mp.Success) st.MisplacedProxies.Add(mp.Groups[1].Value.Trim());
                        }

                        if (line.IndexOf("mod loaded", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            var m = Regex.Match(line, @"path=([^\s""]+)");
                            if (m.Success)
                            {
                                string fn = Path.GetFileName(m.Groups[1].Value.Trim('"', '\''));
                                if (!string.IsNullOrEmpty(fn)) st.Loaded[fn] = "Carregou no último jogo";
                            }
                        }
                        else if (line.IndexOf("mod left to its plugin host", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            var m = Regex.Match(line, @"path=([^\s""]+)");
                            if (m.Success)
                            {
                                string fn = Path.GetFileName(m.Groups[1].Value.Trim('"', '\''));
                                if (!string.IsNullOrEmpty(fn)) st.Loaded[fn] = "Carregado via ViceHook";
                            }
                        }
                        else if (line.IndexOf("mod failed to load", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            var mp = Regex.Match(line, @"path=([^\s""]+)");
                            var me = Regex.Match(line, @"error=(\d+)");
                            string fn = mp.Success ? Path.GetFileName(mp.Groups[1].Value.Trim('"', '\'')) : null;
                            if (!string.IsNullOrEmpty(fn))
                            {
                                string code = me.Success ? me.Groups[1].Value : "?";
                                int whyIdx = line.IndexOf("mod failed to load:", StringComparison.OrdinalIgnoreCase);
                                string why = whyIdx >= 0 ? line.Substring(whyIdx + 19).Trim() : "";
                                foreach (var cut in new[] { " mod_name=", " path=", " error=" })
                                {
                                    int ci = why.IndexOf(cut, StringComparison.OrdinalIgnoreCase);
                                    if (ci >= 0) why = why.Substring(0, ci).Trim();
                                }
                                if (why.StartsWith("it needs ", StringComparison.OrdinalIgnoreCase))
                                {
                                    string dep = why.Substring(9).Replace(", not found on this PC", "").Trim();
                                    st.Failed[fn] = "Erro " + code + ": falta " + dep;
                                }
                                else if (!string.IsNullOrEmpty(why))
                                {
                                    st.Failed[fn] = "Erro " + code + ": " + why;
                                }
                                else
                                {
                                    st.Failed[fn] = "Erro Windows " + code;
                                }
                            }
                        }
                        else if (line.IndexOf("VISE: active", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            st.Loaded[@"vise\vise_core.dll"] = "VISE ativo no último jogo";
                        }
                        else if (line.IndexOf("VISE not started:", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                 line.IndexOf("VISE: failed", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            int idx = line.IndexOf("VISE", StringComparison.OrdinalIgnoreCase);
                            st.Failed[@"vise\vise_core.dll"] = line.Substring(idx).Trim();
                        }
                    }
                }
            }
            catch { }
            return st;
        }

        private List<string> FindMissingImports(PeModInfo pe, string modFilePath, string modDir)
        {
            var missing = new List<string>();
            if (!pe.ValidPe || !pe.Is64Bit || pe.Imports.Count == 0) return missing;

            string sys32 = Environment.GetFolderPath(Environment.SpecialFolder.System);
            string nativeBin = Path.Combine(_rootDir, @"bin\native");
            string rootBin = Path.Combine(_rootDir, "bin");
            string stem = Path.GetFileNameWithoutExtension(modFilePath);
            if (stem.EndsWith(".asi", StringComparison.OrdinalIgnoreCase) || stem.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                stem = Path.GetFileNameWithoutExtension(stem);
            string subDir = string.IsNullOrEmpty(stem) ? null : Path.Combine(modDir, stem);

            foreach (var imp in pe.Imports)
            {
                string low = imp.ToLowerInvariant();
                if (low.StartsWith("api-ms-") || low.StartsWith("ext-ms-")) continue;
                if (KnownSystemDlls.Contains(low)) continue;

                // ViceHook é tratado com regra dedicada (precisa estar ativo na mesma pasta)
                if (low == "vicehook.dll") continue;

                bool found =
                    File.Exists(Path.Combine(modDir, imp)) ||
                    (!string.IsNullOrEmpty(subDir) && File.Exists(Path.Combine(subDir, imp))) ||
                    File.Exists(Path.Combine(nativeBin, imp)) ||
                    File.Exists(Path.Combine(rootBin, imp)) ||
                    File.Exists(Path.Combine(_rootDir, imp)) ||
                    (!string.IsNullOrEmpty(sys32) && File.Exists(Path.Combine(sys32, imp)));

                if (!found) missing.Add(imp);
            }
            return missing;
        }

        private ModCompatResult EvaluateModCompat(
            string filePath,
            string displayName,
            string modDir,
            bool active,
            bool shadowed,
            bool isNative,
            List<string> allDirs,
            ModLogStatus log)
        {
            Color errRed = Color.FromArgb(248, 113, 113);
            string baseLower = displayName.ToLowerInvariant();
            string engineName = isNative ? "Motor Nativo v3.1.18" : "Modo Normal";

            PeModInfo pe = InspectPeMod(filePath);
            if (!pe.ValidPe)
            {
                return new ModCompatResult
                {
                    Level = ModCompatLevel.Incompatible,
                    Badge = "✖ Arquivo inválido",
                    Detail = pe.Error ?? "O arquivo não é um binário PE (.dll/.asi) válido.",
                    Color = errRed
                };
            }

            if (!pe.Is64Bit)
            {
                return new ModCompatResult
                {
                    Level = ModCompatLevel.Incompatible,
                    Badge = "✖ Incompatível (" + pe.ArchName + ")",
                    Detail = "Este mod é " + pe.ArchName + ". O " + engineName + " exige mods 64-bit (x64).",
                    Color = errRed
                };
            }

            if (!active)
            {
                return new ModCompatResult
                {
                    Level = ModCompatLevel.Disabled,
                    Badge = "○ Desativado (x64)",
                    Detail = "Binário x64 válido, porém desativado (.off). Dê duplo clique para ativar.",
                    Color = TextMuted
                };
            }

            if (GraphicProxyDlls.Contains(baseLower))
            {
                return new ModCompatResult
                {
                    Level = ModCompatLevel.Warning,
                    Badge = isNative ? "⚠ Mover p/ bin\\native\\" : "⚠ Proxy fora da pasta do exe",
                    Detail = isNative
                        ? "Proxy gráfico (" + displayName + ") NÃO carrega dentro de mods\\ no Motor Nativo. Mova para bin\\native\\ ao lado de clancy-game.exe."
                        : "Proxy gráfico (" + displayName + ") deve ficar na pasta raiz ao lado de brejalvi.exe.",
                    Color = WarnAmber
                };
            }

            if (baseLower == "vise_core.dll")
            {
                return new ModCompatResult
                {
                    Level = ModCompatLevel.Warning,
                    Badge = "⚠ Mover p/ mods\\vise\\",
                    Detail = "O VISE só inicia quando está em mods\\vise\\vise_core.dll (nunca solto direto em mods\\).",
                    Color = WarnAmber
                };
            }

            if (baseLower == "xinput1_4.dll")
            {
                return new ModCompatResult
                {
                    Level = ModCompatLevel.Warning,
                    Badge = "⚠ Proxy xinput desnecessário",
                    Detail = "O " + engineName + " já inicia mods e VISE nativamente sem xinput1_4.dll dentro de mods\\.",
                    Color = WarnAmber
                };
            }

            if (shadowed)
            {
                return new ModCompatResult
                {
                    Level = ModCompatLevel.Warning,
                    Badge = "⚠ Duplicado (ignorado)",
                    Detail = "Já existe outro " + displayName + " ativo numa pasta de prioridade maior; este arquivo será ignorado.",
                    Color = WarnAmber
                };
            }

            bool needsViceHook =
                pe.Imports.Any(d => d.Equals("ViceHook.dll", StringComparison.OrdinalIgnoreCase)) ||
                baseLower == "kerosene.asi" ||
                baseLower == "bogdymenu.asi";

            if (needsViceHook && baseLower != "vicehook.dll")
            {
                string vhOn = Path.Combine(modDir, "ViceHook.dll");
                string vhOff = Path.Combine(modDir, "ViceHook.dll.off");
                if (!File.Exists(vhOn))
                {
                    if (File.Exists(vhOff))
                    {
                        return new ModCompatResult
                        {
                            Level = ModCompatLevel.Warning,
                            Badge = "⚠ ViceHook.dll desativado",
                            Detail = displayName + " depende de ViceHook.dll, que está desativado (.off) nesta pasta.",
                            Color = WarnAmber
                        };
                    }
                    bool elsewhere = allDirs.Any(d => !string.Equals(d, modDir, StringComparison.OrdinalIgnoreCase) && File.Exists(Path.Combine(d, "ViceHook.dll")));
                    return new ModCompatResult
                    {
                        Level = ModCompatLevel.Warning,
                        Badge = elsewhere ? "⚠ ViceHook em outra pasta" : "⚠ Falta ViceHook.dll",
                        Detail = elsewhere
                            ? displayName + " precisa de ViceHook.dll na MESMA pasta (" + FormatModDirLabel(modDir) + ")."
                            : displayName + " importa ViceHook.dll, mas ele não foi encontrado em " + FormatModDirLabel(modDir) + ".",
                        Color = WarnAmber
                    };
                }
            }

            List<string> missingDeps = FindMissingImports(pe, filePath, modDir);
            if (missingDeps.Count > 0)
            {
                bool isVcRedist = missingDeps.Any(d =>
                    d.StartsWith("vcruntime", StringComparison.OrdinalIgnoreCase) ||
                    d.StartsWith("msvcp", StringComparison.OrdinalIgnoreCase));
                string depList = string.Join(", ", missingDeps.Take(3));
                return new ModCompatResult
                {
                    Level = ModCompatLevel.Warning,
                    Badge = isVcRedist ? "⚠ Falta Visual C++ x64" : "⚠ Falta " + missingDeps[0],
                    Detail = isVcRedist
                        ? "Falta(m) biblioteca(s) do Microsoft Visual C++ Redistributable x64: " + depList + "."
                        : "Dependência(s) não encontrada(s): " + depList + ".",
                    Color = WarnAmber
                };
            }

            // Verifica subpastas obrigatórias de mods conhecidos
            if (baseLower == "vicex.dll" && !File.Exists(Path.Combine(modDir, @"vicex\vicex_core.dll")))
            {
                return new ModCompatResult
                {
                    Level = ModCompatLevel.Warning,
                    Badge = "⚠ Falta pasta vicex\\",
                    Detail = "vicex.dll precisa de vicex\\vicex_core.dll na mesma pasta. Reinstale o .zip completo pelo botão '+ Adicionar Mod'.",
                    Color = WarnAmber
                };
            }
            if (baseLower == "kerosene.asi" && !Directory.Exists(Path.Combine(modDir, "Kerosene")))
            {
                return new ModCompatResult
                {
                    Level = ModCompatLevel.Warning,
                    Badge = "⚠ Falta pasta Kerosene\\",
                    Detail = "Kerosene.asi precisa da subpasta Kerosene\\ (temas/idiomas/listas). Reinstale o .zip completo.",
                    Color = WarnAmber
                };
            }
            if (baseLower == "bogdymenu.asi" && !Directory.Exists(Path.Combine(modDir, "BogdyMenu")))
            {
                return new ModCompatResult
                {
                    Level = ModCompatLevel.Warning,
                    Badge = "⚠ Falta pasta BogdyMenu\\",
                    Detail = "BogdyMenu.asi precisa da subpasta BogdyMenu\\ junto na mesma pasta.",
                    Color = WarnAmber
                };
            }

            // Cruza com resultado real do último log do jogo
            if (log != null && log.HasLog)
            {
                string failReason;
                if (log.Failed.TryGetValue(displayName, out failReason))
                {
                    return new ModCompatResult
                    {
                        Level = ModCompatLevel.Incompatible,
                        Badge = "✖ Falhou (" + failReason + ")",
                        Detail = "Na última execução (" + log.LogName + "), o " + engineName + " não conseguiu carregar este mod: " + failReason + ".",
                        Color = errRed
                    };
                }
                string loadedMsg;
                if (log.Loaded.TryGetValue(displayName, out loadedMsg))
                {
                    return new ModCompatResult
                    {
                        Level = ModCompatLevel.Verified,
                        Badge = "✔ " + loadedMsg,
                        Detail = "Confirmado no " + log.LogName + " (" + loadedMsg + "). Binário x64 e dependências OK.",
                        Color = PlayGreen1
                    };
                }
            }

            if (_chkNoMods != null && _chkNoMods.Checked)
            {
                return new ModCompatResult
                {
                    Level = ModCompatLevel.Warning,
                    Badge = "⚠ Bloqueado (Sem Mods)",
                    Detail = "Binário x64 OK, mas a caixa 'Desativar todos os mods' está marcada no topo desta aba.",
                    Color = WarnAmber
                };
            }

            if (VerifiedNativeMods.Contains(displayName))
            {
                return new ModCompatResult
                {
                    Level = ModCompatLevel.Verified,
                    Badge = isNative ? "✔ Compatível (v3.1.18)" : "✔ Compatível (x64)",
                    Detail = "Mod conhecido e verificado para o " + engineName + " (arquitetura x64 e estrutura OK).",
                    Color = PlayGreen1
                };
            }

            return new ModCompatResult
            {
                Level = ModCompatLevel.UnknownX64,
                Badge = "● x64 OK (testar no jogo)",
                Detail = "Binário 64-bit e dependências OK. Abra o jogo uma vez para confirmar o carregamento no " + (isNative ? "native.log" : "play.log") + ".",
                Color = CyanAccent
            };
        }

        private void AddModListEntry(
            string file,
            string displayName,
            string displayDir,
            bool active,
            ModCompatResult compat,
            ref int countOn,
            ref int countOff,
            ref int countWarn,
            ref int countErr)
        {
            long bytes = new FileInfo(file).Length;
            string sz = bytes >= 1048576
                ? string.Format("{0:0.0} MB", bytes / 1048576.0)
                : string.Format("{0:0} KB", Math.Max(1, bytes / 1024.0));

            var item = new ListViewItem(active ? "● Ativo" : "○ Desativado");
            item.UseItemStyleForSubItems = false;
            item.ForeColor = active ? PlayGreen1 : TextMuted;
            item.SubItems.Add(displayName).ForeColor = active ? TextPrimary : TextMuted;
            item.SubItems.Add(sz).ForeColor = TextMuted;
            item.SubItems.Add(displayDir).ForeColor = TextMuted;
            var subCompat = item.SubItems.Add(compat.Badge);
            subCompat.ForeColor = compat.Color;
            item.ToolTipText = compat.Detail;
            item.Tag = file;
            _lvMods.Items.Add(item);

            if (active) countOn++; else countOff++;
            if (compat.Level == ModCompatLevel.Warning) countWarn++;
            else if (compat.Level == ModCompatLevel.Incompatible) countErr++;
        }

        private void RefreshModsList()
        {
            if (_lvMods == null) return;
            _lvMods.BeginUpdate();
            _lvMods.Items.Clear();
            int countOn = 0, countOff = 0, countWarn = 0, countErr = 0;

            bool isNative = (_cmbEngine == null || GetSelected(_cmbEngine) == "native");
            var allDirs = GetAllModDirs();
            ModLogStatus log = ReadLastModLog(isNative);
            var seenActiveNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var dir in allDirs)
            {
                if (!Directory.Exists(dir)) continue;
                string displayDir = FormatModDirLabel(dir);

                foreach (var file in Directory.GetFiles(dir).OrderBy(p => Path.GetFileName(p)))
                {
                    string fname = Path.GetFileName(file);
                    bool active = true;
                    string baseName = fname;
                    if (fname.EndsWith(".off", StringComparison.OrdinalIgnoreCase))
                    {
                        active = false;
                        baseName = fname.Substring(0, fname.Length - 4);
                    }
                    string lower = baseName.ToLowerInvariant();
                    if (!lower.EndsWith(".asi") && !lower.EndsWith(".dll")) continue;

                    bool shadowed = active && !seenActiveNames.Add(baseName);
                    ModCompatResult compat = EvaluateModCompat(file, baseName, dir, active, shadowed, isNative, allDirs, log);
                    AddModListEntry(file, baseName, displayDir, active, compat, ref countOn, ref countOff, ref countWarn, ref countErr);
                }

                // Também lista o host de scripts VISE (mods\vise\vise_core.dll)
                string viseDir = Path.Combine(dir, "vise");
                if (Directory.Exists(viseDir))
                {
                    string viseOn = Path.Combine(viseDir, "vise_core.dll");
                    string viseOff = Path.Combine(viseDir, "vise_core.dll.off");
                    string visePath = File.Exists(viseOn) ? viseOn : (File.Exists(viseOff) ? viseOff : null);
                    if (visePath != null)
                    {
                        bool viseActive = string.Equals(visePath, viseOn, StringComparison.OrdinalIgnoreCase);
                        string viseName = @"vise\vise_core.dll";
                        bool shadowed = viseActive && !seenActiveNames.Add(viseName);
                        ModCompatResult compat = EvaluateModCompat(visePath, viseName, viseDir, viseActive, shadowed, isNative, allDirs, log);
                        AddModListEntry(visePath, viseName, displayDir, viseActive, compat, ref countOn, ref countOff, ref countWarn, ref countErr);
                    }
                }
            }

            _lvMods.EndUpdate();
            if (_lblModsInfo != null)
            {
                string extra = "";
                if (_chkNoMods != null && _chkNoMods.Checked) extra = "  •  ⚠ TODOS DESATIVADOS";
                else if (countErr > 0) extra = string.Format("  •  ✖ {0} incompatível/falhou", countErr);
                else if (countWarn > 0) extra = string.Format("  •  ⚠ {0} aviso(s)", countWarn);
                _lblModsInfo.Text = string.Format("{0} ativo(s), {1} desativado(s)  •  Pasta: mods\\{2}",
                    countOn, countOff, extra);
            }
        }

        private void ShowModsCompatibilityReport()
        {
            RefreshModsList();
            bool isNative = (_cmbEngine == null || GetSelected(_cmbEngine) == "native");
            string engineName = isNative ? "Motor Nativo v3.1.18 (clancy-game.exe)" : "Modo Normal (brejalvi.exe)";
            ModLogStatus log = ReadLastModLog(isNative);

            var sb = new StringBuilder();
            sb.AppendLine("Motor selecionado: " + engineName);
            sb.AppendLine("Pasta principal: " + GetPrimaryModsDir());
            if (_chkNoMods != null && _chkNoMods.Checked)
                sb.AppendLine("⚠ AVISO: 'Desativar todos os mods' está MARCADO — nenhum mod carregará no jogo.");
            if (log.HasLog && log.ModsDisabledInLastRun)
                sb.AppendLine("⚠ Último " + log.LogName + ": mods estavam desativados (CLANCY_NO_MODS=1).");
            if (log.HasLog && log.MisplacedProxies.Count > 0)
                sb.AppendLine("⚠ Proxy no lugar errado no último log: " + string.Join(", ", log.MisplacedProxies) + " (mover para bin\\native\\).");

            // Checa proxies gráficos soltos na pasta bin\ no Motor Nativo
            if (isNative)
            {
                foreach (var px in new[] { "dxgi.dll", "version.dll" })
                {
                    string inBin = Path.Combine(_rootDir, @"bin\" + px);
                    string inNative = Path.Combine(_rootDir, @"bin\native\" + px);
                    if (File.Exists(inBin) && !File.Exists(inNative))
                        sb.AppendLine("⚠ " + px + " encontrado em bin\\ — no Motor Nativo precisa ficar em bin\\native\\.");
                }
            }

            sb.AppendLine();
            if (_lvMods.Items.Count == 0)
            {
                sb.AppendLine("Nenhum mod encontrado em mods\\, bin\\mods\\, bin\\native\\mods\\ ou AppData\\clancy\\mods\\.");
                sb.AppendLine("Use '+ Adicionar Mod' para instalar arquivos .asi, .dll ou .zip completos.");
            }
            else
            {
                foreach (ListViewItem it in _lvMods.Items)
                {
                    sb.AppendFormat("• {0}  [{1}]  ({2})\r\n  {3}\r\n",
                        it.SubItems[1].Text,
                        it.SubItems[4].Text,
                        it.SubItems[3].Text,
                        it.ToolTipText);
                }
            }

            MessageBoxIcon icon = MessageBoxIcon.Information;
            foreach (ListViewItem it in _lvMods.Items)
            {
                string badge = it.SubItems[4].Text;
                if (badge.StartsWith("✖")) { icon = MessageBoxIcon.Error; break; }
                if (badge.StartsWith("⚠")) icon = MessageBoxIcon.Warning;
            }
            MessageBox.Show(sb.ToString().Trim(), "Verificação de Compatibilidade de Mods — BrejalVI Beta 0.7.3", MessageBoxButtons.OK, icon);
        }

        private static bool IsTopModBinary(string relNormalized)
        {
            if (string.IsNullOrEmpty(relNormalized)) return false;
            string lower = relNormalized.ToLowerInvariant();
            if (lower == "vise/vise_core.dll") return true;
            if (lower.IndexOf('/') >= 0) return false;
            return lower.EndsWith(".asi") || lower.EndsWith(".dll");
        }

        private static string DetectZipModPrefix(List<KeyValuePair<ZipArchiveEntry, string>> entries, out bool restrictToPrefix)
        {
            restrictToPrefix = false;
            if (entries.Count == 0) return "";

            // 1) Detecta se o ZIP possui pasta "mods/" (ex: mods/Kerosene.asi ou Release/mods/Kerosene.asi)
            var modsPrefixes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in entries)
            {
                string rel = kv.Value;
                string lower = rel.ToLowerInvariant();
                string candidatePrefix = null;
                string tail = null;

                if (lower.StartsWith("mods/"))
                {
                    candidatePrefix = rel.Substring(0, 5);
                    tail = rel.Substring(5);
                }
                else
                {
                    int idx = lower.IndexOf("/mods/");
                    if (idx >= 0)
                    {
                        candidatePrefix = rel.Substring(0, idx + 6);
                        tail = rel.Substring(idx + 6);
                    }
                }

                if (candidatePrefix != null && IsTopModBinary(tail))
                    modsPrefixes.Add(candidatePrefix);
            }

            if (modsPrefixes.Count == 1)
            {
                restrictToPrefix = true;
                return modsPrefixes.First();
            }

            // 2) Detecta pasta wrapper única (ex: MeuMod-v1.0/MeuMod.asi + MeuMod-v1.0/MeuMod.ini)
            //    sem achatar subpastas estruturais como "vise/"
            string singleTop = null;
            bool allUnderOneFolder = true;
            foreach (var kv in entries)
            {
                int slash = kv.Value.IndexOf('/');
                if (slash <= 0)
                {
                    allUnderOneFolder = false;
                    break;
                }
                string top = kv.Value.Substring(0, slash + 1);
                if (singleTop == null) singleTop = top;
                else if (!string.Equals(singleTop, top, StringComparison.OrdinalIgnoreCase))
                {
                    allUnderOneFolder = false;
                    break;
                }
            }

            if (allUnderOneFolder && !string.IsNullOrEmpty(singleTop))
            {
                string folderName = singleTop.TrimEnd('/').ToLowerInvariant();
                if (folderName != "vise" && folderName != "plugins" && folderName != "scripts" &&
                    folderName != "themes" && folderName != "locales")
                {
                    bool hasTopModInside = entries.Any(kv => IsTopModBinary(kv.Value.Substring(singleTop.Length)));
                    if (hasTopModInside)
                    {
                        restrictToPrefix = true;
                        return singleTop;
                    }
                }
            }

            return "";
        }

        private bool ExtractModZip(string zipPath, string targetDir, out int modFiles, out int extraFiles)
        {
            modFiles = 0;
            extraFiles = 0;

            string fullTargetRoot = Path.GetFullPath(targetDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;

            using (var zip = ZipFile.OpenRead(zipPath))
            {
                var fileEntries = new List<KeyValuePair<ZipArchiveEntry, string>>();
                foreach (var entry in zip.Entries)
                {
                    if (string.IsNullOrEmpty(entry.Name)) continue;
                    string rel = entry.FullName.Replace('\\', '/').TrimStart('/');
                    if (string.IsNullOrEmpty(rel) || rel.EndsWith("/")) continue;
                    if (rel.StartsWith("__MACOSX/", StringComparison.OrdinalIgnoreCase)) continue;
                    if (string.Equals(entry.Name, ".DS_Store", StringComparison.OrdinalIgnoreCase)) continue;
                    fileEntries.Add(new KeyValuePair<ZipArchiveEntry, string>(entry, rel));
                }

                if (fileEntries.Count == 0) return false;

                bool restrictToPrefix;
                string stripPrefix = DetectZipModPrefix(fileEntries, out restrictToPrefix);

                var selected = new List<KeyValuePair<ZipArchiveEntry, string>>();
                foreach (var kv in fileEntries)
                {
                    string rel = kv.Value;
                    if (restrictToPrefix)
                    {
                        if (!rel.StartsWith(stripPrefix, StringComparison.OrdinalIgnoreCase)) continue;
                        rel = rel.Substring(stripPrefix.Length);
                    }
                    if (string.IsNullOrEmpty(rel)) continue;
                    selected.Add(new KeyValuePair<ZipArchiveEntry, string>(kv.Key, rel));
                }

                if (selected.Count == 0) return false;

                bool hasAnyBinary = selected.Any(kv =>
                {
                    string l = kv.Value.ToLowerInvariant();
                    return l.EndsWith(".asi") || l.EndsWith(".dll");
                });

                if (!hasAnyBinary)
                {
                    var res = MessageBox.Show(
                        "O arquivo \"" + Path.GetFileName(zipPath) + "\" não contém arquivos .asi ou .dll.\n\n" +
                        "Deseja extrair os " + selected.Count + " arquivo(s) mesmo assim para mods\\?",
                        "BrejalVI Beta 0.7.3",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question);
                    if (res != DialogResult.Yes) return false;
                }

                foreach (var kv in selected)
                {
                    string relPath = kv.Value.Replace('/', Path.DirectorySeparatorChar);
                    string fullDst = Path.GetFullPath(Path.Combine(targetDir, relPath));
                    if (!fullDst.StartsWith(fullTargetRoot, StringComparison.OrdinalIgnoreCase))
                        continue; // Proteção contra Zip Slip

                    string parentDir = Path.GetDirectoryName(fullDst);
                    if (!string.IsNullOrEmpty(parentDir))
                        Directory.CreateDirectory(parentDir);

                    kv.Key.ExtractToFile(fullDst, true);

                    if (IsTopModBinary(kv.Value))
                        modFiles++;
                    else
                        extraFiles++;
                }
            }

            return (modFiles + extraFiles) > 0;
        }

        private void AddModDialog()
        {
            using (var dlg = new OpenFileDialog
            {
                Title = "Selecione um mod (.asi, .dll ou .zip completo)",
                Filter = "Mods (*.asi;*.dll;*.zip)|*.asi;*.dll;*.zip|Configs (*.ini;*.toml;*.json)|*.ini;*.toml;*.json|Todos os arquivos (*.*)|*.*",
                Multiselect = true
            })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                string targetDir = GetPrimaryModsDir();
                Directory.CreateDirectory(targetDir);
                int totalMods = 0;
                int totalExtras = 0;

                foreach (var src in dlg.FileNames)
                {
                    try
                    {
                        if (src.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                        {
                            int zipMods, zipExtras;
                            if (ExtractModZip(src, targetDir, out zipMods, out zipExtras))
                            {
                                totalMods += zipMods;
                                totalExtras += zipExtras;
                            }
                        }
                        else
                        {
                            string fileName = Path.GetFileName(src);
                            string dst = Path.Combine(targetDir, fileName);
                            File.Copy(src, dst, true);
                            string lower = fileName.ToLowerInvariant();
                            if (lower.EndsWith(".asi") || lower.EndsWith(".dll"))
                                totalMods++;
                            else
                                totalExtras++;
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Erro ao adicionar " + Path.GetFileName(src) + ":\n" + ex.Message, "BrejalVI Beta 0.7.3", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                RefreshModsList();
                var issues = new List<string>();
                foreach (ListViewItem it in _lvMods.Items)
                {
                    string badge = it.SubItems[4].Text;
                    if (badge.StartsWith("✖") || badge.StartsWith("⚠"))
                        issues.Add("• " + it.SubItems[1].Text + ": " + it.ToolTipText);
                }
                if (totalMods > 0 && totalExtras > 0)
                    _lblFooter.Text = string.Format("{0} mod(s) e {1} arquivo(s) de dados/config instalados em mods\\.", totalMods, totalExtras);
                else if (totalMods > 0)
                    _lblFooter.Text = string.Format("{0} mod(s) instalado(s) em mods\\.", totalMods);
                else if (totalExtras > 0)
                    _lblFooter.Text = string.Format("{0} arquivo(s) copiado(s) para mods\\.", totalExtras);
                else
                    _lblFooter.Text = "Nenhum arquivo de mod foi instalado.";

                if (issues.Count > 0 && (totalMods + totalExtras) > 0)
                {
                    MessageBox.Show(
                        "Verificação automática encontrou pendência(s) de compatibilidade:\n\n" +
                        string.Join("\n", issues.Take(8)) +
                        "\n\nClique em 'Verificar Mods' para ver o diagnóstico completo.",
                        "Verificação de Compatibilidade — BrejalVI Beta 0.7.3",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
            }
        }

        private void ToggleSelectedMod()
        {
            if (_lvMods.SelectedItems.Count == 0) return;
            string path = _lvMods.SelectedItems[0].Tag as string;
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            try
            {
                string target = path.EndsWith(".off", StringComparison.OrdinalIgnoreCase)
                    ? path.Substring(0, path.Length - 4)
                    : path + ".off";
                if (File.Exists(target)) File.Delete(target);
                File.Move(path, target);
                RefreshModsList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Não foi possível alternar o mod:\n" + ex.Message, "BrejalVI Beta 0.7.3", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void RemoveSelectedMod()
        {
            if (_lvMods.SelectedItems.Count == 0) return;
            string path = _lvMods.SelectedItems[0].Tag as string;
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            string fname = Path.GetFileName(path);
            if (MessageBox.Show("Remover o mod:\n" + fname + "?", "BrejalVI Beta 0.7.3", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                string parentDir = Path.GetDirectoryName(path);
                File.Delete(path);

                // Se existir subpasta de dados com o mesmo nome do mod (ex: Kerosene\ ou vise\), oferece remover também
                string baseName = fname.EndsWith(".off", StringComparison.OrdinalIgnoreCase)
                    ? fname.Substring(0, fname.Length - 4)
                    : fname;
                if (!string.IsNullOrEmpty(parentDir))
                {
                    if (string.Equals(baseName, "vise_core.dll", StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(Path.GetFileName(parentDir), "vise", StringComparison.OrdinalIgnoreCase) &&
                        Directory.Exists(parentDir))
                    {
                        if (MessageBox.Show(
                            "Deseja também remover a pasta de dados/scripts do VISE?\n" + parentDir,
                            "BrejalVI Beta 0.7.3", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                        {
                            Directory.Delete(parentDir, true);
                        }
                    }
                    else
                    {
                        string stem = Path.GetFileNameWithoutExtension(baseName);
                        string dataDir = Path.Combine(parentDir, stem);
                        if (!string.IsNullOrEmpty(stem) && Directory.Exists(dataDir))
                        {
                            if (MessageBox.Show(
                                "Foi encontrada uma pasta de dados/configs deste mod:\n" + stem + "\\\n\nDeseja removê-la também?",
                                "BrejalVI Beta 0.7.3", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                            {
                                Directory.Delete(dataDir, true);
                            }
                        }
                    }
                }

                RefreshModsList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao remover mod:\n" + ex.Message, "BrejalVI Beta 0.7.3", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void RunFileScan()
        {
            if (_lvScan == null) return;
            _lvScan.BeginUpdate();
            _lvScan.Items.Clear();
            int ok = 0, missingReq = 0, missingOpt = 0;

            string gameDir = _txtGameDir != null ? _txtGameDir.Text.Trim() : "";
            string nativeGame = Path.Combine(_rootDir, @"bin\native\clancy-game.exe");
            string nativeDll = Path.Combine(_rootDir, @"bin\native\clancy_native.dll");
            string nativePack = Path.Combine(_rootDir, @"bin\native\render.pack");
            bool hasNative = File.Exists(nativeGame) && File.Exists(nativeDll) && File.Exists(nativePack);
            if (hasNative)
            {
                var fi = new FileInfo(nativeGame);
                AddScanRow("Motor Nativo (v3.1.18)", "✔ OK", string.Format("Pronto ({0:0.0} MB, render.pack OK)", fi.Length / 1048576.0), PlayGreen1);
                ok++;
            }
            string exe = GetActiveExePath();
            if (File.Exists(exe))
            {
                var fi = new FileInfo(exe);
                AddScanRow(Path.GetFileName(exe), "✔ OK", string.Format("{0:0.0} MB  ({1:dd/MM HH:mm})", fi.Length / 1048576.0, fi.LastWriteTime), PlayGreen1);
                ok++;
            }
            else if (!hasNative)
            {
                AddScanRow("Executável do motor", "✖ Ausente", "Obrigatório — baixe a versão Full na aba Releases.", Color.FromArgb(248, 113, 113));
                missingReq++;
            }

            string d3d = Path.Combine(_rootDir, @"bin\D3D12\D3D12Core.dll");
            if (!File.Exists(d3d)) d3d = Path.Combine(Path.GetDirectoryName(exe) ?? _rootDir, @"D3D12\D3D12Core.dll");
            if (!File.Exists(d3d)) d3d = Path.Combine(_rootDir, @"D3D12\D3D12Core.dll");
            if (File.Exists(d3d)) { AddScanRow("D3D12 Agility SDK", "✔ OK", d3d, PlayGreen1); ok++; }
            else { AddScanRow("D3D12 Agility SDK", "✖ Ausente", "D3D12\\D3D12Core.dll não encontrado.", Color.FromArgb(248, 113, 113)); missingReq++; }

            string srLocal = Path.Combine(_rootDir, @"bin\shader-replace");
            if (!Directory.Exists(srLocal)) srLocal = Path.Combine(_rootDir, "shader-replace");
            string srDev = Path.Combine(_rootDir, @"clancy-src\target\shader-replace");
            string sr = Directory.Exists(srLocal) ? srLocal : srDev;
            if (Directory.Exists(sr))
            {
                int nDxil = Directory.GetFiles(sr, "*.dxil", SearchOption.AllDirectories).Length;
                AddScanRow("shader-replace", "✔ OK", string.Format("{0} arquivo(s) .dxil prontos", nDxil), PlayGreen1);
                ok++;
            }
            else if (!hasNative) { AddScanRow("shader-replace", "✖ Ausente", "Pasta shader-replace não encontrada.", Color.FromArgb(248, 113, 113)); missingReq++; }

            string script = Path.Combine(_rootDir, "run-rx7600-tuned.ps1");
            if (File.Exists(script)) { AddScanRow("Script de execução", "✔ OK", "run-rx7600-tuned.ps1", PlayGreen1); ok++; }
            else if (!hasNative) { AddScanRow("Script de execução", "✖ Ausente", "run-rx7600-tuned.ps1 não encontrado.", Color.FromArgb(248, 113, 113)); missingReq++; }

            string gameExe = string.IsNullOrEmpty(gameDir) ? "" : Path.Combine(gameDir, "game_scarlett_master.exe");
            if (!string.IsNullOrEmpty(gameExe) && File.Exists(gameExe)) { AddScanRow("Jogo (Scarlett)", "✔ OK", gameDir, PlayGreen1); ok++; }
            else { AddScanRow("Jogo (Scarlett)", "⚠ Selecione", "Use 'Procurar' na aba Início para apontar game_scarlett_master.exe.", WarnAmber); missingOpt++; }

            ScanDllGroup("AMD FSR", "fsr", new[] { "amd_fidelityfx_loader_dx12.dll", "amd_fidelityfx_upscaler_dx12.dll", "amd_fidelityfx_framegeneration_dx12.dll" }, gameDir, ref ok, ref missingOpt);
            ScanDllGroup("NVIDIA DLSS", "dlss", new[] { "nvngx_dlss.dll", "nvngx_dlssd.dll", "nvngx_dlssg.dll" }, gameDir, ref ok, ref missingOpt);
            ScanDllGroup("Intel XeSS FG", "xess", new[] { "libxess_fg.dll", "libxell.dll" }, gameDir, ref ok, ref missingOpt);

            _lvScan.EndUpdate();
            if (_lblScanSummary != null)
            {
                _lblScanSummary.Text = string.Format("OK: {0}  •  Obrigatórios faltando: {1}  •  Opcionais: {2}", ok, missingReq, missingOpt);
                _lblScanSummary.ForeColor = missingReq > 0 ? Color.FromArgb(248, 113, 113) : PlayGreen1;
            }
        }

        private bool HasDllInAny(string sub, string fileName, string gameDir)
        {
            if (File.Exists(Path.Combine(_rootDir, @"bin\" + sub + @"\" + fileName))) return true;
            if (!string.IsNullOrEmpty(gameDir) && File.Exists(Path.Combine(gameDir, @"clancy\bin\" + sub + @"\" + fileName))) return true;
            return false;
        }

        private static string ComputeSha256(string path)
        {
            using (var fs = File.OpenRead(path))
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(fs);
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("X2"));
                return sb.ToString();
            }
        }

        private static void DownloadVerifiedFile(WebClient wc, string url, string destPath, string expectedSha)
        {
            string dir = Path.GetDirectoryName(destPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = destPath + ".tmp";
            if (File.Exists(tmp)) File.Delete(tmp);
            try
            {
                wc.DownloadFile(url, tmp);
                string actual = ComputeSha256(tmp);
                if (!string.Equals(actual, expectedSha, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException("SHA-256 inválido para " + Path.GetFileName(destPath));
                }
                if (File.Exists(destPath)) File.Delete(destPath);
                File.Move(tmp, destPath);
            }
            catch
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
                throw;
            }
        }

        private void SetScanStatus(string msg, Color color)
        {
            try
            {
                BeginInvoke((Action)(() =>
                {
                    if (_lblScanSummary != null)
                    {
                        _lblScanSummary.Text = msg;
                        _lblScanSummary.ForeColor = color;
                    }
                    _lblFooter.Text = msg;
                }));
            }
            catch { }
        }

        private void DownloadDepsAsync(ModernButton btn)
        {
            string gameDir = _txtGameDir.Text.Trim();
            btn.Enabled = false;
            btn.Text = "Baixando...";
            SetScanStatus("Verificando DLLs oficiais (AMD FSR / Intel XeSS / NVIDIA DLSS)...", CyanAccent);

            ThreadPool.QueueUserWorkItem(_ =>
            {
                int downloaded = 0;
                int skipped = 0;
                var errors = new List<string>();
                try
                {
                    ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                    using (var wc = new WebClient())
                    {
                        wc.Headers.Add("User-Agent", "BrejalVI-Launcher");

                        // 1) AMD FidelityFX SDK v2.4.0 (official signedbin DLLs)
                        string fsrBase = "https://raw.githubusercontent.com/GPUOpen-LibrariesAndSDKs/FidelityFX-SDK/v2.4.0/Kits/FidelityFX/signedbin/";
                        string[][] fsrFiles = new[]
                        {
                            new[] { "amd_fidelityfx_loader_dx12.dll", "E2191D3C0828BE45EB8AFFD4E3EC0378F2293ADC345B772A7170EDCF3B021ECB" },
                            new[] { "amd_fidelityfx_upscaler_dx12.dll", "AAD4FCCCCB29084A655F9A4F9F613BD22C8C03FB4A0F8840148CC6543B4CCACE" },
                            new[] { "amd_fidelityfx_framegeneration_dx12.dll", "E6843252F58B0341A0D80F6A20BC0D840643EE95BC48C22CAC08745344577BB6" }
                        };
                        foreach (var f in fsrFiles)
                        {
                            if (HasDllInAny("fsr", f[0], gameDir)) { skipped++; continue; }
                            try
                            {
                                SetScanStatus("Baixando AMD FSR: " + f[0] + "...", CyanAccent);
                                DownloadVerifiedFile(wc, fsrBase + f[0], Path.Combine(_rootDir, @"bin\fsr\" + f[0]), f[1]);
                                downloaded++;
                            }
                            catch (Exception ex) { errors.Add(f[0] + ": " + ex.Message); }
                        }

                        // 2) Intel XeSS SDK v3.0.2 (official release ZIP, extracts libxess_fg.dll & libxell.dll)
                        string[][] xessFiles = new[]
                        {
                            new[] { "libxess_fg.dll", "EC5E0C65E075570C6EDE72618BB666D0BE0C2E10B2EA9762C0FE8CB8E375AB27" },
                            new[] { "libxell.dll", "D2030DCD694FDA8F2EC7E044B13E6DB8F0B56D4BA9113A5EFAD334E3F3DED8C7" }
                        };
                        bool needXess = xessFiles.Any(f => !HasDllInAny("xess", f[0], gameDir));
                        if (!needXess)
                        {
                            skipped += xessFiles.Length;
                        }
                        else
                        {
                            string tempZip = Path.Combine(Path.GetTempPath(), "BrejalVI-XeSS-3.0.2.zip");
                            try
                            {
                                SetScanStatus("Baixando Intel XeSS SDK v3.0.2 (~73 MB)...", CyanAccent);
                                string xessUrl = "https://github.com/intel/xess/releases/download/v3.0.2/XeSS_SDK_3.0.2.zip";
                                string xessZipSha = "88B8A373F30E33F3558A77A93E634F11B8132FC3047EA1A8EDEEAD32B8471990";
                                DownloadVerifiedFile(wc, xessUrl, tempZip, xessZipSha);

                                string xessOut = Path.Combine(_rootDir, @"bin\xess");
                                Directory.CreateDirectory(xessOut);
                                using (var arc = ZipFile.OpenRead(tempZip))
                                {
                                    foreach (var f in xessFiles)
                                    {
                                        if (HasDllInAny("xess", f[0], gameDir)) { skipped++; continue; }
                                        var entry = arc.Entries.FirstOrDefault(e => string.Equals(Path.GetFileName(e.FullName), f[0], StringComparison.OrdinalIgnoreCase));
                                        if (entry == null) { errors.Add(f[0] + ": não encontrada no ZIP oficial"); continue; }
                                        string dest = Path.Combine(xessOut, f[0]);
                                        string tmp = dest + ".tmp";
                                        if (File.Exists(tmp)) File.Delete(tmp);
                                        entry.ExtractToFile(tmp, true);
                                        string actual = ComputeSha256(tmp);
                                        if (!string.Equals(actual, f[1], StringComparison.OrdinalIgnoreCase))
                                        {
                                            File.Delete(tmp);
                                            errors.Add(f[0] + ": SHA-256 inválido");
                                            continue;
                                        }
                                        if (File.Exists(dest)) File.Delete(dest);
                                        File.Move(tmp, dest);
                                        downloaded++;
                                    }
                                }
                            }
                            catch (Exception ex) { errors.Add("Intel XeSS: " + ex.Message); }
                            finally
                            {
                                try { if (File.Exists(tempZip)) File.Delete(tempZip); } catch { }
                            }
                        }

                        // 3) NVIDIA DLSS v310.9.16 (official GitHub rel DLLs)
                        string dlssBase = "https://raw.githubusercontent.com/NVIDIA/DLSS/v310.9.16/lib/Windows_x86_64/rel/";
                        string[][] dlssFiles = new[]
                        {
                            new[] { "nvngx_dlss.dll", "D00B5B0AB29C3CA101B70C3A5ECB3A01B7EF33766A3383A28A18623083E6123E" },
                            new[] { "nvngx_dlssg.dll", "8D59D49B36410DD6B62FEF2503A5871D347415BD85D943FA0848563A95DD50C7" },
                            new[] { "nvngx_dlssd.dll", "B49435AE346F227FEAFE7BBE937D88277EA0EE7323975EC06488F377FDB46CEE" }
                        };
                        foreach (var f in dlssFiles)
                        {
                            if (HasDllInAny("dlss", f[0], gameDir)) { skipped++; continue; }
                            try
                            {
                                SetScanStatus("Baixando NVIDIA DLSS: " + f[0] + "...", CyanAccent);
                                DownloadVerifiedFile(wc, dlssBase + f[0], Path.Combine(_rootDir, @"bin\dlss\" + f[0]), f[1]);
                                downloaded++;
                            }
                            catch (Exception ex) { errors.Add(f[0] + ": " + ex.Message); }
                        }
                    }
                }
                catch (Exception ex)
                {
                    errors.Add(ex.Message);
                }

                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        btn.Enabled = true;
                        btn.Text = "Baixar FSR / XeSS / DLSS";
                        RunFileScan();
                        if (errors.Count > 0)
                        {
                            MessageBox.Show(
                                string.Format("Baixados: {0}  •  Já existentes: {1}\n\nErros:\n{2}", downloaded, skipped, string.Join("\n", errors.ToArray())),
                                "BrejalVI — Download de DLLs",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning);
                        }
                        else if (downloaded == 0)
                        {
                            MessageBox.Show("Todas as DLLs de AMD FSR, Intel XeSS FG e NVIDIA DLSS já estão instaladas!", "BrejalVI — Download de DLLs", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        else
                        {
                            MessageBox.Show(
                                string.Format("Pronto! {0} arquivo(s) baixado(s) e verificado(s) por SHA-256 ({1} já existiam).", downloaded, skipped),
                                "BrejalVI — Download de DLLs",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Information);
                        }
                    }));
                }
                catch { }
            });
        }

        private void ScanDllGroup(string label, string sub, string[] expected, string gameDir, ref int ok, ref int missingOpt)
        {
            string[] bases = string.IsNullOrEmpty(gameDir)
                ? new[] { Path.Combine(_rootDir, "bin\\" + sub) }
                : new[] { Path.Combine(_rootDir, "bin\\" + sub), Path.Combine(gameDir, @"clancy\bin\" + sub) };

            string foundDir = null;
            int foundCount = 0;
            var missing = new List<string>();
            foreach (var b in bases)
            {
                if (!Directory.Exists(b)) continue;
                int c = expected.Count(f => File.Exists(Path.Combine(b, f)));
                if (c > foundCount)
                {
                    foundCount = c;
                    foundDir = b;
                }
            }
            if (foundDir != null)
            {
                foreach (var f in expected)
                    if (!File.Exists(Path.Combine(foundDir, f))) missing.Add(f);
            }

            if (foundCount == expected.Length)
            {
                AddScanRow(label, "✔ Completo", string.Format("{0}/{1} DLLs ({2})", foundCount, expected.Length, foundDir), PlayGreen1);
                ok++;
            }
            else if (foundCount > 0)
            {
                AddScanRow(label, "⚠ Parcial", string.Format("{0}/{1} — falta: {2}", foundCount, expected.Length, string.Join(", ", missing)), WarnAmber);
                missingOpt++;
            }
            else
            {
                AddScanRow(label, "○ Ausente", "Opcional — coloque em bin\\" + sub + "\\ se for usar.", TextMuted);
                missingOpt++;
            }
        }

        private void AddScanRow(string component, string status, string detail, Color col)
        {
            var item = new ListViewItem(component);
            item.SubItems.Add(status);
            item.SubItems.Add(detail);
            item.ForeColor = col;
            _lvScan.Items.Add(item);
        }

        private void CheckForUpdatesAsync()
        {
            _lblUpdateStatus.Text = "Consultando GitHub Releases...";
            _lblUpdateStatus.ForeColor = CyanAccent;

            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
                    using (var wc = new WebClient())
                    {
                        wc.Headers.Add("User-Agent", "BrejalVI-Launcher");
                        wc.Encoding = Encoding.UTF8;
                        string json = wc.DownloadString(RepoLatestApiUrl);
                        var m = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
                        string tag = m.Success ? m.Groups[1].Value : "desconhecida";
                        bool upToDate = string.Equals(tag, CurrentVersionTag, StringComparison.OrdinalIgnoreCase);

                        BeginInvoke((Action)(() =>
                        {
                            if (upToDate)
                            {
                                _lblUpdateStatus.Text = string.Format("✔ Você já está na versão mais recente ({0})!", tag);
                                _lblUpdateStatus.ForeColor = PlayGreen1;
                            }
                            else
                            {
                                _lblUpdateStatus.Text = string.Format("⬆ Nova versão disponível: {0} (instalada: {1}). Clique em 'Abrir Releases'!", tag, CurrentVersionTag);
                                _lblUpdateStatus.ForeColor = WarnAmber;
                            }
                        }));
                    }
                }
                catch (Exception ex)
                {
                    BeginInvoke((Action)(() =>
                    {
                        _lblUpdateStatus.Text = "Erro ao verificar atualização: " + ex.Message;
                        _lblUpdateStatus.ForeColor = Color.FromArgb(248, 113, 113);
                    }));
                }
            });
        }

        private static void OpenUrl(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch (Exception ex) { MessageBox.Show("Erro ao abrir link:\n" + ex.Message, "BrejalVI Beta 0.7.3", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }

        private void BuildToolsPage()
        {
            _pageTools = new Panel { Location = new Point(24, 76), Size = new Size(812, 448), BackColor = Color.Transparent, Visible = false };

            var card = new RoundedPanel { Location = new Point(0, 0), Size = new Size(812, 440), Radius = 16, FillColor = CardBg, BorderColor = CardBorder };
            card.Controls.Add(CreateSectionTitle("FERRAMENTAS & MANUTENÇÃO", 24, 20));

            AddToolCard(card, 24, 62, "Recompilar brejalvi.exe", "Roda testes unitários e gera novo release otimizado", "Recompilar", () => StartCmd("COMPILAR.cmd"), Accent);
            AddToolCard(card, 414, 62, "Logs & Métricas", "Abre a pasta de logs (native.log / CSVs)", "Abrir Logs", () =>
            {
                string natLogs = Path.Combine(_rootDir, "logs");
                OpenPath(Directory.Exists(natLogs) ? natLogs : Path.Combine(_rootDir, "run-logs"));
            }, CyanAccent);
            AddToolCard(card, 24, 166, "Saves do Jogo", "Abre data\\7952987A\\saves", "Abrir Saves", () =>
            {
                string natSaves = Path.Combine(_rootDir, @"data\7952987A\saves");
                OpenPath(Directory.Exists(natSaves) ? natSaves : Path.Combine(_rootDir, @"run-data\7952987A\saves"));
            }, CyanAccent);
            AddToolCard(card, 414, 166, "Editar settings.ini", "Ajustes gráficos finos (perfil 8 GB)", "Abrir INI", () =>
            {
                string natIni = Path.Combine(_rootDir, @"data\7952987A\settings.ini");
                OpenPath(File.Exists(natIni) ? natIni : Path.Combine(_rootDir, @"run-data\7952987A\settings.ini"));
            }, CyanAccent);
            AddToolCard(card, 24, 270, "Restaurar Backup", "Volta o settings.ini para antes do perfil Híbrido", "Restaurar", RestoreBackup, WarnAmber);
            AddToolCard(card, 414, 270, "Pasta do Launcher", "Abre a pasta onde o BrejalVI está salvo", "Abrir Pasta", () => OpenPath(_rootDir), Accent);

            // Compact RAM/VRAM maintenance strip
            var ramBar = new RoundedPanel { Location = new Point(24, 372), Size = new Size(764, 52), Radius = 12, FillColor = Color.FromArgb(25, 29, 42), BorderColor = CardBorder };
            _chkNoKeepDrawn = new CheckBox
            {
                Text = "Liberar pipelines antigos automaticamente (-RAM / -VRAM em sessões longas)",
                Location = new Point(16, 15),
                AutoSize = true,
                ForeColor = TextPrimary,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold)
            };
            ramBar.Controls.Add(_chkNoKeepDrawn);

            var btnTrimPipes = new ModernButton
            {
                Text = "Enxugar Pipelines",
                Location = new Point(604, 9),
                Size = new Size(146, 34),
                Radius = 9,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                NormalColor = Color.FromArgb(36, 41, 58),
                HoverColor = Color.FromArgb(52, 58, 82),
                BorderCol = PlayGreen1,
                ForeColor = TextPrimary
            };
            btnTrimPipes.Click += (s, e) => TrimPipelineLists();
            ramBar.Controls.Add(btnTrimPipes);
            card.Controls.Add(ramBar);

            _pageTools.Controls.Add(card);
            Controls.Add(_pageTools);
        }

        private void TrimPipelineLists()
        {
            string[] cacheCandidates =
            {
                Path.Combine(_rootDir, @"cache-shader-amd-opt\pipelines"),
                Path.Combine(_rootDir, @"cache-shader-extra\pipelines"),
                Path.Combine(_rootDir, @"run-cache\pipelines")
            };
            string[] files = { "drawn-pipelines.txt", "dispatched-pipelines.txt", "quad-pipelines.txt" };
            int trimmed = 0;
            int linesCleared = 0;

            foreach (var dir in cacheCandidates)
            {
                if (!Directory.Exists(dir)) continue;
                foreach (var fn in files)
                {
                    string fp = Path.Combine(dir, fn);
                    if (!File.Exists(fp)) continue;
                    try
                    {
                        var lines = File.ReadAllLines(fp);
                        if (lines.Length == 0) continue;
                        File.Copy(fp, fp + ".bak", true);
                        linesCleared += lines.Length;
                        File.WriteAllText(fp, string.Empty, Encoding.ASCII);
                        trimmed++;
                    }
                    catch { }
                }
            }

            if (trimmed > 0)
            {
                MessageBox.Show(
                    string.Format("Listas enxugadas com sucesso!\n{0} arquivo(s) limpo(s) ({1:N0} entradas removidas).\nBackup salvo como .bak.\n\nOs shaders e o cache dstorage permanecem intactos!", trimmed, linesCleared),
                    "BrejalVI Beta 0.7.3", MessageBoxButtons.OK, MessageBoxIcon.Information);
                _lblFooter.Text = string.Format("Pipelines enxugados ({0:N0} entradas liberadas)!", linesCleared);
            }
            else
            {
                MessageBox.Show("As listas de pipelines já estão limpas!", "BrejalVI Beta 0.7.3", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void AddToolCard(Control parent, int x, int y, string title, string desc, string btnText, Action action, Color accent)
        {
            var p = new RoundedPanel { Location = new Point(x, y), Size = new Size(374, 88), Radius = 13, FillColor = Color.FromArgb(25, 29, 42), BorderColor = CardBorder };
            p.Controls.Add(new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = TextPrimary,
                Location = new Point(16, 16),
                Size = new Size(230, 22),
                BackColor = Color.Transparent
            });
            p.Controls.Add(new Label
            {
                Text = desc,
                Font = new Font("Segoe UI", 8.2f),
                ForeColor = TextMuted,
                Location = new Point(16, 40),
                Size = new Size(230, 36),
                BackColor = Color.Transparent
            });
            var b = new ModernButton
            {
                Text = btnText,
                Location = new Point(252, 26),
                Size = new Size(106, 36),
                Radius = 9,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                NormalColor = Color.FromArgb(36, 41, 58),
                HoverColor = Color.FromArgb(52, 58, 82),
                BorderCol = accent,
                ForeColor = TextPrimary
            };
            b.Click += (s, e) => action();
            p.Controls.Add(b);
            parent.Controls.Add(p);
        }

        private Label CreateSectionTitle(string text, int x, int y)
        {
            return new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = Accent,
                AutoSize = true,
                Location = new Point(x, y),
                BackColor = Color.Transparent
            };
        }

        private Label CreateFieldLabel(string text, int x, int y)
        {
            return new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 9.2f),
                ForeColor = TextMuted,
                AutoSize = true,
                Location = new Point(x, y),
                BackColor = Color.Transparent
            };
        }

        private void AddComboRow(Control parent, string label, int y, out ComboBox combo, OptionItem[] items)
        {
            parent.Controls.Add(CreateFieldLabel(label, 20, y + 4));
            combo = new ComboBox
            {
                Location = new Point(122, y),
                Size = new Size(318, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = InputBg,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat
            };
            combo.Items.AddRange(items);
            combo.SelectedIndex = 0;
            combo.SelectedIndexChanged += (s, e) => UpdateProfileSummary();
            parent.Controls.Add(combo);
        }

        private NumericUpDown CreateNumeric(int x, int y, int w, decimal min, decimal max, decimal val, decimal step)
        {
            return new NumericUpDown
            {
                Location = new Point(x, y),
                Size = new Size(w, 28),
                Minimum = min,
                Maximum = max,
                Value = val,
                Increment = step,
                BackColor = InputBg,
                ForeColor = TextPrimary,
                BorderStyle = BorderStyle.FixedSingle
            };
        }

        private CheckBox CreateCheck(string text, int x, int y, bool check)
        {
            var c = new CheckBox
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true,
                Checked = check,
                ForeColor = TextPrimary,
                BackColor = Color.Transparent
            };
            c.CheckedChanged += (s, e) => UpdateProfileSummary();
            return c;
        }

        private void LoadLogo()
        {
            string[] candidates =
            {
                Path.Combine(_rootDir, "logo.png"),
                Path.Combine(_rootDir, "logo.jpg"),
                Path.Combine(_rootDir, "logo.bmp"),
                Path.Combine(_launcherSrcDir, "logo.png"),
                Path.Combine(_launcherSrcDir, "logo.jpg")
            };
            foreach (var path in candidates)
            {
                if (!File.Exists(path)) continue;
                try
                {
                    using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (var tmp = Image.FromStream(fs))
                    {
                        var bmp = new Bitmap(tmp);
                        if (_logoHero.LogoImage != null) _logoHero.LogoImage.Dispose();
                        _logoHero.LogoImage = bmp;
                        _logoMini.LogoImage = bmp;
                        _logoHero.Invalidate();
                        _logoMini.Invalidate();
                    }
                    break;
                }
                catch { }
            }

            string[] icoCandidates = { Path.Combine(_rootDir, "logo.ico"), Path.Combine(_launcherSrcDir, "logo.ico") };
            bool iconLoaded = false;
            foreach (var ico in icoCandidates)
            {
                if (!File.Exists(ico)) continue;
                try { Icon = new Icon(ico); iconLoaded = true; break; } catch { }
            }
            if (!iconLoaded)
            {
                try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            }
        }

        private void UpdateProfileSummary()
        {
            if (_lblProfileSummary == null || _cmbUpscaler == null) return;
            string eng = _cmbEngine != null && GetSelected(_cmbEngine) == "native" ? "NATIVO v3.1.18" : "NORMAL";
            string up = GetSelected(_cmbUpscaler);
            string fg = GetSelected(_cmbFg);
            string con = GetSelected(_cmbConsole);
            string af = GetSelected(_cmbAniso);
            _lblProfileSummary.Text = string.Format("{0}  •  {1}  •  {2}  •  {3}  •  AF {4}  •  VRAM {5}",
                eng, up.ToUpperInvariant(), fg.ToUpperInvariant(), con.ToUpperInvariant(), af, (int)_numCard.Value);
        }

        private static string GetSelected(ComboBox cmb)
        {
            var item = cmb.SelectedItem as OptionItem;
            return item != null ? item.Value : string.Empty;
        }

        private static void SetSelected(ComboBox cmb, string val)
        {
            for (int i = 0; i < cmb.Items.Count; i++)
            {
                var item = cmb.Items[i] as OptionItem;
                if (item != null && string.Equals(item.Value, val, StringComparison.OrdinalIgnoreCase))
                {
                    cmb.SelectedIndex = i;
                    return;
                }
            }
        }

        private void LoadSettings()
        {
            if (!File.Exists(_settingsFile)) return;
            try
            {
                foreach (var raw in File.ReadAllLines(_settingsFile))
                {
                    var line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    var key = line.Substring(0, eq).Trim().ToLowerInvariant();
                    var val = line.Substring(eq + 1).Trim();
                    decimal d;
                    switch (key)
                    {
                        case "game_dir": if (!string.IsNullOrEmpty(val)) _txtGameDir.Text = val; break;
                        case "engine": if (_cmbEngine != null) SetSelected(_cmbEngine, val); break;
                        case "preset": SetSelected(_cmbUpscaler, val); break;
                        case "fg_mode": SetSelected(_cmbFg, val); break;
                        case "console": SetSelected(_cmbConsole, val); break;
                        case "frame_rate": SetSelected(_cmbFps, val); break;
                        case "anisotropy": SetSelected(_cmbAniso, val); break;
                        case "stream_mb": if (decimal.TryParse(val, out d)) _numStream.Value = Math.Max(_numStream.Minimum, Math.Min(_numStream.Maximum, d)); break;
                        case "card_mb": if (decimal.TryParse(val, out d)) _numCard.Value = Math.Max(_numCard.Minimum, Math.Min(_numCard.Maximum, d)); break;
                        case "shader_extra": _chkShaderExtra.Checked = val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase); break;
                        case "amd_shader_opt": _chkAmdShaderOpt.Checked = val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase); break;
                        case "skip_intro": _chkSkipIntro.Checked = val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase); break;
                        case "hdr": if (_chkHdr != null) _chkHdr.Checked = val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase); break;
                        case "vsync": if (_chkVsync != null) _chkVsync.Checked = val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase); break;
                        case "menus_60": if (_chkMenus60 != null) _chkMenus60.Checked = val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase); break;
                        case "frame_warp": if (_chkFrameWarp != null) _chkFrameWarp.Checked = val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase); break;
                        case "anti_lag": if (_chkAntiLag != null) _chkAntiLag.Checked = val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase); break;
                        case "no_mods": if (_chkNoMods != null) _chkNoMods.Checked = val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase); break;
                        case "no_keep_drawn": if (_chkNoKeepDrawn != null) _chkNoKeepDrawn.Checked = val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase); break;
                        case "measure_shaders": _chkMeasure.Checked = val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase); break;
                        case "boost_mode": if (_chkBoost != null) _chkBoost.Checked = val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase); break;
                        case "host_cache": if (_cmbHostCache != null) SetSelected(_cmbHostCache, val); break;
                    }
                }
            }
            catch { }
        }

        private void SaveSettings()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Configuracoes do BrejalVI-Launcher");
            sb.AppendLine("game_dir = " + _txtGameDir.Text.Trim());
            sb.AppendLine("engine = " + (_cmbEngine != null ? GetSelected(_cmbEngine) : "normal"));
            sb.AppendLine("preset = " + GetSelected(_cmbUpscaler));
            sb.AppendLine("fg_mode = " + GetSelected(_cmbFg));
            sb.AppendLine("console = " + GetSelected(_cmbConsole));
            sb.AppendLine("frame_rate = " + GetSelected(_cmbFps));
            sb.AppendLine("anisotropy = " + GetSelected(_cmbAniso));
            sb.AppendLine("stream_mb = " + _numStream.Value.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("card_mb = " + _numCard.Value.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("shader_extra = " + (_chkShaderExtra.Checked ? "1" : "0"));
            sb.AppendLine("amd_shader_opt = " + (_chkAmdShaderOpt.Checked ? "1" : "0"));
            sb.AppendLine("skip_intro = " + (_chkSkipIntro.Checked ? "1" : "0"));
            sb.AppendLine("hdr = " + (_chkHdr != null && _chkHdr.Checked ? "1" : "0"));
            sb.AppendLine("vsync = " + (_chkVsync != null && _chkVsync.Checked ? "1" : "0"));
            sb.AppendLine("menus_60 = " + (_chkMenus60 != null && _chkMenus60.Checked ? "1" : "0"));
            sb.AppendLine("frame_warp = " + (_chkFrameWarp != null && _chkFrameWarp.Checked ? "1" : "0"));
            sb.AppendLine("anti_lag = " + (_chkAntiLag != null && _chkAntiLag.Checked ? "1" : "0"));
            sb.AppendLine("no_mods = " + (_chkNoMods != null && _chkNoMods.Checked ? "1" : "0"));
            sb.AppendLine("no_keep_drawn = " + (_chkNoKeepDrawn != null && _chkNoKeepDrawn.Checked ? "1" : "0"));
            sb.AppendLine("measure_shaders = " + (_chkMeasure.Checked ? "1" : "0"));
            sb.AppendLine("boost_mode = " + (_chkBoost != null && _chkBoost.Checked ? "1" : "0"));
            sb.AppendLine("host_cache = " + (_cmbHostCache != null ? GetSelected(_cmbHostCache) : "512"));
            File.WriteAllText(_settingsFile, sb.ToString(), Encoding.UTF8);
        }

        private void RefreshExeStatus()
        {
            var nativeExe = Path.Combine(_rootDir, @"bin\native\clancy-game.exe");
            var localExe = Path.Combine(_rootDir, "brejalvi.exe");
            var binExe = Path.Combine(_rootDir, @"bin\clancy.exe");
            var exe = (_cmbEngine != null && GetSelected(_cmbEngine) == "native" && File.Exists(nativeExe))
                ? nativeExe
                : (File.Exists(localExe) ? localExe : (File.Exists(binExe) ? binExe : nativeExe));
            if (File.Exists(exe))
            {
                var info = new FileInfo(exe);
                string tag = exe.IndexOf("clancy-game.exe", StringComparison.OrdinalIgnoreCase) >= 0 ? "Motor Nativo v3.1.18" : Path.GetFileName(exe);
                _lblExeStatus.Text = string.Format("● {0} pronto  ({1:dd/MM HH:mm})", tag, info.LastWriteTime);
                _lblExeStatus.ForeColor = PlayGreen1;
            }
            else
            {
                _lblExeStatus.Text = "● Executável não encontrado";
                _lblExeStatus.ForeColor = WarnAmber;
            }
        }

        private void RefreshLatestMetrics()
        {
            try
            {
                var nativeLog = Path.Combine(_rootDir, @"logs\native.log");
                var logsDir = Path.Combine(_rootDir, "run-logs");
                FileInfo latestCsv = Directory.Exists(logsDir)
                    ? new DirectoryInfo(logsDir).GetFiles("metrics-*.csv").Where(f => f.Length > 0).OrderByDescending(f => f.LastWriteTime).FirstOrDefault()
                    : null;
                if (File.Exists(nativeLog) && (latestCsv == null || new FileInfo(nativeLog).LastWriteTime >= latestCsv.LastWriteTime))
                {
                    var fpsList = new List<double>();
                    double nVramMax = 0, nRamMax = 0;
                    var rxFps = new Regex(@"([0-9]+\.[0-9]+)\s+fps,.*?\s([0-9]+)\s+of\s+[0-9]+\s+MiB\s+on\s+the\s+card");
                    var rxRam = new Regex(@"this program has\s+([0-9]+)\s+MB");
                    foreach (var line in File.ReadLines(nativeLog))
                    {
                        var m = rxFps.Match(line);
                        if (m.Success)
                        {
                            double fv, vv;
                            if (double.TryParse(m.Groups[1].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out fv) && fv > 0.5)
                                fpsList.Add(fv);
                            if (double.TryParse(m.Groups[2].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out vv) && vv > nVramMax)
                                nVramMax = vv;
                        }
                        var mr = rxRam.Match(line);
                        if (mr.Success)
                        {
                            double rv;
                            if (double.TryParse(mr.Groups[1].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out rv) && rv > nRamMax)
                                nRamMax = rv;
                        }
                    }
                    if (fpsList.Count > 0)
                    {
                        fpsList.Sort();
                        _lblStatFps.Text = string.Format("{0:0.0}", fpsList.Average());
                        _lblStatP50.Text = string.Format("{0:0.0}", fpsList[fpsList.Count / 2]);
                        _lblStatVram.Text = string.Format("{0:0} MB", nVramMax);
                        _lblStatRam.Text = nRamMax > 0 ? string.Format("{0:0} MB", nRamMax) : "--";
                        _lblStatMeta.Text = string.Format("Última sessão Nativa ({0:dd/MM HH:mm})  •  {1} amostras  •  native.log", new FileInfo(nativeLog).LastWriteTime, fpsList.Count);
                        return;
                    }
                }
                if (latestCsv == null) return;
                var latest = latestCsv;

                var frameMs = new List<double>();
                double vramMax = 0, ramMax = 0;

                using (var sr = new StreamReader(latest.FullName))
                {
                    var header = sr.ReadLine();
                    if (header == null) return;
                    var cols = header.Split(',').Select(c => c.Trim()).ToArray();
                    int iMs = Array.IndexOf(cols, "frame_ms");
                    int iDr = Array.IndexOf(cols, "draws");
                    int iVr = Array.IndexOf(cols, "vram_used_mb");
                    int iRa = Array.IndexOf(cols, "ram_commit_mb");
                    if (iMs < 0 || iDr < 0) return;

                    string line;
                    while ((line = sr.ReadLine()) != null)
                    {
                        var p = line.Split(',');
                        if (p.Length <= Math.Max(Math.Max(iMs, iDr), Math.Max(iVr, iRa))) continue;
                        int draws;
                        double ms;
                        if (!int.TryParse(p[iDr].Trim(), out draws) || draws <= 1000) continue;
                        if (!double.TryParse(p[iMs].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out ms)) continue;
                        frameMs.Add(ms);
                        double v;
                        if (iVr >= 0 && double.TryParse(p[iVr].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out v) && v > vramMax) vramMax = v;
                        if (iRa >= 0 && double.TryParse(p[iRa].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out v) && v > ramMax) ramMax = v;
                    }
                }

                if (frameMs.Count == 0) return;
                frameMs.Sort();
                double avg = frameMs.Average();
                double p50 = frameMs[(int)(frameMs.Count * 0.50)];
                double p99 = frameMs[Math.Min(frameMs.Count - 1, (int)(frameMs.Count * 0.99))];

                _lblStatFps.Text = string.Format("{0:0.0}", 1000.0 / avg);
                _lblStatP50.Text = string.Format("{0:0.0}", 1000.0 / p50);
                _lblStatVram.Text = string.Format("{0:0} MB", vramMax);
                _lblStatRam.Text = string.Format("{0:0} MB", ramMax);
                _lblStatMeta.Text = string.Format("Última sessão ({0:dd/MM HH:mm})  •  {1:N0} frames  •  p99: {2:0.0} ms  •  {3}",
                    latest.LastWriteTime, frameMs.Count, p99, latest.Name);
            }
            catch { }
        }

        private void LaunchGame()
        {
            LaunchGame(false);
        }

        private void LaunchGame(bool prepareOnly)
        {
            var gameDir = _txtGameDir.Text.Trim();
            if (string.IsNullOrEmpty(gameDir) || !File.Exists(Path.Combine(gameDir, "game_scarlett_master.exe")))
            {
                MessageBox.Show("Selecione a pasta do jogo (onde está game_scarlett_master.exe) usando o botão 'Procurar'.", "BrejalVI Beta 0.7.3", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            SaveSettings();
            UpdateProfileSummary();

            if (_cmbEngine != null && GetSelected(_cmbEngine) == "native")
            {
                LaunchNativeEngine(gameDir, prepareOnly);
                return;
            }

            var script = Path.Combine(_rootDir, "run-rx7600-tuned.ps1");
            if (!File.Exists(script))
            {
                MessageBox.Show("Script não encontrado:\n" + script, "BrejalVI Beta", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            SaveSettings();

            var args = new StringBuilder();
            args.Append("-NoProfile -ExecutionPolicy Bypass -File \"").Append(script).Append("\"");
            args.Append(" -GameDir \"").Append(gameDir).Append("\"");
            args.Append(" -Preset ").Append(GetSelected(_cmbUpscaler));
            args.Append(" -FgMode ").Append(GetSelected(_cmbFg));
            args.Append(" -Console ").Append(GetSelected(_cmbConsole));
            args.Append(" -FrameRate ").Append(GetSelected(_cmbFps));
            args.Append(" -Anisotropy ").Append(GetSelected(_cmbAniso));
            args.Append(" -StreamBudgetMB ").Append((int)_numStream.Value);
            args.Append(" -CardBudgetMB ").Append((int)_numCard.Value);
            if (_chkShaderExtra.Checked) args.Append(" -ShaderExtra");
            else args.Append(" -ReuseClancyCache");
            if (_chkAmdShaderOpt.Checked) args.Append(" -AmdShaderOpt");
            if (!_chkSkipIntro.Checked) args.Append(" -NoSkipIntro");
            if (_chkNoMods != null && _chkNoMods.Checked) args.Append(" -NoMods");
            if (_chkNoKeepDrawn != null && _chkNoKeepDrawn.Checked) args.Append(" -NoKeepDrawn");
            if (_chkMeasure.Checked) args.Append(" -MeasureShaders");
            if (prepareOnly) args.Append(" -PrepareOnly");

            try
            {
                var proc = Process.Start(new ProcessStartInfo("powershell.exe", args.ToString())
                {
                    WorkingDirectory = _rootDir,
                    UseShellExecute = true
                });
                _lblFooter.Text = prepareOnly
                    ? "Preparando shaders e pipelines... a janela fechará sozinha ao concluir."
                    : "Jogo iniciado! F9: painel  •  F10: menu gráfico  •  As métricas atualizam ao fechar.";
                if (proc != null)
                {
                    proc.EnableRaisingEvents = true;
                    proc.Exited += (s, e) =>
                    {
                        try
                        {
                            int code = proc.ExitCode;
                            BeginInvoke((Action)(() =>
                            {
                                if (prepareOnly)
                                {
                                    _lblFooter.Text = code == 0
                                        ? "Shaders e pipelines preparados e salvos! Pronto para jogar."
                                        : string.Format("Preparação encerrada (código {0}). Verifique a janela do console.", code);
                                }
                                else
                                {
                                    RefreshLatestMetrics();
                                    _lblFooter.Text = "Sessão encerrada — métricas atualizadas!";
                                }
                            }));
                        }
                        catch { }
                    };
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao iniciar:\n" + ex.Message, "BrejalVI Beta", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void StartCmd(string fileName)
        {
            var path = Path.Combine(_rootDir, fileName);
            if (!File.Exists(path))
            {
                MessageBox.Show("Arquivo não encontrado:\n" + path, "BrejalVI Beta", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Process.Start(new ProcessStartInfo("cmd.exe", "/c \"" + path + "\"") { WorkingDirectory = _rootDir, UseShellExecute = true });
        }

        private static void OpenPath(string path)
        {
            if (Directory.Exists(path) || File.Exists(path))
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            else
                MessageBox.Show("Caminho não encontrado:\n" + path, "BrejalVI Beta", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static string FormatSetupRefusal(string fullOut, int code)
        {
            if (string.IsNullOrWhiteSpace(fullOut))
                return "O preparador encerrou sem mensagem (código " + code + "). Verifique se o antivírus não bloqueou clancy-native.exe.";

            foreach (var rawLine in fullOut.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (rawLine.StartsWith("refused\t", StringComparison.OrdinalIgnoreCase))
                {
                    var parts = rawLine.Split('\t');
                    string kind = parts.Length > 1 ? parts[1].Trim().ToLowerInvariant() : "other";
                    string why = parts.Length > 2 ? parts[2].Trim() : rawLine;
                    switch (kind)
                    {
                        case "files":
                            return "Arquivo obrigatório faltando:\n" + why + "\n\nDica: extraia o pacote v0.7.1 completo mantendo a pasta bin\\D3D12\\ intacta.";
                        case "space":
                            return "Espaço em disco insuficiente (precisa de pelo menos 3 GB livres no disco do BrejalVI):\n" + why;
                        case "game":
                            return "Versão ou arquivo game_scarlett_master.exe incompatível:\n" + why;
                        case "card":
                            return "Placa de vídeo ou driver recusado pelo DirectX 12:\n" + why + "\n\nAtualize o driver da GPU (AMD/NVIDIA/Intel) e tente novamente.";
                        default:
                            return why;
                    }
                }
            }
            string trimmed = fullOut.Length > 500 ? fullOut.Substring(fullOut.Length - 500) : fullOut;
            return trimmed;
        }

        private void LaunchNativeEngine(string gameDir, bool prepareOnly)
        {
            string nativeDir = Path.Combine(_rootDir, @"bin\native");
            string gameExe = Path.Combine(nativeDir, "clancy-game.exe");
            string makerExe = Path.Combine(nativeDir, "clancy-native.exe");
            string dataDir = Directory.Exists(Path.Combine(_rootDir, "data")) ? Path.Combine(_rootDir, "data") : Path.Combine(_rootDir, "run-data");
            string cacheDir = Path.Combine(_rootDir, "cache");
            string logsDir = Path.Combine(_rootDir, "logs");
            Directory.CreateDirectory(dataDir);
            Directory.CreateDirectory(cacheDir);
            Directory.CreateDirectory(logsDir);

            string engineVer = "3.1.18";
            try
            {
                string vf = Path.Combine(_rootDir, "VERSION");
                if (File.Exists(vf))
                {
                    string vt = File.ReadAllText(vf).Trim();
                    if (!string.IsNullOrEmpty(vt)) engineVer = vt;
                }
            }
            catch { }
            string readyFile = Path.Combine(nativeDir, "ready.txt");
            bool needsSetup = !File.Exists(gameExe);
            if (!needsSetup)
            {
                try
                {
                    string readyHead = File.Exists(readyFile) ? File.ReadAllText(readyFile).Trim() : "";
                    string readyVer = readyHead.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
                    if (readyVer != engineVer)
                        needsSetup = true;
                }
                catch { needsSetup = true; }
            }

            if (prepareOnly || needsSetup)
            {
                if (!File.Exists(makerExe))
                {
                    MessageBox.Show("bin\\native\\clancy-native.exe não encontrado.\n\nBaixe o pacote Full ou Update novamente em Releases.", "BrejalVI Beta 0.7.3", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                string gameExeSrc = Path.Combine(gameDir, "game_scarlett_master.exe");
                if (!File.Exists(gameExeSrc))
                {
                    MessageBox.Show("game_scarlett_master.exe não encontrado em:\n" + gameDir + "\n\nUse o botão 'Procurar' na aba Início e selecione a pasta correta do jogo.", "BrejalVI Beta 0.7.3", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (Process.GetProcessesByName("clancy-game").Length > 0)
                {
                    MessageBox.Show("O jogo (clancy-game.exe) ainda está aberto em segundo plano.\n\nFeche o jogo antes de atualizar o Motor Nativo.", "BrejalVI Beta 0.7.3", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Auto-heal bin\D3D12\D3D12Core.dll (fixes exit code 3 when updating from v0.1-v0.3 or extracting update.zip cleanly)
                string targetD3d = Path.Combine(_rootDir, @"bin\D3D12\D3D12Core.dll");
                if (!File.Exists(targetD3d))
                {
                    string[] d3dCandidates = new[]
                    {
                        Path.Combine(_rootDir, @"D3D12\D3D12Core.dll"),
                        Path.Combine(nativeDir, @"D3D12\D3D12Core.dll"),
                        Path.Combine(gameDir, @"clancy\bin\D3D12\D3D12Core.dll")
                    };
                    foreach (var cand in d3dCandidates)
                    {
                        if (File.Exists(cand))
                        {
                            try
                            {
                                string candDir = Path.GetDirectoryName(cand);
                                string destDir = Path.Combine(_rootDir, @"bin\D3D12");
                                Directory.CreateDirectory(destDir);
                                foreach (var f in Directory.GetFiles(candDir))
                                    File.Copy(f, Path.Combine(destDir, Path.GetFileName(f)), true);
                                break;
                            }
                            catch { }
                        }
                    }
                }
                if (!File.Exists(targetD3d) && !File.Exists(Path.Combine(nativeDir, @"D3D12\D3D12Core.dll")))
                {
                    MessageBox.Show(
                        "Arquivo obrigatório ausente: bin\\D3D12\\D3D12Core.dll\n\n" +
                        "Sem ele o Motor Nativo encerra com código 3.\n" +
                        "Extraia o pacote BrejalVI-Beta-v0.7.1-full.zip (ou v0.7.1-update.zip) mantendo todas as pastas intactas.",
                        "BrejalVI Beta 0.7.3",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    return;
                }

                // Clean stale prepare-stop flag so setup does not abort immediately
                try
                {
                    string stopFlag = Path.Combine(nativeDir, "prepare-stop");
                    if (File.Exists(stopFlag)) File.Delete(stopFlag);
                }
                catch { }

                string nativeCmd = needsSetup
                    ? string.Format("setup \"{0}\" \"{1}\" \"{2}\" \"{2}\"", gameExeSrc, nativeDir, engineVer)
                    : string.Format("compile \"{0}\" alone", nativeDir);
                if (needsSetup)
                {
                    string msg = !File.Exists(gameExe)
                        ? "Primeira vez no Motor Nativo!\n\nO BrejalVI vai montar os arquivos do jogo em bin\\native\\ (5–15 min uma única vez). Acompanhe o progresso no rodapé."
                        : string.Format("Atualização do Motor Nativo para v{0}!\n\nO BrejalVI vai atualizar os arquivos do motor em bin\\native\\ (reaproveitando o que não mudou). Acompanhe o progresso no rodapé.", engineVer);
                    MessageBox.Show(msg, "BrejalVI Beta 0.7.3", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                string setupLogPath = Path.Combine(logsDir, needsSetup ? "native-setup.log" : "native-compile.log");
                var prepPsi = new ProcessStartInfo(makerExe, nativeCmd)
                {
                    WorkingDirectory = nativeDir,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                prepPsi.EnvironmentVariables["CLANCY_HOME"] = _rootDir;
                prepPsi.EnvironmentVariables["CLANCY_GAME_DIR"] = gameDir;
                prepPsi.EnvironmentVariables["CLANCY_DATA_DIR"] = dataDir;
                prepPsi.EnvironmentVariables["CLANCY_CACHE_DIR"] = cacheDir;
                prepPsi.EnvironmentVariables["CLANCY_LOG_FILE"] = Path.Combine(logsDir, "native-compile.log");

                _lblFooter.Text = needsSetup
                    ? string.Format("Preparando Motor Nativo v{0}... aguarde (0%)", engineVer)
                    : "Preparando pipelines do Motor Nativo... aguarde";

                string progFile = Path.Combine(nativeDir, "prepare-progress.txt");
                var progTimer = new System.Windows.Forms.Timer { Interval = 1000 };
                progTimer.Tick += (ts, te) =>
                {
                    try
                    {
                        if (!File.Exists(progFile)) return;
                        long made = 0, total = 0;
                        string phase = "";
                        foreach (var pl in File.ReadAllLines(progFile))
                        {
                            var parts = pl.Split('\t');
                            if (parts.Length < 2) continue;
                            if (parts[0] == "made") long.TryParse(parts[1], out made);
                            else if (parts[0] == "total") long.TryParse(parts[1], out total);
                            else if (parts[0] == "phase") phase = parts[1];
                        }
                        if (total > 0)
                        {
                            int pct = (int)Math.Min(100, (made * 100) / total);
                            _lblFooter.Text = string.Format("Preparando Motor Nativo v{0} ({1}): {2}%  ({3:N0} / {4:N0})", engineVer, phase, pct, made, total);
                        }
                        else if (!string.IsNullOrEmpty(phase))
                        {
                            _lblFooter.Text = string.Format("Preparando Motor Nativo v{0} ({1})...", engineVer, phase);
                        }
                    }
                    catch { }
                };
                progTimer.Start();

                ThreadPool.QueueUserWorkItem(_ =>
                {
                    int code = -1;
                    var outBuf = new StringBuilder();
                    var errBuf = new StringBuilder();
                    string launchErr = null;
                    try
                    {
                        using (var prepProc = Process.Start(prepPsi))
                        {
                            if (prepProc != null)
                            {
                                prepProc.OutputDataReceived += (s, e) => { if (e.Data != null) lock (outBuf) outBuf.AppendLine(e.Data); };
                                prepProc.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (errBuf) errBuf.AppendLine(e.Data); };
                                prepProc.BeginOutputReadLine();
                                prepProc.BeginErrorReadLine();
                                prepProc.WaitForExit();
                                code = prepProc.ExitCode;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        launchErr = ex.Message;
                    }

                    string fullOut = (outBuf.ToString() + "\n" + errBuf.ToString()).Trim();
                    try
                    {
                        File.WriteAllText(setupLogPath,
                            string.Format("cmd: {0} {1}\nexit: {2}\n---\n{3}\n", makerExe, nativeCmd, code, fullOut),
                            new UTF8Encoding(false));
                    }
                    catch { }

                    try
                    {
                        BeginInvoke((Action)(() =>
                        {
                            try { progTimer.Stop(); progTimer.Dispose(); } catch { }
                            RefreshExeStatus();
                            if (launchErr != null)
                            {
                                _lblFooter.Text = "Erro ao iniciar preparo do Motor Nativo.";
                                MessageBox.Show("Erro ao iniciar preparo do Motor Nativo:\n" + launchErr, "BrejalVI Beta 0.7.3", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                            else if (code == 0)
                            {
                                _lblFooter.Text = string.Format("Motor Nativo v{0} pronto! Clique em JOGAR.", engineVer);
                                MessageBox.Show(string.Format("Motor Nativo v{0} atualizado e pronto!\n\nAgora clique em '▶ JOGAR'.", engineVer), "BrejalVI Beta 0.7.3", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            }
                            else
                            {
                                string detail = FormatSetupRefusal(fullOut, code);
                                _lblFooter.Text = string.Format("Preparo encerrado (código {0}) — veja o aviso.", code);
                                MessageBox.Show(
                                    string.Format("O preparo do Motor Nativo falhou (código {0}).\n\nMotivo:\n{1}\n\nLog salvo em:\n{2}", code, detail, setupLogPath),
                                    "BrejalVI Beta 0.7.3",
                                    MessageBoxButtons.OK,
                                    MessageBoxIcon.Error);
                            }
                        }));
                    }
                    catch { }
                });
                return;
            }

            // Sync settings.ini for keys read directly by the native engine (upscaler, hdr, frame_generation)
            string preset = GetSelected(_cmbUpscaler);
            string fg = GetSelected(_cmbFg);
            string upName = preset == "xbox-native" ? "off" : "fsr";
            string upMode = "quality";
            if (preset == "fsr4-native") upMode = "native";
            else if (preset == "fsr4-72") upMode = "0.72";
            else if (preset == "fsr4-ultraq" || preset == "fsr4-85") upMode = "ultra quality";
            string upModeIni = (upMode == "0.72") ? "quality" : upMode;
            string settingsPath = Path.Combine(dataDir, @"7952987A\settings.ini");
            WriteDefault8GbSettingsIfMissing(settingsPath);
            if (File.Exists(settingsPath))
            {
                var patch = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                patch["upscaler"] = upName;
                patch["upscaler_mode"] = upModeIni;
                patch["frame_rate"] = GetSelected(_cmbFps);
                patch["hdr"] = (_chkHdr != null && _chkHdr.Checked) ? "on" : "off";
                patch["frame_generation"] = fg == "off" ? "off" : "2x";
                patch["frame_generator"] = fg == "xess-fg" ? "xess" : (fg == "amd-proxy" ? "fsr" : "default");
                patch["vsync"] = (_chkVsync != null && _chkVsync.Checked) ? "on" : "off";
                ApplyIniPatch(settingsPath, patch);
            }

            var psi = new ProcessStartInfo(gameExe)
            {
                WorkingDirectory = nativeDir,
                UseShellExecute = false
            };
            var env = psi.EnvironmentVariables;
            env["CLANCY_HOME"] = _rootDir;
            env["CLANCY_GAME_DIR"] = gameDir;
            env["CLANCY_DATA_DIR"] = dataDir;
            env["CLANCY_CACHE_DIR"] = cacheDir;
            env["CLANCY_LOG_FILE"] = Path.Combine(logsDir, "native.log");
            env["CLANCY_CONSOLE"] = GetSelected(_cmbConsole);
            // Keep Series S graphics pool at 1,277 MiB instead of v3.1.18's 2,199 MiB (+922 MiB)
            // to preserve ~922 MiB of real VRAM headroom on 8 GB cards.
            if (GetSelected(_cmbConsole) == "series-s") env["CLANCY_SERIES_S_POOL"] = "0";
            else env.Remove("CLANCY_SERIES_S_POOL");
            int rawStream = (int)_numStream.Value;
            if (rawStream >= 1000)
                env["CLANCY_STREAM_BUDGET_MB"] = rawStream.ToString(CultureInfo.InvariantCulture);
            else
                env.Remove("CLANCY_STREAM_BUDGET_MB");
            // Prevent stale F10 menu_style.ini keys (stream_budget / rrb) from overriding Auto 8 GB mode
            string menuStylePath = Path.Combine(dataDir, @"7952987A\menu_style.ini");
            if (File.Exists(menuStylePath))
            {
                try
                {
                    var mLines = File.ReadAllLines(menuStylePath);
                    var kept = new List<string>(mLines.Length);
                    bool changed = false;
                    foreach (var ml in mLines)
                    {
                        var trimmed = ml.Trim();
                        bool isStream = rawStream < 1000 && (trimmed.StartsWith("stream_budget", StringComparison.OrdinalIgnoreCase) && trimmed.IndexOf('=') > 0);
                        bool isRrb = trimmed.StartsWith("rrb", StringComparison.OrdinalIgnoreCase) && trimmed.IndexOf('=') > 0 && trimmed.Substring(0, trimmed.IndexOf('=')).Trim().Equals("rrb", StringComparison.OrdinalIgnoreCase);
                        if (isStream || isRrb) { changed = true; continue; }
                        kept.Add(ml);
                    }
                    if (changed) File.WriteAllLines(menuStylePath, kept, new UTF8Encoding(false));
                }
                catch { }
            }
            int[] validNativeBudgets = new[] { 4096, 6144, 8192, 10240, 12288, 16384, 20480 };
            int rawCard = (int)_numCard.Value;
            if (Array.IndexOf(validNativeBudgets, rawCard) >= 0)
                env["CLANCY_CARD_BUDGET_MB"] = rawCard.ToString(CultureInfo.InvariantCulture);
            else
                env.Remove("CLANCY_CARD_BUDGET_MB");
            // Do not force CLANCY_RRB=1: it evicts file textures early (room - 10%) over PCIe
            // and caused severe drops on GPUs without Resizable BAR; v3.1.0's built-in relief handles overflow.
            env.Remove("CLANCY_RRB");
            // On 8 GB cards, GPU_UPLOAD=1 (in_place) places ~1.3 GB of CPU-written buffers in VRAM
            // and triggers Windows eviction (7.9 GB -> 7 FPS). In v3.1.2+, GPU_UPLOAD=0 keeps those
            // in system RAM with fast card-side frame copies, leaving ~1.3 GB VRAM headroom.
            env["CLANCY_NATIVE_RENDER_GPU_UPLOAD"] = "0";
            // v3.1.10+ natively releases idle RT heaps on Radeon when VRAM is short (300 frames / 5s)
            // while keeping them mapped when headroom is available; let upstream manage it cleanly.
            env.Remove("CLANCY_RT_STAYS_MAPPED");
            string hc = _cmbHostCache != null ? GetSelected(_cmbHostCache) : "512";
            if (!string.IsNullOrEmpty(hc)) env["CLANCY_HOST_CACHE"] = hc;
            else env.Remove("CLANCY_HOST_CACHE");
            env["CLANCY_FRAME_RATE"] = GetSelected(_cmbFps);
            env["CLANCY_DISPLAY_MODE"] = "borderless";
            env["CLANCY_SKIP_INTRO"] = _chkSkipIntro.Checked ? "1" : "0";
            env["CLANCY_PRIORITY"] = "above_normal";
            env["CLANCY_MMCSS"] = "1";
            env["CLANCY_HDR"] = (_chkHdr != null && _chkHdr.Checked) ? "1" : "0";
            env["CLANCY_CONTROLS_INI"] = Path.Combine(_rootDir, @"bin\controls.ini");
            env["CLANCY_UPSCALER"] = upName;
            env["CLANCY_UPSCALER_SCALE"] = upMode;
            if (preset.StartsWith("fsr4")) env["CLANCY_FSR_VERSION"] = "4";
            else if (preset.StartsWith("fsr3")) env["CLANCY_FSR_VERSION"] = "3";

            string af = GetSelected(_cmbAniso);
            if (af != "title") env["CLANCY_ANISOTROPY"] = af;
            else env.Remove("CLANCY_ANISOTROPY");

            if (_chkVsync != null && _chkVsync.Checked) env["CLANCY_NO_TEARING"] = "1";
            else env.Remove("CLANCY_NO_TEARING");

            if (_chkNoMods != null && _chkNoMods.Checked) env["CLANCY_NO_MODS"] = "1";
            else env.Remove("CLANCY_NO_MODS");

            if (_chkMenus60 != null && _chkMenus60.Checked) env["CLANCY_MENUS_60"] = "1";
            else env.Remove("CLANCY_MENUS_60");

            if (_chkFrameWarp != null && _chkFrameWarp.Checked) env["CLANCY_FRAME_WARP"] = "1";
            else env.Remove("CLANCY_FRAME_WARP");

            if (_chkAntiLag != null && _chkAntiLag.Checked) env["CLANCY_ANTI_LAG"] = "1";
            else env.Remove("CLANCY_ANTI_LAG");

            string fsrDir = Path.Combine(_rootDir, @"bin\fsr");
            if (Directory.Exists(fsrDir)) env["CLANCY_FSR_PATH"] = fsrDir;
            string xessDir = Path.Combine(_rootDir, @"bin\xess");
            if (fg == "xess-fg" && File.Exists(Path.Combine(xessDir, "libxess_fg.dll")))
            {
                env["CLANCY_XESS_PATH"] = xessDir;
                env["CLANCY_XESS_FG"] = "2";
            }
            else env.Remove("CLANCY_XESS_FG");

            int boostClosed = 0;
            long boostFreedMb = 0;
            if (_chkBoost != null && _chkBoost.Checked)
            {
                RunBoostClose(out boostClosed, out boostFreedMb);
            }

            try
            {
                var proc = Process.Start(psi);
                _lblFooter.Text = boostClosed > 0
                    ? string.Format("Motor Nativo v3.1.18 iniciado! Modo Boost fechou {0} app(s) (~{1} MB livres) — reabre ao sair.", boostClosed, boostFreedMb)
                    : "Motor Nativo v3.1.18 iniciado! F9: painel  •  F10: menu gráfico  •  Métricas atualizam ao fechar.";
                if (proc != null)
                {
                    proc.EnableRaisingEvents = true;
                    proc.Exited += (s, e) =>
                    {
                        try
                        {
                            BeginInvoke((Action)(() =>
                            {
                                int reopened = RunBoostReopen();
                                RefreshLatestMetrics();
                                _lblFooter.Text = reopened > 0
                                    ? string.Format("Sessão encerrada — métricas atualizadas e {0} app(s) do Modo Boost reabertos!", reopened)
                                    : "Sessão encerrada — métricas do native.log atualizadas!";
                            }));
                        }
                        catch { }
                    };
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao iniciar Motor Nativo:\n" + ex.Message, "BrejalVI Beta 0.7.3", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static readonly HashSet<string> BoostTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "brave", "chrome", "msedge", "firefox", "opera", "vivaldi",
            "discord", "spotify", "epicgameslauncher", "wps", "wpscloudsvr", "obs64",
            "RadeonSoftware"
        };

        private static readonly HashSet<string> BoostNoReopen = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "RadeonSoftware"
        };

        private void RunBoostClose(out int closedApps, out long freedMb)
        {
            closedApps = 0;
            freedMb = 0;
            _boostClosedPaths.Clear();
            var byName = new Dictionary<string, List<Process>>(StringComparer.OrdinalIgnoreCase);
            var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                // Gracefully shut down Steam + steamwebhelper via official `steam.exe -shutdown`
                try
                {
                    var steamProcs = Process.GetProcessesByName("steam");
                    if (steamProcs.Length > 0)
                    {
                        string steamExe = null;
                        long steamBytes = 0;
                        foreach (var sp in steamProcs)
                        {
                            try
                            {
                                steamBytes += sp.WorkingSet64;
                                if (steamExe == null && sp.MainModule != null) steamExe = sp.MainModule.FileName;
                            }
                            catch { }
                        }
                        foreach (var wh in Process.GetProcessesByName("steamwebhelper"))
                        {
                            try { steamBytes += wh.WorkingSet64; } catch { }
                            try { wh.Dispose(); } catch { }
                        }
                        if (!string.IsNullOrEmpty(steamExe) && File.Exists(steamExe))
                        {
                            try
                            {
                                Process.Start(new ProcessStartInfo(steamExe, "-shutdown")
                                {
                                    UseShellExecute = false,
                                    CreateNoWindow = true
                                });
                                bool exited = true;
                                foreach (var sp in steamProcs)
                                {
                                    try { if (!sp.WaitForExit(3000)) exited = false; } catch { }
                                }
                                if (exited)
                                {
                                    closedApps++;
                                    freedMb += steamBytes / (1024L * 1024L);
                                    if (seenPaths.Add(steamExe)) _boostClosedPaths.Add(steamExe);
                                }
                            }
                            catch { }
                        }
                        foreach (var sp in steamProcs) { try { sp.Dispose(); } catch { } }
                    }
                }
                catch { }

                // Close Seelen UI gracefully via `slu.exe quit` so slu-service.exe does NOT auto-restart it
                // (~930-1000 MB VRAM + ~1.5 GB RAM freed) — auto-reopened on game exit
                try
                {
                    var seelenProcs = Process.GetProcessesByName("seelen-ui");
                    if (seelenProcs.Length > 0)
                    {
                        string seelenExe = null;
                        long seelenBytes = 0;
                        foreach (var sp in seelenProcs)
                        {
                            try
                            {
                                seelenBytes += sp.WorkingSet64;
                                if (seelenExe == null && sp.MainModule != null) seelenExe = sp.MainModule.FileName;
                            }
                            catch { }
                        }

                        bool anyClosed = false;
                        string seelenDir = !string.IsNullOrEmpty(seelenExe) ? Path.GetDirectoryName(seelenExe) : null;
                        string sluCli = !string.IsNullOrEmpty(seelenDir) ? Path.Combine(seelenDir, "slu.exe") : null;
                        if (string.IsNullOrEmpty(sluCli) || !File.Exists(sluCli))
                        {
                            string defSlu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Seelen\Seelen UI\slu.exe");
                            if (File.Exists(defSlu)) sluCli = defSlu;
                        }

                        if (!string.IsNullOrEmpty(sluCli) && File.Exists(sluCli))
                        {
                            try
                            {
                                var qp = Process.Start(new ProcessStartInfo(sluCli, "quit")
                                {
                                    WorkingDirectory = Path.GetDirectoryName(sluCli),
                                    UseShellExecute = false,
                                    CreateNoWindow = true
                                });
                                if (qp != null) { qp.WaitForExit(4000); qp.Dispose(); }
                                foreach (var sp in seelenProcs)
                                {
                                    try { if (sp.WaitForExit(4000) || sp.HasExited) anyClosed = true; } catch { }
                                }
                            }
                            catch { }
                        }

                        // Fallback only if slu.exe wasn't found or seelen-ui refused to exit gracefully
                        foreach (var sp in seelenProcs)
                        {
                            try
                            {
                                if (!sp.HasExited)
                                {
                                    if (sp.MainWindowHandle != IntPtr.Zero) sp.CloseMainWindow();
                                    if (!sp.WaitForExit(1500))
                                    {
                                        var tk = Process.Start(new ProcessStartInfo("taskkill", "/PID " + sp.Id + " /T /F")
                                        {
                                            UseShellExecute = false,
                                            CreateNoWindow = true
                                        });
                                        if (tk != null) { tk.WaitForExit(3000); tk.Dispose(); }
                                        sp.WaitForExit(2000);
                                    }
                                    if (sp.HasExited) anyClosed = true;
                                }
                            }
                            catch { }
                            try { sp.Dispose(); } catch { }
                        }
                        if (anyClosed)
                        {
                            Thread.Sleep(500);
                            closedApps++;
                            freedMb += Math.Max(seelenBytes / (1024L * 1024L), 950);
                            if (!string.IsNullOrEmpty(seelenExe) && File.Exists(seelenExe) && seenPaths.Add(seelenExe))
                                _boostClosedPaths.Add(seelenExe);
                        }
                    }
                }
                catch { }

                foreach (var p in Process.GetProcesses())
                {
                    try
                    {
                        if (BoostTargets.Contains(p.ProcessName))
                        {
                            List<Process> list;
                            if (!byName.TryGetValue(p.ProcessName, out list))
                            {
                                list = new List<Process>();
                                byName[p.ProcessName] = list;
                            }
                            list.Add(p);
                        }
                        else
                        {
                            p.Dispose();
                        }
                    }
                    catch { try { p.Dispose(); } catch { } }
                }

                foreach (var kv in byName)
                {
                    long groupBytes = 0;
                    string exePath = null;
                    bool sentClose = false;
                    foreach (var p in kv.Value)
                    {
                        try
                        {
                            groupBytes += p.WorkingSet64;
                            if (exePath == null)
                            {
                                try { exePath = p.MainModule != null ? p.MainModule.FileName : null; } catch { }
                            }
                            if (p.MainWindowHandle != IntPtr.Zero)
                            {
                                if (p.CloseMainWindow()) sentClose = true;
                            }
                        }
                        catch { }
                    }

                    if (!sentClose)
                    {
                        foreach (var p in kv.Value) { try { p.Dispose(); } catch { } }
                        continue;
                    }

                    // Wait gently up to 1.5s for main window processes to exit
                    bool exited = true;
                    foreach (var p in kv.Value)
                    {
                        try
                        {
                            if (p.MainWindowHandle != IntPtr.Zero && !p.WaitForExit(1500))
                                exited = false;
                        }
                        catch { }
                    }
                    if (exited)
                    {
                        closedApps++;
                        freedMb += groupBytes / (1024L * 1024L);
                        if (!BoostNoReopen.Contains(kv.Key) && !string.IsNullOrEmpty(exePath) && File.Exists(exePath) && seenPaths.Add(exePath))
                            _boostClosedPaths.Add(exePath);
                    }
                    foreach (var p in kv.Value) { try { p.Dispose(); } catch { } }
                }
            }
            catch { }
        }

        private int RunBoostReopen()
        {
            int count = 0;
            var toOpen = new List<string>(_boostClosedPaths);
            _boostClosedPaths.Clear();
            foreach (var exePath in toOpen)
            {
                try
                {
                    if (!File.Exists(exePath)) continue;
                    Process.Start(new ProcessStartInfo(exePath) { UseShellExecute = true });
                    count++;
                }
                catch { }
            }
            return count;
        }

        private void RestoreBackup()
        {
            var ini = Path.Combine(_rootDir, @"run-data\7952987A\settings.ini");
            var bak = Path.Combine(_rootDir, @"run-data\7952987A\settings.ini.pre-hybrid.bak");
            if (!File.Exists(bak))
            {
                MessageBox.Show("Backup settings.ini.pre-hybrid.bak não encontrado.", "BrejalVI Beta", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (MessageBox.Show("Restaurar settings.ini para antes do perfil Series X Híbrido?", "BrejalVI Beta", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                File.Copy(bak, ini, true);
                MessageBox.Show("settings.ini restaurado com sucesso!", "BrejalVI Beta", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }
}
