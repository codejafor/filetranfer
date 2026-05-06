using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace FileCmdWriter
{
    public class IniEditorTab : TabPage
    {
        private AppSettings _settings;
        private string      _currentAcct = "";

        // ── Controls ─────────────────────────────────────────────────────────
        private Label      lblIniFile;
        private TextBox    txtIniPath;
        private Button     btnBrowseIni;
        private Button     btnOpenIni;
        private Label      lblLoaded;

        private Label      lblDatabases;
        private TextBox    txtDatabases;
        private Label      lblDbHint;

        private Label      lblAction;
        private RadioButton rdoAdd;
        private RadioButton rdoRemove;

        private Label      lblTemplate;
        private RadioButton rdoUS;
        private RadioButton rdoEUR;
        private RadioButton rdoASIA;
        private RadioButton rdoMaster;

        private Button     btnApply;
        private Button     btnOpenResult;

        private Label      lblStatus;
        private ListBox    lstStatus;

        // ── Regex ─────────────────────────────────────────────────────────────
        // Matches a DBID line: optional leading !, optional spaces, DBID, spaces, KEY=PATH
        private static readonly Regex DbidRegex =
            new Regex(@"^(!+)?\s*DBID\s+(\w+)=(.*)", RegexOptions.IgnoreCase);
        private static readonly Regex DescRegex =
            new Regex(@"^(!+)?\s*DESC\s+(.*)", RegexOptions.IgnoreCase);

        // ─────────────────────────────────────────────────────────────────────
        public IniEditorTab(AppSettings settings)
        {
            _settings = settings;
            Text      = "INI Editor";
            BackColor = Color.FromArgb(245, 247, 250);
            Padding   = new Padding(12);
            Build();
        }

        public void RefreshSettings(AppSettings settings) => _settings = settings;

        public void SetAccount(string acct)
        {
            _currentAcct = acct;
            // Auto-populate INI path with FM folder on first configured drive
            if (!string.IsNullOrEmpty(acct) && _settings.DlxDrives.Count > 0)
            {
                string fmDir = Path.Combine(_settings.DlxDrives[0], acct, "FM");
                if (Directory.Exists(fmDir))
                {
                    // Look for DLX.INI first, then any .INI
                    string preferred = Path.Combine(fmDir, "DLX.INI");
                    if (File.Exists(preferred))
                        LoadIniFile(preferred);
                    else
                    {
                        var any = Directory.GetFiles(fmDir, "*.INI").FirstOrDefault();
                        if (any != null) LoadIniFile(any);
                        else { txtIniPath.Text = fmDir; lblLoaded.Text = "FM folder found — browse to select an INI file."; }
                    }
                }
            }
        }

        // ────────────────────────────────────────────────────────────────────
        //  UI BUILD
        // ────────────────────────────────────────────────────────────────────
        private void Build()
        {
            const int L = 12;
            const int W = 840;
            int y = 14;

            // ── INI File row ───────────────────────────────────────────────
            lblIniFile = Lbl(L, y, "INI File:", bold: true);
            y += 22;

            txtIniPath = new TextBox
            {
                Font = new Font("Consolas", 9.5f), BorderStyle = BorderStyle.FixedSingle,
                ReadOnly = true, BackColor = Color.White,
                Location = new Point(L, y), Size = new Size(W - 215, 26),
                PlaceholderText = "No file loaded — browse or look up an account first"
            };

            btnBrowseIni = SmBtn("Browse…", Color.FromArgb(60, 70, 95), new Point(L + W - 210, y));
            btnBrowseIni.Click += BtnBrowseIni_Click;

            btnOpenIni = SmBtn("Open File", Color.FromArgb(30, 100, 200), new Point(L + W - 107, y));
            btnOpenIni.Enabled = false;
            btnOpenIni.Click  += (s, e) => OpenNotepad(txtIniPath.Text);

            y += 30;
            lblLoaded = new Label { Text = "", Font = new Font("Segoe UI", 8.5f, FontStyle.Italic),
                ForeColor = Color.FromArgb(100, 130, 100), AutoSize = true, Location = new Point(L, y) };

            // ── Two-column layout: Databases left, Action+Template right ───
            y += 24;
            int colL = L;
            int colR = L + 480;
            int colLW = 460;

            lblDatabases = Lbl(colL, y, "Databases to Add / Remove  (one per line):", bold: true);

            y += 22;
            txtDatabases = new TextBox
            {
                Multiline = true, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true,
                Font = new Font("Consolas", 10f), BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(colL, y), Size = new Size(colLW, 200)
            };

            int ry = y;  // right column starts at same y

            // Action
            lblAction = Lbl(colR, ry, "Action:", bold: true);
            ry += 24;
            rdoAdd    = Radio("Add  (enable — remove ! prefix)",    new Point(colR, ry), true);
            ry += 24;
            rdoRemove = Radio("Remove  (disable — add ! prefix)", new Point(colR, ry));
            ry += 36;

            // Template
            lblTemplate = Lbl(colR, ry, "Reference Template:", bold: true);
            ry += 24;
            rdoUS    = Radio("DLXUS",   new Point(colR, ry), true);
            ry += 24;
            rdoEUR   = Radio("DLXEUR",  new Point(colR, ry));
            ry += 24;
            rdoASIA  = Radio("DLXASIA", new Point(colR, ry));
            ry += 24;
            rdoMaster = Radio("MASTER",  new Point(colR, ry));

            y += 208;

            // hint
            lblDbHint = new Label
            {
                Text = "Paste names in any format — comma, space, or line separated. e.g.  USECON PPI PPIR  or  USECON, PPI",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Italic), ForeColor = Color.FromArgb(110, 115, 130),
                AutoSize = false, Size = new Size(colLW, 32), Location = new Point(colL, y)
            };

            // ── Apply / Open buttons ───────────────────────────────────────
            y += 40;
            btnApply = new Button
            {
                Text = "✔  Apply Changes", Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                BackColor = Color.FromArgb(20, 140, 80), ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat, Size = new Size(170, 38),
                Location = new Point(L, y), Cursor = Cursors.Hand
            };
            btnApply.FlatAppearance.BorderSize = 0;
            btnApply.Click += BtnApply_Click;
            btnApply.MouseEnter += (s, e) => btnApply.BackColor = Color.FromArgb(14, 105, 58);
            btnApply.MouseLeave += (s, e) => btnApply.BackColor = Color.FromArgb(20, 140, 80);

            btnOpenResult = SmBtn("Open Modified File", Color.FromArgb(60, 70, 95), new Point(L + 180, y));
            btnOpenResult.Size    = new Size(155, 38);
            btnOpenResult.Enabled = false;
            btnOpenResult.Click  += (s, e) => OpenNotepad(txtIniPath.Text);

            // ── Status ─────────────────────────────────────────────────────
            y += 50;
            lblStatus = Lbl(L, y, "Status:", bold: true);
            lblStatus.ForeColor = Color.FromArgb(80, 90, 110);

            y += 20;
            lstStatus = new ListBox
            {
                Font = new Font("Consolas", 9f), BackColor = Color.FromArgb(238, 242, 248),
                BorderStyle = BorderStyle.FixedSingle, SelectionMode = SelectionMode.None,
                Location = new Point(L, y), Size = new Size(W, 90)
            };

            Controls.AddRange(new Control[]
            {
                lblIniFile, txtIniPath, btnBrowseIni, btnOpenIni, lblLoaded,
                lblDatabases, txtDatabases, lblDbHint,
                lblAction, rdoAdd, rdoRemove,
                lblTemplate, rdoUS, rdoEUR, rdoASIA, rdoMaster,
                btnApply, btnOpenResult,
                lblStatus, lstStatus
            });
        }

        // ────────────────────────────────────────────────────────────────────
        //  BROWSE / LOAD
        // ────────────────────────────────────────────────────────────────────
        private void BtnBrowseIni_Click(object sender, EventArgs e)
        {
            using var dlg = new OpenFileDialog
            {
                Title = "Open INI File", Filter = "INI Files (*.ini)|*.ini|All Files (*.*)|*.*"
            };

            // Default to FM folder of current account if available
            if (!string.IsNullOrEmpty(_currentAcct))
            {
                // Try each configured drive — use the first FM folder that exists
                foreach (string drive in _settings.DlxDrives)
                {
                    string fmDir = Path.Combine(drive, _currentAcct, "FM");
                    if (Directory.Exists(fmDir))
                    {
                        dlg.InitialDirectory = fmDir;
                        break;
                    }
                }
            }
            else if (!string.IsNullOrEmpty(txtIniPath.Text))
            {
                dlg.InitialDirectory = File.Exists(txtIniPath.Text)
                    ? Path.GetDirectoryName(txtIniPath.Text)!
                    : txtIniPath.Text;
            }

            if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                LoadIniFile(dlg.FileName);
        }

        private void LoadIniFile(string path)
        {
            txtIniPath.Text     = path;
            btnOpenIni.Enabled  = true;
            btnOpenResult.Enabled = false;
            lblLoaded.Text      = $"Loaded: {Path.GetFileName(path)}  ({File.ReadAllLines(path).Length} lines)";
            lstStatus.Items.Clear();
            lstStatus.Items.Add($"✔  Opened: {path}");
        }

        // ────────────────────────────────────────────────────────────────────
        //  APPLY CHANGES
        // ────────────────────────────────────────────────────────────────────
        private void BtnApply_Click(object sender, EventArgs e)
        {
            lstStatus.Items.Clear();
            btnOpenResult.Enabled = false;

            // Validate INI file
            if (!File.Exists(txtIniPath.Text))
            {
                MessageBox.Show("Please load an INI file first.", "No File",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning); return;
            }

            // Parse & normalise database names
            var databases = ParseDatabaseNames(txtDatabases.Text);
            if (databases.Count == 0)
            {
                MessageBox.Show("Please enter at least one database name.", "No Databases",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning); return;
            }

            bool isAdd = rdoAdd.Checked;

            // Load client INI
            var lines = File.ReadAllLines(txtIniPath.Text).ToList();

            // Detect client base path from first enabled DBID line
            string basePath = DetectBasePath(lines);

            int applied = 0, notFound = 0;

            foreach (string db in databases)
            {
                int dbIdx = FindDbidIndex(lines, db);

                if (dbIdx >= 0)
                {
                    // Entry exists — toggle it
                    if (isAdd)
                    {
                        lines[dbIdx] = RemoveBangs(lines[dbIdx]);
                        int descIdx  = FindDescAfter(lines, dbIdx);
                        if (descIdx >= 0) lines[descIdx] = RemoveBangs(lines[descIdx]);
                        lstStatus.Items.Add($"✔  Enabled:  {db}");
                    }
                    else
                    {
                        if (!lines[dbIdx].TrimStart().StartsWith("!"))
                        {
                            lines[dbIdx] = "!" + lines[dbIdx].TrimStart();
                            int descIdx  = FindDescAfter(lines, dbIdx);
                            if (descIdx >= 0 && !lines[descIdx].TrimStart().StartsWith("!"))
                                lines[descIdx] = "!" + lines[descIdx].TrimStart();
                            lstStatus.Items.Add($"✔  Disabled: {db}");
                        }
                        else
                            lstStatus.Items.Add($"–  {db} already disabled");
                    }
                    applied++;
                }
                else
                {
                    if (!isAdd)
                    {
                        lstStatus.Items.Add($"–  {db} not found — nothing to disable");
                        continue;
                    }

                    // Not found — try inserting from reference
                    bool inserted = TryInsertFromReference(lines, db, basePath);
                    if (inserted)
                    {
                        lstStatus.Items.Add($"✔  Inserted: {db}  (placed from reference)");
                        applied++;
                    }
                    else
                    {
                        lstStatus.Items.Add($"⚠  {db} not found in reference — skipped");
                        notFound++;
                    }
                }
            }

            // Normalise database list display
            txtDatabases.Text = string.Join("\r\n", databases);

            if (applied == 0 && notFound == 0) { lstStatus.Items.Add("No changes needed."); return; }

            // Write file
            try
            {
                File.WriteAllLines(txtIniPath.Text, lines);
                btnOpenResult.Enabled = true;
                lblLoaded.Text = $"Loaded: {Path.GetFileName(txtIniPath.Text)}  ({lines.Count} lines)  — saved {DateTime.Now:MM-dd-yy hh:mm tt}";
                if (notFound > 0)
                    MessageBox.Show($"{applied} change(s) applied.\n{notFound} database(s) not found in reference — check the status log.",
                        "Partial Success", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not write file:\n{ex.Message}", "Write Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ────────────────────────────────────────────────────────────────────
        //  Parse database name input — handles any separator format
        // ────────────────────────────────────────────────────────────────────
        private static List<string> ParseDatabaseNames(string input)
        {
            // Split on whitespace, commas, semicolons, pipes
            return Regex.Split(input.Trim(), @"[\s,;|]+")
                .Select(s => s.Trim().ToUpper())
                .Where(s => s.Length > 0)
                .Distinct()
                .ToList();
        }

        // ────────────────────────────────────────────────────────────────────
        //  Detect the client's base data path from enabled DBID lines
        //  e.g. "DBID USE1=c:\dlx\data\USECON" → "c:\dlx\data\"
        // ────────────────────────────────────────────────────────────────────
        private static string DetectBasePath(List<string> lines)
        {
            foreach (string line in lines)
            {
                var m = DbidRegex.Match(line);
                if (!m.Success) continue;
                if (!string.IsNullOrEmpty(m.Groups[1].Value)) continue; // skip disabled

                string fullPath = m.Groups[3].Value.Trim();
                int    lastSep  = Math.Max(fullPath.LastIndexOf('\\'), fullPath.LastIndexOf('/'));
                if (lastSep > 0)
                    return fullPath.Substring(0, lastSep + 1);  // includes trailing slash
            }
            return "";  // couldn't detect
        }

        // ────────────────────────────────────────────────────────────────────
        //  Find the line index of a DBID entry by database filename
        //  Matches both enabled (DBID KEY=PATH\DBNAME) and disabled (!DBID ...)
        // ────────────────────────────────────────────────────────────────────
        private static int FindDbidIndex(List<string> lines, string dbName)
        {
            for (int i = 0; i < lines.Count; i++)
            {
                var m = DbidRegex.Match(lines[i]);
                if (!m.Success) continue;
                string path = m.Groups[3].Value.Trim();
                string fileName = Path.GetFileName(path).ToUpper();
                if (fileName == dbName.ToUpper()) return i;
            }
            return -1;
        }

        // ────────────────────────────────────────────────────────────────────
        //  Find the DESC line that immediately follows a DBID line
        // ────────────────────────────────────────────────────────────────────
        private static int FindDescAfter(List<string> lines, int dbidIdx)
        {
            for (int i = dbidIdx + 1; i < Math.Min(dbidIdx + 5, lines.Count); i++)
            {
                if (DescRegex.IsMatch(lines[i])) return i;
                // Stop if we hit another DBID
                if (DbidRegex.IsMatch(lines[i])) break;
            }
            return -1;
        }

        // ────────────────────────────────────────────────────────────────────
        //  Remove leading ! characters (and restore original indentation)
        // ────────────────────────────────────────────────────────────────────
        private static string RemoveBangs(string line)
        {
            string t = line.TrimStart('!').TrimStart();
            return t;
        }

        // ────────────────────────────────────────────────────────────────────
        //  Try inserting a new DBID+DESC pair from the selected reference INI
        // ────────────────────────────────────────────────────────────────────
        private bool TryInsertFromReference(List<string> target, string dbName, string basePath)
        {
            string refPath = GetSelectedRefPath();
            if (string.IsNullOrEmpty(refPath) || !File.Exists(refPath))
            {
                lstStatus.Items.Add($"⚠  Reference file not set or not found for selected template.");
                return false;
            }

            var refLines = File.ReadAllLines(refPath).ToList();

            // Find DBID and DESC in reference
            int refDbidIdx = FindDbidIndex(refLines, dbName);
            if (refDbidIdx < 0) return false;

            var refDbidMatch = DbidRegex.Match(refLines[refDbidIdx]);
            string key       = refDbidMatch.Groups[2].Value;  // e.g. USE1
            string newPath   = string.IsNullOrEmpty(basePath)
                ? refDbidMatch.Groups[3].Value.Trim()         // fallback: use reference path
                : basePath + dbName;                          // client base path + db name

            string newDbidLine = $"DBID   {key}={newPath}";

            // Get DESC from reference
            int    refDescIdx  = FindDescAfter(refLines, refDbidIdx);
            string newDescLine = refDescIdx >= 0
                ? RemoveBangs(refLines[refDescIdx])
                : $"DESC   {dbName}";

            // Find insertion point — look for a neighbouring DB in target
            // Walk backwards in reference to find a neighbour already in target
            int insertAfter = -1;
            for (int ri = refDbidIdx - 1; ri >= 0; ri--)
            {
                var nm = DbidRegex.Match(refLines[ri]);
                if (!nm.Success) continue;
                string neighbourDb = Path.GetFileName(nm.Groups[3].Value.Trim()).ToUpper();
                int    ti          = FindDbidIndex(target, neighbourDb);
                if (ti >= 0)
                {
                    // Insert after the DESC of this neighbour
                    int nd = FindDescAfter(target, ti);
                    insertAfter = nd >= 0 ? nd : ti;
                    break;
                }
            }

            // If no backwards neighbour, try forwards
            if (insertAfter < 0)
            {
                for (int ri = refDbidIdx + 1; ri < refLines.Count; ri++)
                {
                    var nm = DbidRegex.Match(refLines[ri]);
                    if (!nm.Success) continue;
                    string neighbourDb = Path.GetFileName(nm.Groups[3].Value.Trim()).ToUpper();
                    int    ti          = FindDbidIndex(target, neighbourDb);
                    if (ti >= 0) { insertAfter = ti - 1; break; }
                }
            }

            if (insertAfter >= 0)
            {
                target.Insert(insertAfter + 1, newDescLine);
                target.Insert(insertAfter + 1, newDbidLine);
            }
            else
            {
                // Last resort — append at end
                target.Add(newDbidLine);
                target.Add(newDescLine);
            }

            return true;
        }

        private string GetSelectedRefPath()
        {
            if (rdoUS.Checked)     return _settings.RefIniUS;
            if (rdoEUR.Checked)    return _settings.RefIniEUR;
            if (rdoASIA.Checked)   return _settings.RefIniASIA;
            if (rdoMaster.Checked) return _settings.RefIniMaster;
            return "";
        }

        private static void OpenNotepad(string path)
        {
            try { System.Diagnostics.Process.Start("notepad.exe", $"\"{path}\""); } catch { }
        }

        // ── Small UI helpers ──────────────────────────────────────────────────
        private static Label Lbl(int x, int y, string text, bool bold = false) =>
            new Label
            {
                Text = text, AutoSize = true, Location = new Point(x, y),
                Font = bold ? new Font("Segoe UI", 9.5f, FontStyle.Bold)
                            : new Font("Segoe UI", 9.5f),
                ForeColor = bold ? Color.FromArgb(50, 60, 80) : Color.FromArgb(80, 90, 110)
            };

        private static Button SmBtn(string text, Color color, Point loc)
        {
            var b = new Button
            {
                Text = text, Font = new Font("Segoe UI", 9f),
                BackColor = color, ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
                Location = loc, Size = new Size(100, 26), Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            b.MouseEnter += (s, e) =>
            {
                var c = ((Button)s!).BackColor;
                ((Button)s).BackColor = Color.FromArgb(Math.Max(c.R-30,0), Math.Max(c.G-30,0), Math.Max(c.B-30,0));
            };
            b.MouseLeave += (s, e) => ((Button)s!).BackColor = color;
            return b;
        }

        private static RadioButton Radio(string text, Point loc, bool check = false) =>
            new RadioButton
            {
                Text = text, Location = loc, AutoSize = true, Checked = check,
                Font = new Font("Segoe UI", 9.5f), ForeColor = Color.FromArgb(50, 60, 80)
            };
    }
}
