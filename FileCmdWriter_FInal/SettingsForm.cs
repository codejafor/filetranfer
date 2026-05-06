using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace FileCmdWriter
{
    public class SettingsForm : Form
    {
        private readonly AppSettings _settings;

        // ── Controls ─────────────────────────────────────────────────────────
        private Label      lblDlxTitle;
        private Label      lblDlxHint;
        private ListBox    lstDrives;
        private TextBox    txtNewDrive;
        private Button     btnAddDrive;
        private Button     btnRemoveDrive;
        private Label      lblDataTitle;
        private Label      lblDataHint;
        private TextBox    txtDataDir;
        private Button     btnBrowseData;
        private Panel      pnlDivider;
        // ── Reference INI paths ───────────────────────────────────────────────
        private Label      lblRefTitle;
        private Label      lblRefHint;
        private Label      lblRefUS;
        private TextBox    txtRefUS;
        private Button     btnBrowseUS;
        private Label      lblRefEUR;
        private TextBox    txtRefEUR;
        private Button     btnBrowseEUR;
        private Label      lblRefASIA;
        private TextBox    txtRefASIA;
        private Button     btnBrowseASIA;
        private Label      lblRefMaster;
        private TextBox    txtRefMaster;
        private Button     btnBrowseMaster;
        private Panel      pnlDivider2;
        private Button     btnSave;
        private Button     btnCancel;

        public SettingsForm(AppSettings settings)
        {
            _settings = settings;
            Build();
            LoadValues();
        }

        // ────────────────────────────────────────────────────────────────────
        //  UI
        // ────────────────────────────────────────────────────────────────────
        private void Build()
        {
            Text            = "Settings";
            Size            = new Size(520, 720);
            MinimumSize     = new Size(480, 680);
            StartPosition   = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox     = false;
            MinimizeBox     = false;
            BackColor       = Color.FromArgb(245, 247, 250);
            Font            = new Font("Segoe UI", 9.5f);

            const int L = 20;
            const int W = 460;

            // ── DLX Drives section ─────────────────────────────────────────
            lblDlxTitle = new Label { Text = "Account Lookup Locations  (DLX Drives)",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold), ForeColor = Color.FromArgb(30, 60, 114),
                AutoSize = true, Location = new Point(L, 18) };

            lblDlxHint = new Label { Text = "These drives are searched for account number directories (e.g. C:\\DLX\\HAV12345).",
                Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(100, 110, 130),
                AutoSize = false, Size = new Size(W, 32), Location = new Point(L, 40) };

            lstDrives = new ListBox { Font = new Font("Consolas", 9.5f), BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle, Location = new Point(L, 76),
                Size = new Size(W - 110, 90), SelectionMode = SelectionMode.One };

            btnRemoveDrive = MakeBtn("Remove", Color.FromArgb(190, 50, 50), new Point(L + W - 105, 76), new Size(95, 28));
            btnRemoveDrive.Click += BtnRemoveDrive_Click;

            txtNewDrive = new TextBox { Font = new Font("Consolas", 9.5f), BorderStyle = BorderStyle.FixedSingle,
                PlaceholderText = @"e.g. E:\DLX", Location = new Point(L, 174), Size = new Size(W - 110, 26) };
            txtNewDrive.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) AddDrive(); };

            btnAddDrive = MakeBtn("+ Add", Color.FromArgb(30, 100, 200), new Point(L + W - 105, 174), new Size(95, 26));
            btnAddDrive.Click += (s, e) => AddDrive();

            pnlDivider = Divider(L, 212, W);

            // ── DATA Directory section ─────────────────────────────────────
            lblDataTitle = new Label { Text = "DATA Directory",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold), ForeColor = Color.FromArgb(30, 60, 114),
                AutoSize = true, Location = new Point(L, 224) };

            lblDataHint = new Label { Text = "PUT entries without a file extension will search this directory for matching .DAT and .IDX files.",
                Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(100, 110, 130),
                AutoSize = false, Size = new Size(W, 32), Location = new Point(L, 246) };

            txtDataDir = new TextBox { Font = new Font("Consolas", 9.5f), BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(L, 282), Size = new Size(W - 110, 26) };

            btnBrowseData = MakeBtn("Browse…", Color.FromArgb(80, 90, 110), new Point(L + W - 105, 282), new Size(95, 26));
            btnBrowseData.Click += (s, e) => BrowseFolder(txtDataDir);

            pnlDivider2 = Divider(L, 320, W);

            // ── Reference INI paths ────────────────────────────────────────
            lblRefTitle = new Label { Text = "Regional Reference INI Files",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold), ForeColor = Color.FromArgb(30, 60, 114),
                AutoSize = true, Location = new Point(L, 332) };

            lblRefHint = new Label {
                Text = "Used by the INI Editor tab to find correct placement when adding new databases.",
                Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(100, 110, 130),
                AutoSize = false, Size = new Size(W, 22), Location = new Point(L, 354) };

            (lblRefUS,     txtRefUS,     btnBrowseUS)     = RefRow("DLXUS",   new Point(L, 382));
            (lblRefEUR,    txtRefEUR,    btnBrowseEUR)    = RefRow("DLXEUR",  new Point(L, 416));
            (lblRefASIA,   txtRefASIA,   btnBrowseASIA)   = RefRow("DLXASIA", new Point(L, 450));
            (lblRefMaster, txtRefMaster, btnBrowseMaster) = RefRow("MASTER",  new Point(L, 484));

            btnBrowseUS    .Click += (s, e) => BrowseIni(txtRefUS);
            btnBrowseEUR   .Click += (s, e) => BrowseIni(txtRefEUR);
            btnBrowseASIA  .Click += (s, e) => BrowseIni(txtRefASIA);
            btnBrowseMaster.Click += (s, e) => BrowseIni(txtRefMaster);

            // ── Save / Cancel ──────────────────────────────────────────────
            btnSave = MakeBtn("Save", Color.FromArgb(20, 140, 80), new Point(L + W - 210, 530), new Size(100, 34));
            btnSave.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btnSave.DialogResult = DialogResult.OK;
            btnSave.Click += BtnSave_Click;

            btnCancel = MakeBtn("Cancel", Color.FromArgb(160, 165, 175), new Point(L + W - 105, 530), new Size(100, 34));
            btnCancel.DialogResult = DialogResult.Cancel;

            AcceptButton = btnSave;
            CancelButton = btnCancel;

            Controls.AddRange(new Control[]
            {
                lblDlxTitle, lblDlxHint, lstDrives, btnRemoveDrive, txtNewDrive, btnAddDrive,
                pnlDivider,
                lblDataTitle, lblDataHint, txtDataDir, btnBrowseData,
                pnlDivider2,
                lblRefTitle, lblRefHint,
                lblRefUS, txtRefUS, btnBrowseUS,
                lblRefEUR, txtRefEUR, btnBrowseEUR,
                lblRefASIA, txtRefASIA, btnBrowseASIA,
                lblRefMaster, txtRefMaster, btnBrowseMaster,
                btnSave, btnCancel
            });
        }

        // ── Helpers ────────────────────────────────────────────────────────
        private static Button MakeBtn(string text, Color color, Point loc, Size size)
        {
            var b = new Button { Text = text, Font = new Font("Segoe UI", 9f),
                BackColor = color, ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
                Location = loc, Size = size, Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private static Panel Divider(int x, int y, int w) =>
            new Panel { BackColor = Color.FromArgb(210, 215, 225), Location = new Point(x, y), Size = new Size(w, 1) };

        private (Label lbl, TextBox txt, Button btn) RefRow(string name, Point loc)
        {
            const int W = 460;
            const int L = 20;
            var lbl = new Label { Text = name + ":", Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(50, 60, 80), AutoSize = false,
                Size = new Size(70, 26), Location = loc, TextAlign = ContentAlignment.MiddleLeft };
            var txt = new TextBox { Font = new Font("Consolas", 8.5f), BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(loc.X + 75, loc.Y), Size = new Size(W - 75 - 110, 26) };
            var btn = MakeBtn("Browse…", Color.FromArgb(80, 90, 110),
                new Point(loc.X + W - 105, loc.Y), new Size(95, 26));
            return (lbl, txt, btn);
        }

        private void BrowseFolder(TextBox target)
        {
            using var dlg = new FolderBrowserDialog { Description = "Select folder",
                UseDescriptionForTitle = true, SelectedPath = target.Text };
            if (dlg.ShowDialog(this) == DialogResult.OK) target.Text = dlg.SelectedPath;
        }

        private void BrowseIni(TextBox target)
        {
            using var dlg = new OpenFileDialog { Title = "Select Reference INI File",
                Filter = "INI Files (*.ini)|*.ini|All Files (*.*)|*.*" };
            if (!string.IsNullOrEmpty(target.Text))
                dlg.InitialDirectory = Path.GetDirectoryName(target.Text) ?? "";
            if (dlg.ShowDialog(this) == DialogResult.OK) target.Text = dlg.FileName;
        }

        private void LoadValues()
        {
            lstDrives.Items.Clear();
            foreach (var d in _settings.DlxDrives)
                lstDrives.Items.Add(d);

            txtDataDir.Text    = _settings.DataDir;
            txtRefUS.Text      = _settings.RefIniUS;
            txtRefEUR.Text     = _settings.RefIniEUR;
            txtRefASIA.Text    = _settings.RefIniASIA;
            txtRefMaster.Text  = _settings.RefIniMaster;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (lstDrives.Items.Count == 0)
            {
                MessageBox.Show("Please add at least one DLX drive location.",
                    "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.None; return;
            }
            if (string.IsNullOrWhiteSpace(txtDataDir.Text))
            {
                MessageBox.Show("Please enter a DATA directory path.",
                    "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.None; return;
            }

            _settings.DlxDrives.Clear();
            foreach (var item in lstDrives.Items)
                _settings.DlxDrives.Add(item.ToString()!);

            _settings.DataDir      = txtDataDir.Text.Trim();
            _settings.RefIniUS     = txtRefUS.Text.Trim();
            _settings.RefIniEUR    = txtRefEUR.Text.Trim();
            _settings.RefIniASIA   = txtRefASIA.Text.Trim();
            _settings.RefIniMaster = txtRefMaster.Text.Trim();
            _settings.Save();
        }

        private void AddDrive()
        {
            string val = txtNewDrive.Text.Trim().TrimEnd('\\');
            if (string.IsNullOrEmpty(val)) return;
            foreach (var item in lstDrives.Items)
                if (string.Equals(item.ToString(), val, StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show("That location is already in the list.",
                        "Duplicate", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            lstDrives.Items.Add(val);
            txtNewDrive.Clear();
            txtNewDrive.Focus();
        }

        private void BtnRemoveDrive_Click(object sender, EventArgs e)
        {
            if (lstDrives.SelectedIndex >= 0)
                lstDrives.Items.RemoveAt(lstDrives.SelectedIndex);
        }
    }
}
