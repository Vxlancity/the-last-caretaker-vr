// The Last Caretaker VR - installer window with the VR mode entry.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace TLCVR
{
    internal sealed class MainForm : Form
    {
        private readonly Core _core;
        private readonly TextBox _gameBox;
        private readonly Label _statusLabel;
        private readonly TextBox _logBox;
        private readonly ComboBox _runtimeBox;
        private bool _busy;
        private bool _loading;

        public MainForm(Core core)
        {
            _core = core;
            _core.Message += AppendLog;
            _loading = true;

            Text = "The Last Caretaker VR";
            ClientSize = new Size(660, 520);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.FromArgb(24, 26, 30);
            ForeColor = Color.Gainsboro;

            Label title = new Label();
            title.Text = "The Last Caretaker VR";
            title.Font = new Font("Segoe UI", 18f, FontStyle.Bold);
            title.AutoSize = true;
            title.Location = new Point(16, 12);
            title.ForeColor = Color.White;
            Controls.Add(title);

            Label subtitle = new Label();
            subtitle.Text = "VR-Modus ueber UEVR. Erkennt SteamVR und OpenXR.";
            subtitle.AutoSize = true;
            subtitle.Location = new Point(19, 48);
            subtitle.ForeColor = Color.Silver;
            Controls.Add(subtitle);

            Label gameLabel = new Label();
            gameLabel.Text = "Spielordner (Voyage\\Voyage\\Binaries\\Win64)";
            gameLabel.AutoSize = true;
            gameLabel.Location = new Point(16, 80);
            Controls.Add(gameLabel);

            _gameBox = new TextBox();
            _gameBox.Location = new Point(16, 100);
            _gameBox.Size = new Size(520, 24);
            _gameBox.BackColor = Color.FromArgb(34, 37, 43);
            _gameBox.ForeColor = Color.White;
            _gameBox.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(_gameBox);

            Button browse = new Button();
            browse.Text = "Suchen...";
            browse.Location = new Point(546, 99);
            browse.Size = new Size(98, 26);
            browse.Click += BrowseClick;
            Controls.Add(browse);

            Label runtimeLabel = new Label();
            runtimeLabel.Text = "VR-Runtime";
            runtimeLabel.AutoSize = true;
            runtimeLabel.Location = new Point(16, 134);
            Controls.Add(runtimeLabel);

            _runtimeBox = new ComboBox();
            _runtimeBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _runtimeBox.Location = new Point(16, 154);
            _runtimeBox.Size = new Size(260, 24);
            _runtimeBox.FlatStyle = FlatStyle.Flat;
            _runtimeBox.Items.Add("Automatisch (empfohlen)");
            _runtimeBox.Items.Add("SteamVR (OpenVR)");
            _runtimeBox.Items.Add("OpenXR");
            _runtimeBox.SelectedIndexChanged += RuntimeChanged;
            Controls.Add(_runtimeBox);

            _statusLabel = new Label();
            _statusLabel.AutoSize = false;
            _statusLabel.Location = new Point(16, 188);
            _statusLabel.Size = new Size(628, 40);
            _statusLabel.ForeColor = Color.FromArgb(120, 200, 140);
            Controls.Add(_statusLabel);

            _logBox = new TextBox();
            _logBox.Multiline = true;
            _logBox.ReadOnly = true;
            _logBox.ScrollBars = ScrollBars.Vertical;
            _logBox.Location = new Point(16, 234);
            _logBox.Size = new Size(628, 176);
            _logBox.BackColor = Color.FromArgb(16, 18, 21);
            _logBox.ForeColor = Color.LightGray;
            _logBox.BorderStyle = BorderStyle.FixedSingle;
            _logBox.Font = new Font("Consolas", 8.5f);
            Controls.Add(_logBox);

            Button install = MakeButton("Installieren", 16, 424, 130);
            install.Click += delegate
            {
                _core.GameDir = _gameBox.Text;
                RunAsync("Installation", delegate { return _core.Install(); },
                    "Fertig. Profil, UEVR und die Start-Verknuepfung sind bereit.");
            };
            Controls.Add(install);

            Button play = MakeButton("VR-Modus starten", 156, 424, 170);
            play.Click += delegate
            {
                _core.GameDir = _gameBox.Text;
                RunAsync("VR-Modus", delegate { return _core.Launch(false); },
                    "VR laeuft. Insert oeffnet das UEVR-Menue.");
            };
            Controls.Add(play);

            Button folder = MakeButton("UEVR-Ordner", 336, 424, 120);
            folder.Click += delegate
            {
                string path = _core.UevrPath;
                if (string.IsNullOrEmpty(path) || !Directory.Exists(path)) { path = Core.UevrDefaultDir; }
                try { Process.Start("explorer.exe", "\"" + path + "\""); }
                catch { }
            };
            Controls.Add(folder);

            Button uninstall = MakeButton("Entfernen", 466, 424, 110);
            uninstall.Click += delegate
            {
                if (MessageBox.Show(this,
                    "Profil und Verknuepfung entfernen? UEVR bleibt liegen.",
                    "The Last Caretaker VR", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                {
                    return;
                }
                RunAsync("Entfernen", delegate { return _core.Uninstall(); }, "Entfernt.");
            };
            Controls.Add(uninstall);

            Label hint = new Label();
            hint.Text = "Vor dem Start: Brille aufsetzen. SteamVR startet das Setup bei Bedarf selbst.";
            hint.AutoSize = true;
            hint.Location = new Point(16, 470);
            hint.ForeColor = Color.Gray;
            Controls.Add(hint);

            Load += delegate
            {
                if (string.IsNullOrEmpty(_core.GameDir)) { _core.GameDir = _core.AutoDetect(); }
                _gameBox.Text = _core.GameDir ?? "";
                _runtimeBox.SelectedIndex = IndexOfRuntime(_core.RuntimeChoice);
                _loading = false;
                RefreshStatus();
                AppendLog("Bereit. 'VR-Modus starten' installiert fehlende Teile selbst.");
            };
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
            _core.RuntimeChoice = RuntimeValue(_runtimeBox.SelectedIndex);
            RefreshStatus();
        }

        private Button MakeButton(string text, int x, int y, int width)
        {
            Button button = new Button();
            button.Text = text;
            button.Location = new Point(x, y);
            button.Size = new Size(width, 30);
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = Color.FromArgb(46, 52, 62);
            button.ForeColor = Color.White;
            button.FlatAppearance.BorderColor = Color.FromArgb(70, 80, 96);
            return button;
        }

        private void BrowseClick(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Waehle Voyage\\Voyage\\Binaries\\Win64";
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _core.GameDir = dialog.SelectedPath;
                    if (_core.GameDir == null)
                    {
                        MessageBox.Show(this, "In diesem Ordner liegt keine Voyage-Win64-Shipping.exe.",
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
            _statusLabel.Text = _core.StatusText();
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
            foreach (Control control in Controls)
            {
                Button button = control as Button;
                if (button != null) { button.Enabled = !busy; }
            }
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
                    string text = error != null ? ("Fehler: " + error)
                        : (ok ? doneText : "Nicht abgeschlossen. Siehe Protokoll unten.");
                    MessageBox.Show(this, text, title, MessageBoxButtons.OK,
                        error == null ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                }));
            });
            thread.IsBackground = true;
            thread.Start();
        }
    }
}
