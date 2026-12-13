// The Last Caretaker VR - modern installer window with the VR mode entry.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace TLCVR
{
    internal sealed class MainForm : Form
    {
        internal static readonly Color Bg = Color.FromArgb(15, 17, 22);
        internal static readonly Color Card = Color.FromArgb(23, 26, 33);
        internal static readonly Color CardBorder = Color.FromArgb(39, 44, 56);
        internal static readonly Color Field = Color.FromArgb(13, 16, 21);
        internal static readonly Color TextMain = Color.FromArgb(238, 241, 246);
        internal static readonly Color TextDim = Color.FromArgb(145, 154, 170);
        internal static readonly Color Accent = Color.FromArgb(232, 177, 92);
        internal static readonly Color AccentHover = Color.FromArgb(243, 193, 114);
        internal static readonly Color AccentDown = Color.FromArgb(214, 158, 72);
        internal static readonly Color Green = Color.FromArgb(92, 202, 142);
        internal static readonly Color GreenHover = Color.FromArgb(110, 216, 158);
        internal static readonly Color GreenDown = Color.FromArgb(74, 180, 124);
        internal static readonly Color Danger = Color.FromArgb(226, 122, 122);

        private readonly Core _core;
        private readonly TextBox _gameBox;
        private readonly Label _statusLabel;
        private readonly Label _detectedLabel;
        private readonly TextBox _logBox;
        private readonly SelectControl _runtimeSelector;
        private readonly FlatButton _installButton;
        private readonly FlatButton _playButton;
        private readonly FlatButton _folderButton;
        private readonly FlatButton _removeButton;
        private bool _busy;
        private bool _loading;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string subApp, string subIdList);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam);

        public MainForm(Core core)
        {
            _core = core;
            _core.Message += AppendLog;
            _loading = true;

            Text = "The Last Caretaker VR Setup";
            ClientSize = new Size(720, 580);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Bg;
            ForeColor = TextMain;
            Font = new Font("Segoe UI", 9f);
            AutoScaleMode = AutoScaleMode.Font;
            DoubleBuffered = true;

            Panel accent = new Panel();
            accent.Location = new Point(24, 19);
            accent.Size = new Size(4, 42);
            accent.BackColor = Accent;
            Controls.Add(accent);

            Label title = new Label();
            title.Text = "The Last Caretaker VR";
            title.Font = new Font("Segoe UI", 20f, FontStyle.Bold);
            title.AutoSize = true;
            title.Location = new Point(38, 12);
            title.ForeColor = TextMain;
            Controls.Add(title);

            Label version = new Label();
            version.Text = "v" + Application.ProductVersion;
            version.AutoSize = false;
            version.TextAlign = ContentAlignment.MiddleRight;
            version.Location = new Point(590, 22);
            version.Size = new Size(104, 22);
            version.ForeColor = TextDim;
            version.Font = new Font("Segoe UI", 8.5f);
            Controls.Add(version);

            Label subtitle = new Label();
            subtitle.Text = "Install the VR profile, the injector and a desktop shortcut.";
            subtitle.AutoSize = true;
            subtitle.Location = new Point(40, 51);
            subtitle.ForeColor = TextDim;
            Controls.Add(subtitle);

            Panel line = new Panel();
            line.Location = new Point(24, 86);
            line.Size = new Size(670, 1);
            line.BackColor = CardBorder;
            Controls.Add(line);

            _statusLabel = new Label();
            _statusLabel.AutoSize = false;
            _statusLabel.AutoEllipsis = true;
            _statusLabel.Location = new Point(26, 96);
            _statusLabel.Size = new Size(668, 20);
            _statusLabel.ForeColor = Accent;
            _statusLabel.Font = new Font("Segoe UI", 8.5f);
            _statusLabel.Text = "Checking...";
            Controls.Add(_statusLabel);

            CardPanel gameCard = new CardPanel();
            gameCard.Location = new Point(24, 124);
            gameCard.Size = new Size(670, 96);
            Controls.Add(gameCard);

            gameCard.Controls.Add(SectionLabel("GAME FOLDER", 16, 12));

            FieldPanel gameField = new FieldPanel();
            gameField.Location = new Point(16, 28);
            gameField.Size = new Size(496, 30);
            gameCard.Controls.Add(gameField);

            _gameBox = new TextBox();
            _gameBox.Location = new Point(11, 6);
            _gameBox.Size = new Size(472, 20);
            _gameBox.BackColor = Field;
            _gameBox.ForeColor = TextMain;
            _gameBox.BorderStyle = BorderStyle.None;
            _gameBox.Font = new Font("Segoe UI", 9.5f);
            _gameBox.Leave += delegate
            {
                _core.GameDir = _gameBox.Text;
                _gameBox.Text = _core.GameDir ?? _gameBox.Text;
                RefreshStatus();
            };
            gameField.Controls.Add(_gameBox);

            FlatButton browse = new FlatButton("Browse...", Color.FromArgb(35, 40, 50),
                Color.FromArgb(43, 49, 61), Color.FromArgb(30, 35, 44), TextMain,
                Color.FromArgb(52, 58, 72));
            browse.Location = new Point(522, 28);
            browse.Size = new Size(128, 30);
            browse.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            browse.Click += BrowseClick;
            gameCard.Controls.Add(browse);

            Label gameHint = new Label();
            gameHint.Text = @"The folder with Voyage-Win64-Shipping.exe  ·  ...\Voyage\Voyage\Binaries\Win64";
            gameHint.AutoSize = true;
            gameHint.Location = new Point(16, 64);
            gameHint.ForeColor = TextDim;
            gameHint.Font = new Font("Segoe UI", 8f);
            gameCard.Controls.Add(gameHint);

            CardPanel runtimeCard = new CardPanel();
            runtimeCard.Location = new Point(24, 232);
            runtimeCard.Size = new Size(670, 88);
            Controls.Add(runtimeCard);

            runtimeCard.Controls.Add(SectionLabel("VR RUNTIME", 16, 12));

            _runtimeSelector = new SelectControl(new string[]
            {
                "Automatic (recommended)",
                "SteamVR (OpenVR)",
                "OpenXR"
            });
            _runtimeSelector.Location = new Point(16, 29);
            _runtimeSelector.Size = new Size(250, 30);
            _runtimeSelector.SelectedIndexChanged += RuntimeChanged;
            runtimeCard.Controls.Add(_runtimeSelector);

            _detectedLabel = new Label();
            _detectedLabel.AutoSize = false;
            _detectedLabel.AutoEllipsis = true;
            _detectedLabel.Location = new Point(282, 36);
            _detectedLabel.Size = new Size(368, 20);
            _detectedLabel.ForeColor = TextDim;
            _detectedLabel.Font = new Font("Segoe UI", 8.5f);
            _detectedLabel.Text = "Detecting...";
            runtimeCard.Controls.Add(_detectedLabel);

            Label runtimeHint = new Label();
            runtimeHint.Text = "Automatic uses OpenXR first, then SteamVR. SteamVR starts when needed.";
            runtimeHint.AutoSize = true;
            runtimeHint.Location = new Point(16, 62);
            runtimeHint.ForeColor = TextDim;
            runtimeHint.Font = new Font("Segoe UI", 8f);
            runtimeCard.Controls.Add(runtimeHint);

            CardPanel logCard = new CardPanel();
            logCard.Location = new Point(24, 332);
            logCard.Size = new Size(670, 152);
            Controls.Add(logCard);

            logCard.Controls.Add(SectionLabel("ACTIVITY", 16, 12));

            FieldPanel logField = new FieldPanel();
            logField.Location = new Point(16, 32);
            logField.Size = new Size(638, 104);
            logCard.Controls.Add(logField);

            _logBox = new TextBox();
            _logBox.Multiline = true;
            _logBox.ReadOnly = true;
            _logBox.ScrollBars = ScrollBars.Vertical;
            _logBox.Location = new Point(10, 8);
            _logBox.Size = new Size(616, 88);
            _logBox.BackColor = Field;
            _logBox.ForeColor = Color.FromArgb(178, 187, 201);
            _logBox.BorderStyle = BorderStyle.None;
            _logBox.Font = new Font("Consolas", 8.5f);
            _logBox.HandleCreated += delegate
            {
                try { SetWindowTheme(_logBox.Handle, "DarkMode_Explorer", null); }
                catch { }
            };
            logField.Controls.Add(_logBox);

            _installButton = new FlatButton("Install", Accent, AccentHover, AccentDown,
                Color.FromArgb(28, 22, 12), Color.Empty);
            _installButton.Location = new Point(24, 500);
            _installButton.Size = new Size(150, 40);
            _installButton.Click += delegate
            {
                _core.GameDir = _gameBox.Text;
                RunAsync("Install", delegate { return _core.Install(); },
                    "Install complete. The profile, UEVR and the shortcut are ready.");
            };
            Controls.Add(_installButton);

            _playButton = new FlatButton("Start VR mode", Green, GreenHover, GreenDown,
                Color.FromArgb(12, 30, 21), Color.Empty);
            _playButton.Location = new Point(186, 500);
            _playButton.Size = new Size(190, 40);
            _playButton.Click += delegate
            {
                _core.GameDir = _gameBox.Text;
                RunAsync("VR mode", delegate { return _core.Launch(false); },
                    "VR is running. Insert opens the UEVR menu.");
            };
            Controls.Add(_playButton);

            _folderButton = new FlatButton("UEVR folder", Color.FromArgb(35, 40, 50),
                Color.FromArgb(43, 49, 61), Color.FromArgb(30, 35, 44), TextMain,
                Color.FromArgb(52, 58, 72));
            _folderButton.Location = new Point(388, 500);
            _folderButton.Size = new Size(150, 40);
            _folderButton.Click += delegate
            {
                string path = _core.UevrPath;
                if (string.IsNullOrEmpty(path) || !Directory.Exists(path)) { path = Core.UevrDefaultDir; }
                try { Process.Start("explorer.exe", "\"" + path + "\""); }
                catch { }
            };
            Controls.Add(_folderButton);

            _removeButton = new FlatButton("Remove", Color.FromArgb(35, 40, 50),
                Color.FromArgb(43, 49, 61), Color.FromArgb(30, 35, 44), Danger,
                Color.FromArgb(52, 58, 72));
            _removeButton.Location = new Point(550, 500);
            _removeButton.Size = new Size(144, 40);
            _removeButton.Click += delegate
            {
                if (MessageBox.Show(this,
                    "Remove the profile and the shortcut? UEVR stays on the PC.",
                    "The Last Caretaker VR", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                {
                    return;
                }
                RunAsync("Remove", delegate { return _core.Uninstall(); }, "Removed.");
            };
            Controls.Add(_removeButton);

            Label footer = new Label();
            footer.Text = "Put on the headset first. The setup starts SteamVR when it is needed.";
            footer.AutoSize = true;
            footer.Location = new Point(26, 554);
            footer.ForeColor = Color.FromArgb(110, 119, 134);
            footer.Font = new Font("Segoe UI", 8f);
            Controls.Add(footer);

            Load += delegate
            {
                _core.StatusText();
                _gameBox.Text = _core.GameDir ?? "";
                _runtimeSelector.SelectedIndex = IndexOfRuntime(_core.RuntimeChoice);
                _loading = false;
                RefreshStatus();
                AppendLog("Ready. 'Start VR mode' installs missing parts itself.");
            };

            Shown += delegate
            {
                ActiveControl = _installButton;
                _gameBox.Select(0, 0);
                SendMessage(_gameBox.Handle, 0x00B1, IntPtr.Zero, IntPtr.Zero); // EM_SETSEL
                SendMessage(_gameBox.Handle, 0x00B7, IntPtr.Zero, IntPtr.Zero); // EM_SCROLLCARET
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int dark = 1;
                if (DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(Handle, 19, ref dark, sizeof(int));
                }
            }
            catch { }
        }

        private static Label SectionLabel(string text, int x, int y)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.Location = new Point(x, y);
            label.ForeColor = TextDim;
            label.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            return label;
        }

        private static int IndexOfRuntime(string value)
        {
            if (value == "openvr") { return 1; }
            if (value == "openxr") { return 2; }
            return 0;
        }

        private static string RuntimeValue(int index)
        {
            if (index == 1) { return "openvr"; }
            if (index == 2) { return "openxr"; }
            return "auto";
        }

        private void RuntimeChanged(object sender, EventArgs e)
        {
            if (_loading) { return; }
            _core.RuntimeChoice = RuntimeValue(_runtimeSelector.SelectedIndex);
            RefreshStatus();
        }

        private void BrowseClick(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = @"Select Voyage\Voyage\Binaries\Win64";
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _core.GameDir = dialog.SelectedPath;
                    if (_core.GameDir == null)
                    {
                        MessageBox.Show(this, "No Voyage-Win64-Shipping.exe found in this folder.",
                            "The Last Caretaker VR", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    _gameBox.Text = _core.GameDir;
                    RefreshStatus();
                }
            }
        }

        private void AppendLog(string line)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(AppendLog), line);
                return;
            }
            _logBox.AppendText(line + Environment.NewLine);
        }

        private void RefreshStatus()
        {
            string text = _core.StatusText();
            bool runtimeOk = true;
            try { _core.PlanRuntime(); }
            catch { runtimeOk = false; }

            bool ready = _core.IsInstalled() && runtimeOk;
            _statusLabel.ForeColor = ready ? Green : Accent;
            _statusLabel.Text = (ready ? "●  Ready  ·  " : "●  Setup needed  ·  ") +
                text.Replace("\r\n", "  ·  ");

            try
            {
                _detectedLabel.Text = "Detected: " + _core.PlanRuntime().Name;
                _detectedLabel.ForeColor = Green;
            }
            catch
            {
                _detectedLabel.Text = "No VR runtime found";
                _detectedLabel.ForeColor = Accent;
            }
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
            _installButton.Enabled = !busy;
            _playButton.Enabled = !busy;
            _folderButton.Enabled = !busy;
            _removeButton.Enabled = !busy;
        }

        private void RunAsync(string title, Func<bool> work, string doneText)
        {
            if (_busy) { return; }
            SetBusy(true);

            Thread thread = new Thread(delegate()
            {
                bool ok = false;
                string error = null;
                try { ok = work(); }
                catch (Exception ex) { error = ex.Message; }

                BeginInvoke(new Action(delegate()
                {
                    SetBusy(false);
                    RefreshStatus();
                    string text = error != null ? ("Error: " + error)
                        : (ok ? doneText : "Not complete. See the activity log below.");
                    MessageBox.Show(this, text, title, MessageBoxButtons.OK,
                        error == null ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                }));
            });
            thread.IsBackground = true;
            thread.Start();
        }
    }

    // A dark card with rounded corners and a thin border.
    internal sealed class CardPanel : Panel
    {
        public CardPanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = MainForm.Card;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            using (GraphicsPath path = RoundRect(new Rectangle(0, 0, Width, Height), 10))
            {
                Region = new Region(path);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = RoundRect(rect, 10))
            {
                using (SolidBrush fill = new SolidBrush(MainForm.Card)) { e.Graphics.FillPath(fill, path); }
                using (Pen pen = new Pen(MainForm.CardBorder)) { e.Graphics.DrawPath(pen, path); }
            }
        }

        internal static GraphicsPath RoundRect(Rectangle rect, int radius)
        {
            int size = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(rect.X, rect.Y, size, size, 180, 90);
            path.AddArc(rect.Right - size, rect.Y, size, size, 270, 90);
            path.AddArc(rect.Right - size, rect.Bottom - size, size, size, 0, 90);
            path.AddArc(rect.X, rect.Bottom - size, size, size, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    // A rounded input frame for a borderless text box.
    internal sealed class FieldPanel : Panel
    {
        public FieldPanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = MainForm.Field;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            using (GraphicsPath path = CardPanel.RoundRect(new Rectangle(0, 0, Width, Height), 8))
            {
                Region = new Region(path);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = CardPanel.RoundRect(rect, 8))
            {
                using (SolidBrush fill = new SolidBrush(MainForm.Field)) { e.Graphics.FillPath(fill, path); }
                using (Pen pen = new Pen(MainForm.CardBorder)) { e.Graphics.DrawPath(pen, path); }
            }
        }
    }

    // A flat button with rounded corners and a hover state.
    internal sealed class FlatButton : Button
    {
        private readonly Color _normal;
        private readonly Color _hover;
        private readonly Color _down;
        private readonly Color _fore;
        private readonly Color _border;

        public FlatButton(string text, Color normal, Color hover, Color down, Color fore, Color border)
        {
            Text = text;
            _normal = normal;
            _hover = hover;
            _down = down;
            _fore = fore;
            _border = border;

            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = normal;
            ForeColor = fore;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            Cursor = Cursors.Hand;
            TextAlign = ContentAlignment.MiddleCenter;
            TabStop = true;

            MouseEnter += delegate { if (Enabled) { BackColor = _hover; Invalidate(); } };
            MouseLeave += delegate { if (Enabled) { BackColor = _normal; Invalidate(); } };
            MouseDown += delegate { if (Enabled) { BackColor = _down; Invalidate(); } };
            MouseUp += delegate { if (Enabled) { BackColor = _hover; Invalidate(); } };
            Resize += delegate
            {
                using (GraphicsPath path = CardPanel.RoundRect(new Rectangle(0, 0, Width, Height), 9))
                {
                    Region = new Region(path);
                }
            };
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (Enabled)
            {
                BackColor = _normal;
                ForeColor = _fore;
                Cursor = Cursors.Hand;
            }
            else
            {
                BackColor = Color.FromArgb(34, 38, 46);
                ForeColor = Color.FromArgb(108, 116, 129);
                Cursor = Cursors.Default;
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = CardPanel.RoundRect(rect, 9))
            {
                using (SolidBrush fill = new SolidBrush(BackColor)) { e.Graphics.FillPath(fill, path); }
                if (_border.A != 0)
                {
                    using (Pen pen = new Pen(_border)) { e.Graphics.DrawPath(pen, path); }
                }
            }
            TextRenderer.DrawText(e.Graphics, Text, Font, rect, ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis);
        }
    }

    // A drop-down selector with a dark menu.
    internal sealed class SelectControl : Control
    {
        private readonly string[] _items;
        private readonly ContextMenuStrip _menu;
        private readonly Font _boldFont;
        private int _selected;
        private bool _hover;

        public SelectControl(string[] items)
        {
            _items = items;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
            Font = new Font("Segoe UI", 9.5f);
            ForeColor = MainForm.TextMain;
            BackColor = MainForm.Field;
            Cursor = Cursors.Hand;
            TabStop = true;
            Height = 30;

            _menu = new ContextMenuStrip();
            _menu.BackColor = Color.FromArgb(28, 32, 40);
            _menu.ForeColor = MainForm.TextMain;
            _menu.ShowImageMargin = false;
            _menu.Font = Font;
            _menu.Renderer = new ToolStripProfessionalRenderer(new DarkMenuColors());
            _boldFont = new Font(Font, FontStyle.Bold);
            for (int i = 0; i < _items.Length; i++)
            {
                int index = i;
                ToolStripMenuItem item = new ToolStripMenuItem(_items[i]);
                item.Font = Font;
                item.ForeColor = MainForm.TextMain;
                item.BackColor = Color.FromArgb(28, 32, 40);
                item.Padding = new Padding(8, 4, 8, 4);
                item.Click += delegate
                {
                    SelectedIndex = index;
                    if (SelectedIndexChanged != null) { SelectedIndexChanged(this, EventArgs.Empty); }
                };
                _menu.Items.Add(item);
            }
        }

        public event EventHandler SelectedIndexChanged;

        public int SelectedIndex
        {
            get { return _selected; }
            set
            {
                int next = value < 0 ? 0 : (value >= _items.Length ? _items.Length - 1 : value);
                if (next == _selected) { return; }
                _selected = next;
                for (int i = 0; i < _menu.Items.Count; i++)
                {
                    _menu.Items[i].Font = i == _selected ? _boldFont : Font;
                }
                Invalidate();
            }
        }

        public string SelectedText
        {
            get { return _items[_selected]; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = CardPanel.RoundRect(rect, 8))
            {
                using (SolidBrush fill = new SolidBrush(MainForm.Field)) { e.Graphics.FillPath(fill, path); }
                using (Pen pen = new Pen(_hover ? MainForm.Accent : MainForm.CardBorder))
                {
                    e.Graphics.DrawPath(pen, path);
                }
            }

            Rectangle textRect = new Rectangle(12, 0, Width - 42, Height);
            TextRenderer.DrawText(e.Graphics, _items[_selected], Font, textRect, MainForm.TextMain,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            int x = Width - 18;
            int y = Height / 2;
            using (Pen pen = new Pen(MainForm.TextDim, 1.6f))
            {
                e.Graphics.DrawLines(pen, new Point[]
                {
                    new Point(x - 4, y - 2),
                    new Point(x, y + 3),
                    new Point(x + 4, y - 2)
                });
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            ShowMenu();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space || e.KeyCode == Keys.Down)
            {
                e.Handled = true;
                ShowMenu();
            }
        }

        private void ShowMenu()
        {
            for (int i = 0; i < _menu.Items.Count; i++)
            {
                _menu.Items[i].Font = i == _selected ? _boldFont : Font;
            }
            _menu.Show(this, new Point(0, Height + 4));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _menu.Dispose();
                _boldFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class DarkMenuColors : ProfessionalColorTable
    {
        private static readonly Color MenuBg = Color.FromArgb(28, 32, 40);
        private static readonly Color MenuHover = Color.FromArgb(45, 51, 63);

        public override Color ToolStripDropDownBackground { get { return MenuBg; } }
        public override Color ImageMarginGradientBegin { get { return MenuBg; } }
        public override Color ImageMarginGradientMiddle { get { return MenuBg; } }
        public override Color ImageMarginGradientEnd { get { return MenuBg; } }
        public override Color MenuBorder { get { return MainForm.CardBorder; } }
        public override Color MenuItemBorder { get { return MainForm.CardBorder; } }
        public override Color MenuItemSelected { get { return MenuHover; } }
        public override Color MenuItemSelectedGradientBegin { get { return MenuHover; } }
        public override Color MenuItemSelectedGradientEnd { get { return MenuHover; } }
        public override Color MenuItemPressedGradientBegin { get { return MenuHover; } }
        public override Color MenuItemPressedGradientEnd { get { return MenuHover; } }
        public override Color SeparatorDark { get { return MainForm.CardBorder; } }
        public override Color SeparatorLight { get { return MenuBg; } }
    }
}
