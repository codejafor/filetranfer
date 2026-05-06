using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace FileCmdWriter
{
    public class MainForm : Form
    {
        // ── Controls ────────────────────────────────────────────────────────
        private Label    lblTitle;
        private Button   btnSettings;
        private Label    lblAcctNum;
        private TextBox  txtAcctNum;
        private Button   btnLookup;
        private Panel    pnlListings;
        private Label    lblContent;
        private Button   btnAddPut;
        private Button   btnAddGet;
        private Button   btnInsDlxIni;
        private Button   btnInsUpdateIni;
        private Button   btnInsDlxupLog;
        private Button   btnInsDlxsrviLog;
        private TextBox  txtContent;
        private Button   btnWrite;
        private Button   btnClear;
        private Button   btnDeleteLogs;
        private Button   btnFmCleanup;
        private Button   btnBackup;
        private Label    lblStatus;
        private ListBox  lstStatus;
        // ── Tabs ──────────────────────────────────────────────────────────────
        private TabControl   tabMain;
        private TabPage      tabCopyJob;
        private IniEditorTab tabIniEditor;
        // ── Account Queue ─────────────────────────────────────────────────────
        private Panel    pnlQueue;
        private Label    lblQueue;
        private ListBox  lstQueue;
        private Button   btnAddToQueue;
        private Button   btnRemoveFromQueue;
        private Button   btnClearQueue;
        private CheckBox chkRunOnAll;

        // ── State ────────────────────────────────────────────────────────────
        private AppSettings _settings;

        // Each entry: header label + TreeView for one drive
        private readonly List<(Label Lbl, TreeView Tv)> _driveViews = new();

        // Track the last successfully looked-up account number
        private string _currentAcct = string.Empty;

        // Dummy child node tag used for lazy-load placeholder
        private const string LazyTag = "__lazy__";

        // ── Constants ────────────────────────────────────────────────────────
        private const string FileName     = "filecmds.lst";
        private const string FmFolder     = "FM";
        private static readonly Regex AcctRegex =
            new Regex(@"^[A-Za-z]{3}\d{5}$");
        private static readonly Regex PutNoExtRegex =
            new Regex(@"^PUT\s+([^\s.]+)\s*$", RegexOptions.IgnoreCase);
        private static readonly Regex PutIniRegex =
            new Regex(@"^PUT\s+([^\s]+\.INI)\s*$", RegexOptions.IgnoreCase);
        private static readonly Regex GetIniRegex =
            new Regex(@"^GET\s+([^\s]+\.INI)\s*$", RegexOptions.IgnoreCase);

        // ────────────────────────────────────────────────────────────────────
        public MainForm()
        {
            _settings = AppSettings.Load();
            InitializeComponents();
        }

        // ────────────────────────────────────────────────────────────────────
        //  UI BUILD
        // ────────────────────────────────────────────────────────────────────
        private void InitializeComponents()
        {
            Text          = "Haver File Manager (HFM) Assistant";
            StartPosition = FormStartPosition.CenterScreen;
            Font          = new Font("Segoe UI", 9.5f);
            BackColor     = Color.FromArgb(245, 247, 250);

            const int L = 20;
            const int W = 820;
            const int QW = 180;   // queue panel width
            const int ML = QW + 28; // main content left margin

            // ── Queue panel ────────────────────────────────────────────────
            const int QP = 8;   // inner padding inside queue panel

            lblQueue = new Label
            {
                Text      = "Account Queue",
                Font      = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 60, 114),
                AutoSize  = true,
                Location  = new Point(QP, QP)
            };

            lstQueue = new ListBox
            {
                Font          = new Font("Consolas", 9.5f),
                BackColor     = Color.White,
                BorderStyle   = BorderStyle.FixedSingle,
                Location      = new Point(QP, QP + 22),
                Size          = new Size(QW - QP * 2, 180),
                SelectionMode = SelectionMode.One
            };
            lstQueue.SelectedIndexChanged += LstQueue_SelectedIndexChanged;

            btnAddToQueue = new Button
            {
                Text      = "+ Add to Queue",
                Font      = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                BackColor = Color.FromArgb(30, 100, 200),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size      = new Size(QW - QP * 2, 26),
                Location  = new Point(QP, QP + 22 + 184),
                Cursor    = Cursors.Hand
            };
            btnAddToQueue.FlatAppearance.BorderSize = 0;
            btnAddToQueue.Click      += BtnAddToQueue_Click;
            btnAddToQueue.MouseEnter += (s, e) => btnAddToQueue.BackColor = Color.FromArgb(20, 75, 160);
            btnAddToQueue.MouseLeave += (s, e) => btnAddToQueue.BackColor = Color.FromArgb(30, 100, 200);

            int halfBtnW = (QW - QP * 2 - 4) / 2;

            btnRemoveFromQueue = new Button
            {
                Text      = "Remove",
                Font      = new Font("Segoe UI", 8.8f),
                BackColor = Color.FromArgb(190, 50, 50),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size      = new Size(halfBtnW, 24),
                Location  = new Point(QP, QP + 22 + 184 + 30),
                Cursor    = Cursors.Hand
            };
            btnRemoveFromQueue.FlatAppearance.BorderSize = 0;
            btnRemoveFromQueue.Click += (s, e) =>
            {
                if (lstQueue.SelectedIndex >= 0)
                    lstQueue.Items.RemoveAt(lstQueue.SelectedIndex);
            };

            btnClearQueue = new Button
            {
                Text      = "Clear All",
                Font      = new Font("Segoe UI", 8.8f),
                BackColor = Color.FromArgb(130, 60, 60),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size      = new Size(halfBtnW, 24),
                Location  = new Point(QP + halfBtnW + 4, QP + 22 + 184 + 30),
                Cursor    = Cursors.Hand
            };
            btnClearQueue.FlatAppearance.BorderSize = 0;
            btnClearQueue.Click += (s, e) => lstQueue.Items.Clear();

            chkRunOnAll = new CheckBox
            {
                Text      = "Run on ALL accounts",
                Font      = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(140, 60, 20),
                AutoSize  = true,
                Location  = new Point(QP, QP + 22 + 184 + 30 + 30)
            };

            int panelH = QP + 22 + 184 + 30 + 30 + 26 + QP;

            pnlQueue = new Panel
            {
                BackColor   = Color.FromArgb(235, 240, 250),
                BorderStyle = BorderStyle.FixedSingle,
                Location    = new Point(L, 50),
                Size        = new Size(QW, panelH),
                Padding     = new Padding(0)
            };

            // Add queue controls INTO the panel (relative coordinates)
            pnlQueue.Controls.AddRange(new Control[]
            {
                lblQueue, lstQueue, btnAddToQueue,
                btnRemoveFromQueue, btnClearQueue, chkRunOnAll
            });

            // ── Title + Settings ───────────────────────────────────────────
            lblTitle = new Label
            {
                Text      = "Haver File Manager (HFM) Assistant",
                Font      = new Font("Segoe UI", 15f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 60, 114),
                AutoSize  = true,
                Location  = new Point(ML, 18)
            };

            btnSettings = new Button
            {
                Text      = "⚙  Settings",
                Font      = new Font("Segoe UI", 9f, FontStyle.Bold),
                BackColor = Color.FromArgb(80, 90, 110),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size      = new Size(105, 28),
                Location  = new Point(ML + W - 105, 20),
                Cursor    = Cursors.Hand
            };
            btnSettings.FlatAppearance.BorderSize = 0;
            btnSettings.Click      += BtnSettings_Click;
            btnSettings.MouseEnter += (s, e) => btnSettings.BackColor = Color.FromArgb(50, 60, 80);
            btnSettings.MouseLeave += (s, e) => btnSettings.BackColor = Color.FromArgb(80, 90, 110);

            // ── Account number row ─────────────────────────────────────────
            lblAcctNum = new Label
            {
                Text      = "Account Number:",
                Font      = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(50, 60, 80),
                AutoSize  = true,
                Location  = new Point(ML, 58)
            };

            txtAcctNum = new TextBox
            {
                Font            = new Font("Consolas", 10.5f),
                CharacterCasing = CharacterCasing.Upper,
                MaxLength       = 8,
                Size            = new Size(130, 28),
                Location        = new Point(ML, 78),
                BorderStyle     = BorderStyle.FixedSingle,
                PlaceholderText = "e.g. HAV12345"
            };
            txtAcctNum.KeyDown += TxtAcctNum_KeyDown;

            btnLookup = new Button
            {
                Text      = "Look Up",
                Font      = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                BackColor = Color.FromArgb(30, 100, 200),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size      = new Size(90, 28),
                Location  = new Point(ML + 138, 78),
                Cursor    = Cursors.Hand
            };
            btnLookup.FlatAppearance.BorderSize = 0;
            btnLookup.Click      += BtnLookup_Click;
            btnLookup.MouseEnter += (s, e) => btnLookup.BackColor = Color.FromArgb(20, 75, 160);
            btnLookup.MouseLeave += (s, e) => btnLookup.BackColor = Color.FromArgb(30, 100, 200);

            // ── Drive listings panel ───────────────────────────────────────
            pnlListings = new Panel
            {
                Location  = new Point(ML, 116),
                Size      = new Size(W, 10),
                BackColor = Color.Transparent
            };

            // ── Content area ───────────────────────────────────────────────
            lblContent = new Label
            {
                Text      = "File Content (filecmds.lst):",
                Font      = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(50, 60, 80),
                AutoSize  = true
            };

            btnAddPut = MakePrefixButton("+ Add PUT", Color.FromArgb(140, 80, 20));
            btnAddGet = MakePrefixButton("+ Add GET", Color.FromArgb(20, 110, 140));
            btnAddPut.Click += (s, e) => AddPrefix("PUT");
            btnAddGet.Click += (s, e) => AddPrefix("GET");

            // ── Quick-insert buttons ───────────────────────────────────────
            btnInsDlxIni     = MakeInsertButton("DLX.INI");
            btnInsUpdateIni  = MakeInsertButton("UPDATE.INI");
            btnInsDlxupLog   = MakeInsertButton("DLXUP.LOG");
            btnInsDlxsrviLog = MakeInsertButton("DLXSRVI.LOG");

            btnInsDlxIni    .Click += (s, e) => AppendLineToContent("DLX.INI");
            btnInsUpdateIni .Click += (s, e) => AppendLineToContent("UPDATE.INI");
            btnInsDlxupLog  .Click += (s, e) => AppendLineToContent("DLXUP.LOG");
            btnInsDlxsrviLog.Click += (s, e) => AppendLineToContent("DLXSRVI.LOG");

            txtContent = new PasteAwareTextBox
            {
                Multiline     = true,
                ScrollBars    = ScrollBars.Vertical,
                AcceptsReturn = true,
                AcceptsTab    = true,
                Font          = new Font("Consolas", 10f),
                BackColor     = Color.White,
                ForeColor     = Color.FromArgb(20, 20, 20),
                BorderStyle   = BorderStyle.FixedSingle,
                Size          = new Size(W, 200)
            };
            ((PasteAwareTextBox)txtContent).Pasting += (s, e) => _isPaste = true;
            txtContent.TextChanged += TxtContent_TextChanged;

            btnWrite = new Button
            {
                Text      = "✔  Write Files",
                Font      = new Font("Segoe UI", 10f, FontStyle.Bold),
                BackColor = Color.FromArgb(20, 140, 80),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size      = new Size(160, 38),
                Cursor    = Cursors.Hand
            };
            btnWrite.FlatAppearance.BorderSize = 0;
            btnWrite.Click      += BtnWrite_Click;
            btnWrite.MouseEnter += (s, e) => btnWrite.BackColor = Color.FromArgb(14, 105, 58);
            btnWrite.MouseLeave += (s, e) => btnWrite.BackColor = Color.FromArgb(20, 140, 80);

            btnClear = new Button
            {
                Text      = "🗑  Clear",
                Font      = new Font("Segoe UI", 10f, FontStyle.Bold),
                BackColor = Color.FromArgb(175, 50, 50),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size      = new Size(110, 38),
                Cursor    = Cursors.Hand
            };
            btnClear.FlatAppearance.BorderSize = 0;
            btnClear.Click      += (s, e) => { txtContent.Clear(); txtContent.Focus(); };
            btnClear.MouseEnter += (s, e) => btnClear.BackColor = Color.FromArgb(130, 30, 30);
            btnClear.MouseLeave += (s, e) => btnClear.BackColor = Color.FromArgb(175, 50, 50);

            btnDeleteLogs = new Button
            {
                Text      = "🗑  Delete .LOG",
                Font      = new Font("Segoe UI", 10f, FontStyle.Bold),
                BackColor = Color.FromArgb(140, 90, 20),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size      = new Size(145, 38),
                Cursor    = Cursors.Hand
            };
            btnDeleteLogs.FlatAppearance.BorderSize = 0;
            btnDeleteLogs.Click      += BtnDeleteLogs_Click;
            btnDeleteLogs.MouseEnter += (s, e) => btnDeleteLogs.BackColor = Color.FromArgb(100, 60, 10);
            btnDeleteLogs.MouseLeave += (s, e) => btnDeleteLogs.BackColor = Color.FromArgb(140, 90, 20);

            btnFmCleanup = new Button
            {
                Text      = "⚠  Delete DB Files",
                Font      = new Font("Segoe UI", 10f, FontStyle.Bold),
                BackColor = Color.FromArgb(100, 30, 130),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size      = new Size(145, 38),
                Cursor    = Cursors.Hand
            };
            btnFmCleanup.FlatAppearance.BorderSize = 0;
            btnFmCleanup.Click      += BtnFmCleanup_Click;
            btnFmCleanup.MouseEnter += (s, e) => btnFmCleanup.BackColor = Color.FromArgb(70, 15, 95);
            btnFmCleanup.MouseLeave += (s, e) => btnFmCleanup.BackColor = Color.FromArgb(100, 30, 130);

            btnBackup = new Button
            {
                Text      = "💾  Backup FM",
                Font      = new Font("Segoe UI", 10f, FontStyle.Bold),
                BackColor = Color.FromArgb(20, 100, 120),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size      = new Size(145, 38),
                Cursor    = Cursors.Hand
            };
            btnBackup.FlatAppearance.BorderSize = 0;
            btnBackup.Click      += BtnBackup_Click;
            btnBackup.MouseEnter += (s, e) => btnBackup.BackColor = Color.FromArgb(10, 70, 88);
            btnBackup.MouseLeave += (s, e) => btnBackup.BackColor = Color.FromArgb(20, 100, 120);

            lblStatus = new Label
            {
                Text      = "Status:",
                Font      = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(80, 90, 110),
                AutoSize  = true
            };

            lstStatus = new ListBox
            {
                Font                = new Font("Consolas", 9f),
                BackColor           = Color.FromArgb(238, 242, 248),
                ForeColor           = Color.FromArgb(20, 20, 20),
                BorderStyle         = BorderStyle.FixedSingle,
                Size                = new Size(W, 70),
                SelectionMode       = SelectionMode.None,
                HorizontalScrollbar = true,
                ScrollAlwaysVisible = true
            };

            // ── Tab wrapping ───────────────────────────────────────────────
            tabCopyJob = new TabPage
            {
                Text = "Copy Job", BackColor = Color.FromArgb(245, 247, 250), Padding = new Padding(0)
            };
            tabCopyJob.Controls.AddRange(new Control[]
            {
                pnlQueue,
                lblTitle, btnSettings,
                lblAcctNum, txtAcctNum, btnLookup,
                pnlListings,
                lblContent, btnAddPut, btnAddGet,
                btnInsDlxIni, btnInsUpdateIni, btnInsDlxupLog, btnInsDlxsrviLog,
                txtContent,
                btnWrite, btnClear, btnDeleteLogs, btnFmCleanup, btnBackup,
                lblStatus, lstStatus
            });

            tabIniEditor = new IniEditorTab(_settings);

            tabMain = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.5f),
                Padding = new Point(14, 5)
            };
            tabMain.TabPages.Add(tabCopyJob);
            tabMain.TabPages.Add(tabIniEditor);

            Controls.Add(tabMain);

            RebuildDrivePanel();
        }

        // ────────────────────────────────────────────────────────────────────
        //  Rebuild drive panels (called on start-up and after Settings save)
        // ────────────────────────────────────────────────────────────────────
        private void RebuildDrivePanel()
        {
            const int L       = 20;
            const int W       = 820;
            const int QW      = 180;
            const int ML      = QW + 28;   // left margin after queue panel
            const int TreeH   = 200;
            const int LabelH  = 20;
            const int BtnH    = 30;
            const int BtnGap  = 6;
            const int Gap     = 12;

            pnlListings.Controls.Clear();
            _driveViews.Clear();

            int driveCount = Math.Max(_settings.DlxDrives.Count, 1);
            int colW       = (W - (Gap * (driveCount - 1))) / driveCount;

            for (int i = 0; i < _settings.DlxDrives.Count; i++)
            {
                string drive      = _settings.DlxDrives[i];
                string driveCopy  = drive;   // capture for closure
                int    x          = i * (colW + Gap);

                var lbl = new Label
                {
                    Text      = $@"Contents of {drive}\<account>\",
                    Font      = new Font("Segoe UI", 9f, FontStyle.Bold),
                    ForeColor = Color.FromArgb(50, 60, 80),
                    AutoSize  = true,
                    Location  = new Point(x, 0)
                };

                var tv = MakeTreeView(new Point(x, LabelH), new Size(colW, TreeH));

                // ── Open Folder button ─────────────────────────────────────
                var btnOpen = new Button
                {
                    Text      = $"📂  Open {drive} Folder",
                    Font      = new Font("Segoe UI", 8.8f),
                    BackColor = Color.FromArgb(55, 100, 170),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Size      = new Size(colW, BtnH),
                    Location  = new Point(x, LabelH + TreeH + BtnGap),
                    Cursor    = Cursors.Hand
                };
                btnOpen.FlatAppearance.BorderSize = 0;
                btnOpen.MouseEnter += (s, e) => btnOpen.BackColor = Color.FromArgb(35, 75, 140);
                btnOpen.MouseLeave += (s, e) => btnOpen.BackColor = Color.FromArgb(55, 100, 170);
                btnOpen.Click += (s, e) =>
                {
                    if (string.IsNullOrEmpty(_currentAcct))
                    {
                        MessageBox.Show("Please look up an account number first.",
                            "No Account", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    string fmPath = Path.Combine(driveCopy, _currentAcct, FmFolder);
                    string fallback = Path.Combine(driveCopy, _currentAcct);
                    string openPath = Directory.Exists(fmPath) ? fmPath : fallback;
                    if (!Directory.Exists(openPath))
                    {
                        MessageBox.Show($"The folder does not exist yet:\n{openPath}",
                            "Folder Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    System.Diagnostics.Process.Start("explorer.exe", openPath);
                };

                pnlListings.Controls.Add(lbl);
                pnlListings.Controls.Add(tv);
                pnlListings.Controls.Add(btnOpen);
                _driveViews.Add((lbl, tv));
            }

            pnlListings.Size = new Size(W, LabelH + TreeH + BtnGap + BtnH);

            // Reposition controls below panel
            int contentTop = pnlListings.Bottom + 18;

            lblContent.Location = new Point(ML, contentTop);
            btnAddGet.Location  = new Point(ML + W - 220, contentTop - 2);
            btnAddPut.Location  = new Point(ML + W - 110, contentTop - 2);

            // Quick-insert buttons row (below label, above text box)
            int qiTop = contentTop + 24;
            const int qiBtnW = 118;
            const int qiGap  = 8;
            btnInsDlxIni    .Location = new Point(ML,                          qiTop);
            btnInsUpdateIni .Location = new Point(ML + (qiBtnW + qiGap),       qiTop);
            btnInsDlxupLog  .Location = new Point(ML + (qiBtnW + qiGap) * 2,   qiTop);
            btnInsDlxsrviLog.Location = new Point(ML + (qiBtnW + qiGap) * 3,   qiTop);

            txtContent.Location = new Point(ML, qiTop + 32);
            txtContent.Size     = new Size(W, txtContent.Height);

            int btnTop = qiTop + 32 + 200 + 14;
            btnWrite.Location      = new Point(ML, btnTop);
            btnClear.Location      = new Point(ML + 170, btnTop);
            btnDeleteLogs.Location = new Point(ML + 170 + 120, btnTop);
            btnFmCleanup.Location  = new Point(ML + 170 + 120 + 155, btnTop);
            btnBackup.Location     = new Point(ML + 170 + 120 + 155 + 155, btnTop);

            int statusLeft = L;
            int statusTop  = pnlQueue.Bottom + 12;
            int statusW    = QW;
            int statusH    = (btnTop - statusTop - 8);

            lblStatus.Location = new Point(statusLeft, statusTop);
            lstStatus.Location = new Point(statusLeft, statusTop + 20);
            lstStatus.Size     = new Size(statusW, Math.Max(statusH - 20, 60));

            int formBottom = btnTop + 38 + 40;
            ClientSize = new Size(ML + W + L, formBottom);
        }

        // ────────────────────────────────────────────────────────────────────
        //  Create a styled TreeView with lazy folder expansion
        // ────────────────────────────────────────────────────────────────────
        private TreeView MakeTreeView(Point location, Size size)
        {
            var tv = new TreeView
            {
                Font        = new Font("Consolas", 8.8f),
                BackColor   = Color.FromArgb(238, 242, 248),
                BorderStyle = BorderStyle.FixedSingle,
                Location    = location,
                Size        = size,
                ShowLines   = true,
                ShowPlusMinus = true,
                ShowRootLines = true,
                HideSelection = false,
                Scrollable  = true
            };

            // Double-click to open files in default application
            tv.NodeMouseDoubleClick += (s, e) =>
            {
                if (e.Node?.Tag is string tagPath && File.Exists(tagPath))
                {
                    try
                    {
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                        {
                            FileName        = tagPath,
                            UseShellExecute = true
                        });
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Could not open file:\n{ex.Message}", "Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            };

            // Lazy-load children when a folder node is expanded
            tv.BeforeExpand += Tv_BeforeExpand;

            return tv;
        }

        // ────────────────────────────────────────────────────────────────────
        //  Lazy-load: when user expands a folder node, populate its children
        // ────────────────────────────────────────────────────────────────────
        private void Tv_BeforeExpand(object? sender, TreeViewCancelEventArgs e)
        {
            var node = e.Node;
            if (node == null) return;

            // Check if this node still has only the dummy placeholder child
            if (node.Nodes.Count == 1 && node.Nodes[0].Tag as string == LazyTag)
            {
                node.Nodes.Clear();
                string? dirPath = node.Tag as string;
                if (dirPath != null && Directory.Exists(dirPath))
                    PopulateTreeNode(node, dirPath);
            }
        }

        // ────────────────────────────────────────────────────────────────────
        //  Fill a tree node with the immediate contents of a directory.
        //  Folders get a lazy placeholder child so they show the expand arrow.
        // ────────────────────────────────────────────────────────────────────
        private void PopulateTreeNode(TreeNode parent, string dirPath)
        {
            try
            {
                bool anyItems = false;

                // ── Sub-folders, newest first ──────────────────────────────
                var dirs = new DirectoryInfo(dirPath).GetDirectories()
                    .OrderByDescending(d => d.LastWriteTime);

                foreach (var info in dirs)
                {
                    string modified = info.LastWriteTime.ToString("MM-dd-yy  hh:mm tt");
                    var node = new TreeNode($"📁  {info.Name}    [{modified}]")
                    {
                        Tag       = info.FullName,
                        ForeColor = Color.FromArgb(25, 55, 130),
                        NodeFont  = new Font("Consolas", 8.8f, FontStyle.Bold)
                    };

                    bool hasChildren = false;
                    try { hasChildren = Directory.GetFileSystemEntries(info.FullName).Length > 0; } catch { }
                    if (hasChildren)
                        node.Nodes.Add(new TreeNode("…") { Tag = LazyTag });

                    parent.Nodes.Add(node);
                    anyItems = true;
                }

                // ── Files, newest first ────────────────────────────────────
                var files = new DirectoryInfo(dirPath).GetFiles()
                    .OrderByDescending(f => f.LastWriteTime);

                foreach (var info in files)
                {
                    string modified = info.LastWriteTime.ToString("MM-dd-yy  hh:mm tt");
                    var node = new TreeNode($"📄  {info.Name}    [{modified}]")
                    {
                        Tag = info.FullName
                    };
                    parent.Nodes.Add(node);
                    anyItems = true;
                }

                if (!anyItems)
                    parent.Nodes.Add(new TreeNode("(empty folder)")
                    {
                        ForeColor = Color.FromArgb(150, 150, 165)
                    });
            }
            catch (UnauthorizedAccessException)
            {
                parent.Nodes.Add(new TreeNode("(access denied)")
                {
                    ForeColor = Color.FromArgb(180, 60, 60)
                });
            }
        }

        // ────────────────────────────────────────────────────────────────────
        //  Populate a top-level TreeView from an account directory
        // ────────────────────────────────────────────────────────────────────
        private void PopulateTreeView(TreeView tv, string baseDrive, string acct)
        {
            tv.BeginUpdate();
            tv.Nodes.Clear();

            string acctDir = Path.Combine(baseDrive, acct);

            if (!Directory.Exists(acctDir))
            {
                tv.Nodes.Add(new TreeNode("(folder does not exist yet)")
                {
                    ForeColor = Color.FromArgb(150, 150, 165)
                });
                tv.EndUpdate();
                return;
            }

            // Root node represents the account directory itself
            string acctModified = new DirectoryInfo(acctDir).LastWriteTime.ToString("MM-dd-yy  hh:mm tt");
            var root = new TreeNode($"📁  {acct}  [{acctDir}]")
            {
                Tag       = acctDir,
                ForeColor = Color.FromArgb(20, 60, 140),
                NodeFont  = new Font("Consolas", 8.8f, FontStyle.Bold)
            };

            PopulateTreeNode(root, acctDir);
            tv.Nodes.Add(root);
            root.Expand();   // always show first level

            // Auto-expand the FM folder if it exists
            string fmPath = Path.Combine(acctDir, FmFolder);
            foreach (TreeNode child in root.Nodes)
            {
                if (child.Tag is string tag &&
                    string.Equals(tag, fmPath, StringComparison.OrdinalIgnoreCase))
                {
                    // Force lazy-load then expand
                    if (child.Nodes.Count == 1 && child.Nodes[0].Tag as string == LazyTag)
                    {
                        child.Nodes.Clear();
                        PopulateTreeNode(child, fmPath);
                    }
                    child.Expand();
                    break;
                }
            }

            tv.EndUpdate();
        }

        // ────────────────────────────────────────────────────────────────────
        //  HELPER — quick-insert button (filename autofill)
        // ────────────────────────────────────────────────────────────────────
        private static Button MakeInsertButton(string label)
        {
            var btn = new Button
            {
                Text      = label,
                Font      = new Font("Consolas", 8.8f),
                BackColor = Color.FromArgb(60, 70, 95),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size      = new Size(118, 26),
                Cursor    = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.MouseEnter += (s, e) => ((Button)s!).BackColor = Color.FromArgb(35, 45, 70);
            btn.MouseLeave += (s, e) => ((Button)s!).BackColor = Color.FromArgb(60, 70, 95);
            return btn;
        }

        // ────────────────────────────────────────────────────────────────────
        //  Append a new line to the content box (or set it if empty)
        // ────────────────────────────────────────────────────────────────────
        private void AppendLineToContent(string text)
        {
            string full    = txtContent.Text;
            int    caret   = txtContent.SelectionStart;

            // Find the start of the current line
            int lineStart = full.LastIndexOf('\n', Math.Max(caret - 1, 0));
            lineStart = (lineStart < 0) ? 0 : lineStart + 1;

            string currentLine = full.Substring(lineStart, caret - lineStart);
            string trimmed     = currentLine.TrimEnd();

            // If the current line is exactly "PUT" or "GET" (with optional trailing space),
            // insert the filename right after it on the same line.
            bool inlinePut = trimmed.Equals("PUT", StringComparison.OrdinalIgnoreCase) ||
                             trimmed.Equals("PUT ", StringComparison.OrdinalIgnoreCase);
            bool inlineGet = trimmed.Equals("GET", StringComparison.OrdinalIgnoreCase) ||
                             trimmed.Equals("GET ", StringComparison.OrdinalIgnoreCase);

            if (inlinePut || inlineGet)
            {
                // Replace from lineStart to caret with "PUT filename" or "GET filename"
                string prefix    = inlinePut ? "PUT" : "GET";
                string insertion = $"{prefix} {text}";
                string newText   = full.Substring(0, lineStart) + insertion + full.Substring(caret);
                int    newCaret  = lineStart + insertion.Length;

                txtContent.Text            = newText;
                txtContent.SelectionStart  = newCaret;
                txtContent.SelectionLength = 0;
            }
            else
            {
                // Default: start a new line
                if (string.IsNullOrEmpty(full))
                    txtContent.Text = text;
                else
                    txtContent.Text = full.TrimEnd('\r', '\n') + "\r\n" + text;

                txtContent.SelectionStart  = txtContent.Text.Length;
                txtContent.SelectionLength = 0;
            }

            txtContent.Focus();
        }

        // ────────────────────────────────────────────────────────────────────
        private static Button MakePrefixButton(string text, Color color)
        {
            var btn = new Button
            {
                Text      = text,
                Font      = new Font("Segoe UI", 9f, FontStyle.Bold),
                BackColor = color,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size      = new Size(100, 26),
                Cursor    = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.MouseEnter += (s, e) =>
            {
                var c = ((Button)s!).BackColor;
                ((Button)s).BackColor = Color.FromArgb(
                    Math.Max(c.R - 30, 0), Math.Max(c.G - 30, 0), Math.Max(c.B - 30, 0));
            };
            btn.MouseLeave += (s, e) => ((Button)s!).BackColor = color;
            return btn;
        }

        // ────────────────────────────────────────────────────────────────────
        //  ADD PREFIX  (PUT / GET)
        //  If text is selected: prefix only the lines touched by the selection.
        //  If nothing is selected: prefix every non-blank line.
        // ────────────────────────────────────────────────────────────────────
        private void AddPrefix(string prefix)
        {
            string full = txtContent.Text;
            string[] allLines = full.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);

            int selStart  = txtContent.SelectionStart;
            int selLength = txtContent.SelectionLength;
            bool hasSelection = selLength > 0;

            if (!hasSelection)
            {
                // ── No selection: apply to every non-blank line ────────────
                for (int i = 0; i < allLines.Length; i++)
                    allLines[i] = ApplyPrefix(allLines[i], prefix);

                // Preserve caret position
                int caret = txtContent.SelectionStart;
                txtContent.Text = string.Join("\r\n", allLines);
                txtContent.SelectionStart = Math.Min(caret, txtContent.Text.Length);
            }
            else
            {
                // ── Selection: figure out which line indices are covered ───
                // Find the first line that contains selStart
                int firstLine = 0, lastLine = 0;
                int pos = 0;
                for (int i = 0; i < allLines.Length; i++)
                {
                    int lineEnd = pos + allLines[i].Length;
                    if (pos <= selStart && selStart <= lineEnd)
                        firstLine = i;
                    if (pos <= selStart + selLength - 1 && selStart + selLength - 1 <= lineEnd + 2)
                        lastLine = i;
                    pos = lineEnd + 2;  // +2 for \r\n
                }
                // Clamp
                lastLine = Math.Max(firstLine, Math.Min(lastLine, allLines.Length - 1));

                // Apply prefix only to selected lines
                for (int i = firstLine; i <= lastLine; i++)
                    allLines[i] = ApplyPrefix(allLines[i], prefix);

                string newText = string.Join("\r\n", allLines);

                // Restore a selection that covers the same lines
                int newSelStart = 0;
                pos = 0;
                for (int i = 0; i < firstLine; i++)
                    pos += allLines[i].Length + 2;
                newSelStart = pos;

                int newSelEnd = 0;
                pos = 0;
                for (int i = 0; i <= lastLine; i++)
                    pos += allLines[i].Length + 2;
                newSelEnd = Math.Min(pos - 2, newText.Length);  // -2 to not include trailing \r\n

                txtContent.Text           = newText;
                txtContent.SelectionStart  = newSelStart;
                txtContent.SelectionLength = Math.Max(0, newSelEnd - newSelStart);
            }

            txtContent.Focus();
        }

        // Strip any existing PUT/GET prefix then prepend the new one
        private static string ApplyPrefix(string line, string prefix)
        {
            string t = line.Trim();
            if (t.Length == 0) return line;   // leave blank lines untouched

            if (t.StartsWith("PUT ", StringComparison.OrdinalIgnoreCase))
                t = t.Substring(4).TrimStart();
            else if (t.StartsWith("GET ", StringComparison.OrdinalIgnoreCase))
                t = t.Substring(4).TrimStart();

            return $"{prefix} {t}";
        }

        // ────────────────────────────────────────────────────────────────────
        //  AUTO-FORMAT: uppercase always; blank-line stripping only on paste
        // ────────────────────────────────────────────────────────────────────
        private bool _formattingContent = false;   // re-entrancy guard
        private bool _isPaste           = false;   // set by PasteAwareTextBox before paste

        private void TxtContent_TextChanged(object? sender, EventArgs e)
        {
            if (_formattingContent) return;

            string current  = txtContent.Text;
            string filtered = current.ToUpper();

            // Strip blank lines only on paste — while typing, blank lines are
            // preserved so the user can press Enter and start the next line.
            if (_isPaste)
            {
                string[] lines = filtered.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
                filtered = string.Join("\r\n",
                    System.Linq.Enumerable.Where(lines, l => l.Length > 0));
                _isPaste = false;
            }

            if (filtered == current) return;

            _formattingContent = true;
            int caretPos = txtContent.SelectionStart;
            txtContent.Text = filtered;
            txtContent.SelectionStart = Math.Min(caretPos, filtered.Length);
            _formattingContent = false;
        }

        // ────────────────────────────────────────────────────────────────────
        //  SETTINGS
        // ────────────────────────────────────────────────────────────────────
        private void BtnSettings_Click(object sender, EventArgs e)
        {
            using var dlg = new SettingsForm(_settings);
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                RebuildDrivePanel();
                tabIniEditor.RefreshSettings(_settings);
                if (AcctRegex.IsMatch(txtAcctNum.Text.Trim()))
                    PerformLookup();
            }
        }

        // ────────────────────────────────────────────────────────────────────
        //  QUEUE MANAGEMENT
        // ────────────────────────────────────────────────────────────────────
        private void BtnAddToQueue_Click(object sender, EventArgs e)
        {
            string acct = txtAcctNum.Text.Trim().ToUpper();
            if (!AcctRegex.IsMatch(acct))
            {
                MessageBox.Show("Please look up a valid account number first.",
                    "Invalid Account", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            foreach (var item in lstQueue.Items)
                if (string.Equals(item.ToString(), acct, StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show($"{acct} is already in the queue.",
                        "Duplicate", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            lstQueue.Items.Add(acct);
            lstStatus.Items.Add($"Queued: {acct}");
        }

        private void LstQueue_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (lstQueue.SelectedItem is string acct && AcctRegex.IsMatch(acct))
            {
                txtAcctNum.Text = acct;
                PerformLookup();
            }
        }

        // Returns all accounts to operate on — queue if Run on All, else just current
        private List<string> GetTargetAccounts()
        {
            if (chkRunOnAll.Checked && lstQueue.Items.Count > 0)
                return lstQueue.Items.Cast<string>().ToList();
            return new List<string> { _currentAcct };
        }
        // ────────────────────────────────────────────────────────────────────
        private void TxtAcctNum_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; PerformLookup(); }
        }

        private void BtnLookup_Click(object sender, EventArgs e) => PerformLookup();

        // ── Auto-refresh timer ───────────────────────────────────────────────
        private System.Windows.Forms.Timer _refreshTimer = new();

        private void PerformLookup()
        {
            string acct = txtAcctNum.Text.Trim().ToUpper();

            if (!AcctRegex.IsMatch(acct))
            {
                MessageBox.Show(
                    "The account number must be exactly 3 letters followed by 5 digits.\n\nExample: HAV12345",
                    "Invalid Account Number", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtAcctNum.Focus();
                return;
            }

            _currentAcct = acct;

            for (int i = 0; i < _settings.DlxDrives.Count && i < _driveViews.Count; i++)
            {
                string drive = _settings.DlxDrives[i];
                _driveViews[i].Lbl.Text = $@"Contents of {drive}\{acct}\";
                PopulateTreeView(_driveViews[i].Tv, drive, acct);
            }

            lstStatus.Items.Clear();
            lstStatus.Items.Add($"Loaded: {acct}");

            // Notify INI Editor tab
            tabIniEditor.SetAccount(acct);

            // Start auto-refresh every 5 seconds
            _refreshTimer.Stop();
            _refreshTimer.Interval = 5000;
            _refreshTimer.Tick -= RefreshTimer_Tick;
            _refreshTimer.Tick += RefreshTimer_Tick;
            _refreshTimer.Start();
        }

        private void RefreshTimer_Tick(object? sender, EventArgs e) => RefreshTreeViews();

        private void RefreshTreeViews()
        {
            string acct = txtAcctNum.Text.Trim().ToUpper();
            if (!AcctRegex.IsMatch(acct)) return;
            for (int i = 0; i < _settings.DlxDrives.Count && i < _driveViews.Count; i++)
                PopulateTreeView(_driveViews[i].Tv, _settings.DlxDrives[i], acct);
        }

        // ────────────────────────────────────────────────────────────────────
        //  PUT FILE COPY
        // ────────────────────────────────────────────────────────────────────
        private bool ProcessPutFileCopies(string fmDir)
        {
            string[] lines = txtContent.Text.Split(
                new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);

            bool allGood = true;
            var  missingReport = new System.Text.StringBuilder();   // collects all missing files

            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                var    m    = PutNoExtRegex.Match(line);
                if (!m.Success) continue;

                string baseName = m.Groups[1].Value.ToUpper();
                string datSrc   = Path.Combine(_settings.DataDir, baseName + ".DAT");
                string idxSrc   = Path.Combine(_settings.DataDir, baseName + ".IDX");

                bool datExists = File.Exists(datSrc);
                bool idxExists = File.Exists(idxSrc);

                if (!datExists || !idxExists)
                {
                    // Append to the combined report — no popup yet
                    missingReport.AppendLine($"  {baseName}:");
                    if (!datExists) missingReport.AppendLine($"      • {datSrc}");
                    if (!idxExists) missingReport.AppendLine($"      • {idxSrc}");

                    lstStatus.Items.Add($"Missing: {baseName}.DAT/.IDX");
                    allGood = false;
                    continue;
                }

                try
                {
                    File.Copy(datSrc, Path.Combine(fmDir, baseName + ".DAT"), overwrite: true);
                    File.Copy(idxSrc, Path.Combine(fmDir, baseName + ".IDX"), overwrite: true);
                    lstStatus.Items.Add($"Copied: {baseName}.DAT");
                    lstStatus.Items.Add($"Copied: {baseName}.IDX");
                }
                catch (Exception ex)
                {
                    lstStatus.Items.Add($"Copy failed: {baseName}");
                    allGood = false;
                }
            }

            // Show one combined popup for all missing files
            if (missingReport.Length > 0)
            {
                MessageBox.Show(
                    $"The following file(s) were not found in the DATA directory " +
                    $"and will be skipped:\n\n{missingReport}",
                    "Files Not Found",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }

            return allGood;
        }

        // ────────────────────────────────────────────────────────────────────
        //  PUT .INI FILE COPY  (bi-directional)
        //  For each .INI entry, checks every drive's FM folder.
        //  Any drive that has the file copies it to drives that don't.
        //  If no drive has the file, warns the user.
        // ────────────────────────────────────────────────────────────────────
        private void ProcessPutIniCopies(string acct)
        {
            string[] lines = txtContent.Text.Split(
                new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);

            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                var    m    = PutIniRegex.Match(line);
                if (!m.Success) continue;

                string fileName = m.Groups[1].Value.ToUpper();

                // Build a map of which drives already have the file
                var haveFile  = new List<string>();
                var needFile  = new List<string>();

                foreach (string drive in _settings.DlxDrives)
                {
                    string fmDir  = Path.Combine(drive, acct, FmFolder);
                    string path   = Path.Combine(fmDir, fileName);
                    if (File.Exists(path))
                        haveFile.Add(drive);
                    else
                        needFile.Add(drive);
                }

                // No drive has the file — warn and skip
                if (haveFile.Count == 0)
                {
                    lstStatus.Items.Add($"Not found: {fileName}");
                    MessageBox.Show(
                        $"{fileName} could not be found in any FM folder for account {acct}.\n\n" +
                        $"Checked:\n" + string.Join("\n", _settings.DlxDrives
                            .Select(d => $"  • {Path.Combine(d, acct, FmFolder)}")),
                        "INI File Not Found",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    continue;
                }

                // All drives already have it — nothing to do
                if (needFile.Count == 0)
                {
                    lstStatus.Items.Add($"Already synced: {fileName}");
                    continue;
                }

                // Copy from the first drive that has it to every drive that doesn't
                string srcFmDir = Path.Combine(haveFile[0], acct, FmFolder);
                string srcPath  = Path.Combine(srcFmDir, fileName);

                foreach (string drive in needFile)
                {
                    string dstFmDir = Path.Combine(drive, acct, FmFolder);
                    string dstPath  = Path.Combine(dstFmDir, fileName);

                    try
                    {
                        if (!Directory.Exists(dstFmDir))
                            Directory.CreateDirectory(dstFmDir);

                        File.Copy(srcPath, dstPath, overwrite: true);
                        lstStatus.Items.Add($"Synced: {fileName}");
                    }
                    catch (Exception ex)
                    {
                        lstStatus.Items.Add($"Sync failed: {fileName}");
                    }
                }
            }
        }

        // ────────────────────────────────────────────────────────────────────
        //  DELETE .LOG FILES
        // ────────────────────────────────────────────────────────────────────
        private void BtnDeleteLogs_Click(object sender, EventArgs e)
        {
            if (!AcctRegex.IsMatch(_currentAcct))
            {
                MessageBox.Show("Please enter a valid account number first.",
                    "Account Number Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            lstStatus.Items.Clear();
            int totalDeleted = 0;

            foreach (string acct in GetTargetAccounts())
            {
                if (chkRunOnAll.Checked) lstStatus.Items.Add($"── {acct} ──");
                foreach (string drive in _settings.DlxDrives)
                {
                    string fmDir = Path.Combine(drive, acct, FmFolder);
                    if (!Directory.Exists(fmDir)) { lstStatus.Items.Add($"No FM: {acct}"); continue; }

                    string[] logs = Directory.GetFiles(fmDir, "*.LOG");
                    foreach (string file in logs)
                    {
                        try { File.Delete(file); lstStatus.Items.Add($"Deleted: {Path.GetFileName(file)}"); totalDeleted++; }
                        catch (Exception ex) { lstStatus.Items.Add($"Delete failed: {Path.GetFileName(file)}"); }
                    }
                    if (logs.Length == 0) lstStatus.Items.Add($"No logs: {acct}");
                }
            }

            if (totalDeleted > 0) RefreshTreeViews();
        }

        // ────────────────────────────────────────────────────────────────────
        //  FM CLEANUP — delete .DAT and .IDX files (with confirmation)
        // ────────────────────────────────────────────────────────────────────
        private void BtnFmCleanup_Click(object sender, EventArgs e)
        {
            if (!AcctRegex.IsMatch(_currentAcct))
            {
                MessageBox.Show("Please enter a valid account number first.",
                    "Account Number Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var targets = GetTargetAccounts();

            // Build full list of files to delete across all accounts
            var toDelete = new List<string>();
            foreach (string acct in targets)
                foreach (string drive in _settings.DlxDrives)
                {
                    string fmDir = Path.Combine(drive, acct, FmFolder);
                    if (!Directory.Exists(fmDir)) continue;
                    toDelete.AddRange(Directory.GetFiles(fmDir, "*.DAT"));
                    toDelete.AddRange(Directory.GetFiles(fmDir, "*.IDX"));
                }

            if (toDelete.Count == 0)
            {
                MessageBox.Show("No .DAT or .IDX files found in any FM folder.",
                    "Nothing to Delete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var folders = toDelete.Select(f => Path.GetDirectoryName(f)!)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            string folderList = string.Join("\n", folders.Select(f => $"  • {f}"));

            var confirm = MessageBox.Show(
                $"This will permanently delete all .DAT and .IDX files from:\n\n{folderList}\n\n" +
                $"Total files to be removed: {toDelete.Count}\n\nAre you sure?",
                "Confirm Delete DB Files",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);

            if (confirm != DialogResult.Yes) return;

            lstStatus.Items.Clear();
            int deleted = 0;

            foreach (string file in toDelete)
            {
                try { File.Delete(file); lstStatus.Items.Add($"Deleted: {Path.GetFileName(file)}"); deleted++; }
                catch (Exception ex) { lstStatus.Items.Add($"Delete failed: {Path.GetFileName(file)}"); }
            }

            if (deleted > 0)
            {
                RefreshTreeViews();
                lstStatus.Items.Add($"Done: {deleted} file(s) removed");
            }
        }

        // ────────────────────────────────────────────────────────────────────
        //  GET *.INI CONFLICT CHECK
        //  For each GET *.INI line, if the file already exists in the FM
        //  folder the user is offered: move to backup, delete, or continue.
        //  Returns false if the user wants to cancel the whole write for
        //  this drive.
        // ────────────────────────────────────────────────────────────────────
        private bool ProcessGetIniConflicts(string acct, string fmDir)
        {
            string[] lines = txtContent.Text.Split(
                new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);

            // Resolve a single backup folder name upfront — shared by all files
            string? sharedBackupDir = null;

            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                var    m    = GetIniRegex.Match(line);
                if (!m.Success) continue;

                string fileName     = m.Groups[1].Value.ToUpper();
                string existingPath = Path.Combine(fmDir, fileName);

                if (!File.Exists(existingPath)) continue;

                // Build the conflict dialog
                using var dlg = new Form
                {
                    Text            = "Existing File Conflict",
                    Size            = new Size(460, 230),
                    StartPosition   = FormStartPosition.CenterParent,
                    FormBorderStyle = FormBorderStyle.FixedDialog,
                    MaximizeBox     = false,
                    MinimizeBox     = false,
                    BackColor       = Color.FromArgb(245, 247, 250),
                    Font            = new Font("Segoe UI", 9.5f)
                };

                var lbl = new Label
                {
                    Text     = $"{fileName} already exists in:\n{fmDir}\n\nWhat would you like to do?",
                    AutoSize = false, Size = new Size(420, 58), Location = new Point(18, 14)
                };

                var btnBackupFile = new Button
                {
                    Text = "Move to Backup", Size = new Size(130, 34),
                    Location = new Point(18, 90), FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(20, 100, 120), ForeColor = Color.White,
                    DialogResult = DialogResult.Yes
                };
                btnBackupFile.FlatAppearance.BorderSize = 0;

                var btnDelete = new Button
                {
                    Text = "Delete", Size = new Size(100, 34),
                    Location = new Point(158, 90), FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(190, 50, 50), ForeColor = Color.White,
                    DialogResult = DialogResult.No
                };
                btnDelete.FlatAppearance.BorderSize = 0;

                var btnContinue = new Button
                {
                    Text = "Continue", Size = new Size(100, 34),
                    Location = new Point(268, 90), FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(30, 100, 200), ForeColor = Color.White,
                    DialogResult = DialogResult.OK
                };
                btnContinue.FlatAppearance.BorderSize = 0;

                var btnCancel = new Button
                {
                    Text = "Cancel Write", Size = new Size(110, 26),
                    Location = new Point(168, 140), FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(160, 165, 175), ForeColor = Color.White,
                    DialogResult = DialogResult.Cancel
                };
                btnCancel.FlatAppearance.BorderSize = 0;

                dlg.Controls.AddRange(new Control[] { lbl, btnBackupFile, btnDelete, btnContinue, btnCancel });
                dlg.CancelButton = btnCancel;

                var result = dlg.ShowDialog(this);

                switch (result)
                {
                    case DialogResult.Yes:   // Move to backup
                        try
                        {
                            // Create the shared backup folder only once
                            if (sharedBackupDir == null)
                            {
                                sharedBackupDir = Path.Combine(fmDir, "backup");
                                if (Directory.Exists(sharedBackupDir))
                                {
                                    int n = 1;
                                    while (Directory.Exists(Path.Combine(fmDir, $"backup{n}"))) n++;
                                    sharedBackupDir = Path.Combine(fmDir, $"backup{n}");
                                }
                                Directory.CreateDirectory(sharedBackupDir);
                            }
                            File.Move(existingPath, Path.Combine(sharedBackupDir, fileName), overwrite: true);
                            lstStatus.Items.Add($"Backed up: {fileName}");
                        }
                        catch (Exception ex)
                        {
                            lstStatus.Items.Add($"Move failed: {fileName}");
                        }
                        break;

                    case DialogResult.No:    // Delete
                        try
                        {
                            File.Delete(existingPath);
                            lstStatus.Items.Add($"Deleted: {fileName}");
                        }
                        catch (Exception ex)
                        {
                            lstStatus.Items.Add($"Delete failed: {fileName}");
                        }
                        break;

                    case DialogResult.OK:    // Continue — leave the file, carry on
                        lstStatus.Items.Add($"Kept: {fileName}");
                        break;

                    case DialogResult.Cancel:
                        return false;   // Abort write for this drive
                }
            }

            return true;
        }

        // ────────────────────────────────────────────────────────────────────
        //  RENAME .LOG FILES  (called before writing — sequences them)
        // ────────────────────────────────────────────────────────────────────
        private void RenameLogFiles(string fmDir)
        {
            var logs = Directory.GetFiles(fmDir, "*.LOG")
                .Where(f => !System.Text.RegularExpressions.Regex.IsMatch(
                    Path.GetFileNameWithoutExtension(f), @"\d+$"))
                .ToList();

            foreach (string logFile in logs)
            {
                string baseName = Path.GetFileNameWithoutExtension(logFile);
                int n = 1;
                string newPath;
                do
                {
                    newPath = Path.Combine(fmDir, $"{baseName}{n}.LOG");
                    n++;
                } while (File.Exists(newPath));

                try
                {
                    File.Move(logFile, newPath);
                    lstStatus.Items.Add($"Renamed: {Path.GetFileName(newPath)}");
                }
                catch (Exception ex)
                {
                    lstStatus.Items.Add($"Rename failed: {Path.GetFileName(logFile)}");
                }
            }
        }

        // ────────────────────────────────────────────────────────────────────
        //  BACKUP FM FOLDER
        private void BtnBackup_Click(object sender, EventArgs e)
        {
            if (!AcctRegex.IsMatch(_currentAcct))
            {
                MessageBox.Show("Please enter a valid account number first.",
                    "Account Number Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            lstStatus.Items.Clear();

            foreach (string acct in GetTargetAccounts())
            {
                if (chkRunOnAll.Checked) lstStatus.Items.Add($"── {acct} ──");
                foreach (string drive in _settings.DlxDrives)
                {
                    string fmDir = Path.Combine(drive, acct, FmFolder);
                    if (!Directory.Exists(fmDir)) { lstStatus.Items.Add($"No FM: {acct}"); continue; }

                    string[] files = Directory.GetFiles(fmDir);
                    if (files.Length == 0) { lstStatus.Items.Add($"No files: {acct}"); continue; }

                    string backupDir = Path.Combine(fmDir, "backup");
                    if (Directory.Exists(backupDir))
                    {
                        int n = 1;
                        while (Directory.Exists(Path.Combine(fmDir, $"backup{n}"))) n++;
                        backupDir = Path.Combine(fmDir, $"backup{n}");
                    }

                    try
                    {
                        Directory.CreateDirectory(backupDir);
                        lstStatus.Items.Add($"Backup folder: {Path.GetFileName(backupDir)}");
                        int moved = 0;
                        foreach (string file in files)
                        {
                            File.Move(file, Path.Combine(backupDir, Path.GetFileName(file)), overwrite: true);
                            moved++;
                        }
                        lstStatus.Items.Add($"Backed up: {moved} file(s)");
                    }
                    catch (Exception ex) { lstStatus.Items.Add($"Backup failed: {acct}"); }
                }
            }

            RefreshTreeViews();
        }

        // ────────────────────────────────────────────────────────────────────
        //  WRITE FILES
        // ────────────────────────────────────────────────────────────────────
        private void BtnWrite_Click(object sender, EventArgs e)
        {
            lstStatus.Items.Clear();

            if (!AcctRegex.IsMatch(_currentAcct))
            {
                MessageBox.Show(
                    "Please enter a valid account number (3 letters + 5 digits) before writing files.",
                    "Account Number Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtAcctNum.Focus();
                return;
            }

            string content = txtContent.Text;

            foreach (string acct in GetTargetAccounts())
            {
                if (chkRunOnAll.Checked) lstStatus.Items.Add($"── {acct} ──");

                bool anySuccess = false;
                bool anyFailure = false;

                foreach (string baseDrive in _settings.DlxDrives)
                {
                    string acctDir = Path.Combine(baseDrive, acct);
                    string fmDir   = Path.Combine(acctDir, FmFolder);

                    try
                    {
                        if (!Directory.Exists(fmDir))
                        {
                            Directory.CreateDirectory(fmDir);
                            lstStatus.Items.Add($"Created FM: {acct}");
                        }

                        RenameLogFiles(fmDir);

                        if (!ProcessGetIniConflicts(acct, fmDir))
                        {
                            lstStatus.Items.Add("Skipped: INI conflict");
                            continue;
                        }

                        // When running on all accounts, always overwrite filecmds.lst
                        string? targetPath = chkRunOnAll.Checked
                            ? Path.Combine(fmDir, FileName)
                            : ResolveTargetPath(fmDir);
                        if (targetPath == null)
                        {
                            lstStatus.Items.Add("Skipped: cancelled");
                            continue;
                        }

                        ProcessPutFileCopies(fmDir);

                        File.WriteAllText(targetPath, content);
                        lstStatus.Items.Add($"Written: {Path.GetFileName(targetPath)}");
                        anySuccess = true;
                    }
                    catch (Exception ex)
                    {
                        lstStatus.Items.Add($"Failed: {ex.Message}");
                        anyFailure = true;
                    }
                }

                ProcessPutIniCopies(acct);
            }

            RefreshTreeViews();
        }

        // ────────────────────────────────────────────────────────────────────
        //  Resolve filename — returns null if the user skips
        // ────────────────────────────────────────────────────────────────────
        private string? ResolveTargetPath(string fmDir)
        {
            string primary = Path.Combine(fmDir, FileName);
            if (!File.Exists(primary)) return primary;

            // Find the next available numbered filename (filecmds1.lst, filecmds2.lst, …)
            int next = 1;
            while (File.Exists(Path.Combine(fmDir, $"filecmds{next}.lst")))
                next++;
            string nextName = $"filecmds{next}.lst";
            string nextPath = Path.Combine(fmDir, nextName);

            using var dlg = new Form
            {
                Text            = "File Already Exists",
                Size            = new Size(440, 210),
                StartPosition   = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox     = false,
                MinimizeBox     = false,
                BackColor       = Color.FromArgb(245, 247, 250),
                Font            = new Font("Segoe UI", 9.5f)
            };

            var lbl = new Label
            {
                Text     = $"filecmds.lst already exists in:\n{fmDir}\n\nWhat would you like to do?",
                AutoSize = false, Size = new Size(400, 58), Location = new Point(18, 14)
            };

            var btnReplace = new Button
            {
                Text = "Replace filecmds.lst", Size = new Size(178, 34),
                Location = new Point(18, 90), FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(190, 50, 50), ForeColor = Color.White,
                DialogResult = DialogResult.Yes
            };
            btnReplace.FlatAppearance.BorderSize = 0;

            var btnNew = new Button
            {
                Text = $"Create {nextName}", Size = new Size(178, 34),
                Location = new Point(208, 90), FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 100, 200), ForeColor = Color.White,
                DialogResult = DialogResult.No
            };
            btnNew.FlatAppearance.BorderSize = 0;

            var btnSkip = new Button
            {
                Text = "Skip this location", Size = new Size(140, 26),
                Location = new Point(148, 138), FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(160, 165, 175), ForeColor = Color.White,
                DialogResult = DialogResult.Cancel
            };
            btnSkip.FlatAppearance.BorderSize = 0;

            dlg.Controls.AddRange(new Control[] { lbl, btnReplace, btnNew, btnSkip });
            dlg.AcceptButton = btnReplace;
            dlg.CancelButton = btnSkip;

            var result = dlg.ShowDialog(this);
            if (result == DialogResult.Yes) return primary;
            if (result == DialogResult.No)  return nextPath;
            return null;
        }
    }

    // ────────────────────────────────────────────────────────────────────────
    //  TextBox subclass that raises a Pasting event before any paste operation
    //  (Ctrl+V, Shift+Insert, and right-click → Paste all go through WM_PASTE)
    // ────────────────────────────────────────────────────────────────────────
    internal class PasteAwareTextBox : TextBox
    {
        public event EventHandler? Pasting;

        private const int WM_PASTE = 0x0302;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_PASTE)
                Pasting?.Invoke(this, EventArgs.Empty);
            base.WndProc(ref m);
        }
    }
}
