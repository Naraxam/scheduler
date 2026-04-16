using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace SchedulerApp
{
    public class MainForm : Form
    {
        private readonly DataService     _ds;
        private readonly ScheduleService _svc;
        private DateTime _calMonth;

        // Template path — stored next to the EXE
        private string TemplatePath => Path.Combine(
            AppContext.BaseDirectory, "xlsched.xlsx");

        // ── Nav ───────────────────────────────────────────────────────
        private readonly Button[] _navBtns = new Button[4];
        private TabControl _tabs = null!;

        // ── Employee Tab ──────────────────────────────────────────────
        private DataGridView _empGrid     = null!;
        private Button _btnAddEmp         = null!;
        private Button _btnEditEmp        = null!;
        private Button _btnDelEmp         = null!;
        private Button _btnToggleActive   = null!;
        private Label  _empCountLbl       = null!;

        // ── PTO Tab ───────────────────────────────────────────────────
        private DataGridView _ptoGrid = null!;
        private Button _btnAddPTO     = null!;
        private Button _btnDelPTO     = null!;

        // ── Config Tab ────────────────────────────────────────────────
        private DateTimePicker _cycleStartPicker = null!;
        private DataGridView   _slotGrid         = null!;

        // ── Calendar Tab ──────────────────────────────────────────────
        private Label         _calMonthLbl = null!;
        private Panel         _calScroll   = null!;
        private CalendarPanel _calPanel    = null!;

        public MainForm()
        {
            _ds = new DataService();
            _svc = new ScheduleService(_ds);
            _calMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            Build();
            Refresh_All();
        }

        // ================================================================
        //  FORM LAYOUT
        // ================================================================
        private void Build()
        {
            Text = "Employee Scheduler  v2.0";
            Size = new Size(1300, 880);
            MinimumSize = new Size(960, 700);
            StartPosition = FormStartPosition.CenterScreen;
            Icon = SystemIcons.Application;

            // Menu bar
            var menu = new MenuStrip();
            var fileMenu = new ToolStripMenuItem("File");
            var miNew    = new ToolStripMenuItem("New Schedule File…");
            var miExport = new ToolStripMenuItem("Export to XLSX…");
            var miImport = new ToolStripMenuItem("Import from XLSX…");
            var miSep    = new ToolStripSeparator();
            var miExit   = new ToolStripMenuItem("Exit");
            miNew.Click    += (s, e) => DoCreateNew();
            miExport.Click += (s, e) => DoExport();
            miImport.Click += (s, e) => DoImport();
            miExit.Click   += (s, e) => Close();
            fileMenu.DropDownItems.AddRange(new ToolStripItem[] { miNew, miExport, miImport, miSep, miExit });
            menu.Items.Add(fileMenu);
            MainMenuStrip = menu;

            // Nav sidebar
            var nav = new Panel
            {
                Dock = DockStyle.Left, Width = 130,
                BackColor = Color.FromArgb(35, 40, 58)
            };

            string[] navLabels = { "👤  Employees", "📅  PTO", "⚙  Config", "📆  Calendar" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var btn = new Button
                {
                    Text = navLabels[i], Dock = DockStyle.Top,
                    Height = 52, FlatStyle = FlatStyle.Flat,
                    ForeColor = Color.FromArgb(180, 195, 220),
                    BackColor = Color.FromArgb(35, 40, 58),
                    Font = new Font("Segoe UI", 9.5f),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(10, 0, 0, 0),
                    Cursor = Cursors.Hand
                };
                btn.FlatAppearance.BorderSize = 0;
                btn.Click += (s, e) => NavTo(idx);
                _navBtns[i] = btn;
                nav.Controls.Add(btn);
            }
            // Reverse so DockStyle.Top stacks them correctly
            for (int i = nav.Controls.Count - 1; i >= 0; i--)
                nav.Controls.SetChildIndex(nav.Controls[i], 0);

            // App title label in sidebar
            var navTitle = new Label
            {
                Text = "Scheduler", Dock = DockStyle.Bottom, Height = 36,
                ForeColor = Color.FromArgb(100, 115, 140),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            };
            nav.Controls.Add(navTitle);

            // Tabs (hidden header)
            _tabs = new TabControl
            {
                Dock = DockStyle.Fill,
                Appearance = TabAppearance.FlatButtons,
                ItemSize = new Size(0, 1),
                SizeMode = TabSizeMode.Fixed
            };
            _tabs.TabPages.Add(BuildEmployeeTab());
            _tabs.TabPages.Add(BuildPTOTab());
            _tabs.TabPages.Add(BuildConfigTab());
            _tabs.TabPages.Add(BuildCalendarTab());
            _tabs.SelectedIndexChanged += (s, e) =>
            {
                if (_tabs.SelectedIndex == 3) RefreshCalendar();
            };

            var mainContainer = new Panel { Dock = DockStyle.Fill };
            mainContainer.Controls.Add(_tabs);
            mainContainer.Controls.Add(nav);

            Controls.Add(mainContainer);
            Controls.Add(menu);

            NavTo(0);
        }

        private void NavTo(int idx)
        {
            _tabs.SelectedIndex = idx;
            for (int i = 0; i < _navBtns.Length; i++)
            {
                _navBtns[i].BackColor = i == idx
                    ? Color.FromArgb(60, 68, 95)
                    : Color.FromArgb(35, 40, 58);
                _navBtns[i].ForeColor = i == idx
                    ? Color.White
                    : Color.FromArgb(180, 195, 220);
            }
        }

        // ================================================================
        //  TAB 1 — EMPLOYEES
        // ================================================================
        private TabPage BuildEmployeeTab()
        {
            var p = new TabPage();
            var bar = new Panel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(6, 6, 6, 0) };

            _btnAddEmp      = Btn("➕  Add",         Color.FromArgb(30, 130, 80),  90);
            _btnEditEmp     = Btn("✏  Edit",         Color.FromArgb(50, 100, 180), 80);
            _btnDelEmp      = Btn("🗑  Delete",       Color.FromArgb(180, 50, 50),  80);
            _btnToggleActive= Btn("⏸  Toggle Active",Color.FromArgb(120, 90, 10), 115);
            _empCountLbl    = new Label { Left = 395, Top = 12, Width = 300, Font = new Font("Segoe UI", 9f, FontStyle.Italic), ForeColor = Color.DimGray };

            int bx = 6;
            foreach (var b in new[] { _btnAddEmp, _btnEditEmp, _btnDelEmp, _btnToggleActive })
            { b.Left = bx; b.Top = 6; bx += b.Width + 6; bar.Controls.Add(b); }
            bar.Controls.Add(_empCountLbl);

            _btnAddEmp.Click       += (s, e) => DoAddEmployee();
            _btnEditEmp.Click      += (s, e) => DoEditEmployee();
            _btnDelEmp.Click       += (s, e) => DoDeleteEmployee();
            _btnToggleActive.Click += (s, e) => DoToggleActive();

            _empGrid = MakeGrid();
            _empGrid.Columns.Add(new DataGridViewTextBoxColumn  { Name = "Name",    HeaderText = "Name",         FillWeight = 200 });
            _empGrid.Columns.Add(new DataGridViewTextBoxColumn  { Name = "Shift",   HeaderText = "Shift",        FillWeight = 180 });
            _empGrid.Columns.Add(new DataGridViewTextBoxColumn  { Name = "Pattern", HeaderText = "14-Day Pattern",FillWeight = 200 });
            _empGrid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Active",  HeaderText = "Active",       FillWeight = 55  });
            _empGrid.CellDoubleClick  += (s, e) => { if (e.RowIndex >= 0) DoEditEmployee(); };
            _empGrid.CellFormatting   += EmpGrid_Format;
            _empGrid.SelectionChanged += (s, e) => UpdateEmpButtons();

            p.Controls.Add(_empGrid);
            p.Controls.Add(bar);
            return p;
        }

        private void EmpGrid_Format(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = _empGrid.Rows[e.RowIndex];
            bool active = row.Cells["Active"].Value is true;
            row.DefaultCellStyle.ForeColor = active ? Color.Black : Color.LightGray;
            row.DefaultCellStyle.BackColor = active ? Color.White : Color.FromArgb(242, 242, 242);
        }

        private void UpdateEmpButtons()
        {
            bool sel = _empGrid.SelectedRows.Count > 0;
            _btnEditEmp.Enabled      = sel;
            _btnDelEmp.Enabled       = sel;
            _btnToggleActive.Enabled = sel;
        }

        // ================================================================
        //  TAB 2 — PTO
        // ================================================================
        private TabPage BuildPTOTab()
        {
            var p = new TabPage();
            var bar = new Panel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(6, 6, 6, 0) };
            _btnAddPTO = Btn("➕  Add PTO", Color.FromArgb(30, 130, 80),  110);
            _btnDelPTO = Btn("🗑  Delete",  Color.FromArgb(180, 50, 50),   80);
            _btnAddPTO.Left = 6; _btnAddPTO.Top = 6;
            _btnDelPTO.Left = 122; _btnDelPTO.Top = 6;
            _btnAddPTO.Click += (s, e) => DoAddPTO();
            _btnDelPTO.Click += (s, e) => DoDeletePTO();
            bar.Controls.Add(_btnAddPTO);
            bar.Controls.Add(_btnDelPTO);

            _ptoGrid = MakeGrid();
            _ptoGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Employee",  HeaderText = "Employee",   FillWeight = 180 });
            _ptoGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "StartDate", HeaderText = "Start",      FillWeight = 100 });
            _ptoGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "EndDate",   HeaderText = "End",        FillWeight = 100 });
            _ptoGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Days",      HeaderText = "Days",       FillWeight = 60  });
            _ptoGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Notes",     HeaderText = "Notes",      FillWeight = 300 });
            _ptoGrid.CellFormatting += PTOGrid_Format;
            _ptoGrid.SelectionChanged += (s, e) => _btnDelPTO.Enabled = _ptoGrid.SelectedRows.Count > 0;

            p.Controls.Add(_ptoGrid);
            p.Controls.Add(bar);
            return p;
        }

        private void PTOGrid_Format(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || _ptoGrid.Rows[e.RowIndex].Tag is not PTORequest pto) return;
            var today = DateTime.Today;
            if (pto.StartDate <= today && pto.EndDate >= today)
                _ptoGrid.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(255, 240, 200);
        }

        // ================================================================
        //  TAB 3 — CONFIG
        // ================================================================
        private TabPage BuildConfigTab()
        {
            var p = new TabPage();
            var outer = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16) };

            var lbl1 = new Label { Text = "14-Day Cycle Start Date:", Top = 14, Left = 0, Width = 200, TextAlign = ContentAlignment.MiddleRight };
            _cycleStartPicker = new DateTimePicker { Left = 210, Top = 12, Width = 160, Format = DateTimePickerFormat.Short };
            _cycleStartPicker.Value = _ds.Data.ScheduleCycleStart;
            var btnSaveCycle = Btn("Save Cycle Date", Color.FromArgb(50, 100, 180), 130);
            btnSaveCycle.Left = 380; btnSaveCycle.Top = 12;
            btnSaveCycle.Click += (s, e) =>
            {
                _ds.Data.ScheduleCycleStart = _cycleStartPicker.Value.Date;
                _ds.Save();
                RefreshCalendar();
                ShowInfo("Cycle start date saved.");
            };

            var lbl2 = new Label { Text = "Max Slots per Shift:", Top = 60, Left = 0, Width = 200, TextAlign = ContentAlignment.MiddleRight };

            _slotGrid = new DataGridView
            {
                Left = 0, Top = 80, Width = 340, Height = 220,
                AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            _slotGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ShiftName", HeaderText = "Shift", ReadOnly = true, FillWeight = 180 });
            _slotGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "MaxSlots",  HeaderText = "Max Slots", FillWeight = 80 });

            foreach (var cfg in _ds.Data.ShiftConfigs.OrderBy(c => (int)c.ShiftType))
            {
                int ri = _slotGrid.Rows.Add(ShiftHelper.GetShiftName(cfg.ShiftType), cfg.MaxSlots);
                _slotGrid.Rows[ri].Tag = cfg;
            }

            var btnSaveSlots = Btn("Save Slot Config", Color.FromArgb(50, 100, 180), 130);
            btnSaveSlots.Left = 0; btnSaveSlots.Top = 310;
            btnSaveSlots.Click += (s, e) =>
            {
                foreach (DataGridViewRow row in _slotGrid.Rows)
                    if (row.Tag is ShiftSlotConfig cfg && int.TryParse(row.Cells["MaxSlots"].Value?.ToString(), out int v) && v > 0)
                        cfg.MaxSlots = v;
                _ds.Save();
                RefreshCalendar();
                ShowInfo("Slot configuration saved.");
            };

            outer.Controls.AddRange(new Control[] { lbl1, _cycleStartPicker, btnSaveCycle, lbl2, _slotGrid, btnSaveSlots });
            p.Controls.Add(outer);
            return p;
        }

        // ================================================================
        //  TAB 4 — CALENDAR
        // ================================================================
        private TabPage BuildCalendarTab()
        {
            var p = new TabPage();
            var bar = new Panel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(6, 6, 6, 0) };

            var btnPrev = Btn("◄  Prev", Color.FromArgb(80, 80, 120), 80);
            _calMonthLbl = new Label
            {
                Left = 92, Top = 10, Width = 220,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(30, 30, 60)
            };
            var btnNext      = Btn("Next  ►",           Color.FromArgb(80, 80, 120), 80);
            var btnPrintCur  = Btn("🖨 Print Month",    Color.FromArgb(60, 120, 60), 120);
            var btnPrintBoth = Btn("🖨 Print +Next",     Color.FromArgb(60, 120, 60), 110);

            btnPrev.Left = 6;   btnPrev.Top = 6;
            btnNext.Left = 318; btnNext.Top = 6;
            btnPrintCur.Left  = 408; btnPrintCur.Top  = 6;
            btnPrintBoth.Left = 534; btnPrintBoth.Top = 6;

            btnPrev.Click      += (s, e) => { _calMonth = _calMonth.AddMonths(-1); RefreshCalendar(); };
            btnNext.Click      += (s, e) => { _calMonth = _calMonth.AddMonths(1);  RefreshCalendar(); };
            btnPrintCur.Click  += (s, e) => PrintHelper.PrintMonth(_svc, _calMonth);
            btnPrintBoth.Click += (s, e) => PrintHelper.PrintTwoMonths(_svc, _calMonth);

            bar.Controls.AddRange(new Control[] { btnPrev, _calMonthLbl, btnNext, btnPrintCur, btnPrintBoth });

            // Scrollable container for fixed-size calendar
            _calScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White };
            _calPanel  = new CalendarPanel(_svc, _ds) { Left = 0, Top = 0 };
            _calPanel.Resize += (s, e) => { }; // no-op, layout driven by UpdateLayout
            _calScroll.Controls.Add(_calPanel);
            _calScroll.Resize += (s, e) =>
            {
                _calPanel.Width = _calScroll.ClientSize.Width;
                _calPanel.UpdateLayout();
            };

            p.Controls.Add(_calScroll);
            p.Controls.Add(bar);
            return p;
        }

        // ================================================================
        //  REFRESH HELPERS
        // ================================================================
        private void Refresh_All()
        {
            RefreshEmployeeGrid();
            RefreshPTOGrid();
        }

        private void RefreshEmployeeGrid()
        {
            _empGrid.Rows.Clear();
            foreach (var emp in _ds.Data.Employees.OrderBy(e => e.Name))
            {
                int ri = _empGrid.Rows.Add(emp.Name, emp.GetShiftDisplay(), emp.GetPatternSummary(), emp.IsActive);
                _empGrid.Rows[ri].Tag = emp;
            }
            int total  = _ds.Data.Employees.Count;
            int active = _ds.Data.Employees.Count(e => e.IsActive);
            _empCountLbl.Text = $"{active} active  /  {total} total";
            UpdateEmpButtons();
        }

        private void RefreshPTOGrid()
        {
            _ptoGrid.Rows.Clear();
            var empMap = _ds.Data.Employees.ToDictionary(e => e.Id);
            foreach (var pto in _ds.Data.PTORequests.OrderBy(p => p.StartDate))
            {
                string name = empMap.TryGetValue(pto.EmployeeId, out var e) ? e.Name : "?";
                int days = (int)(pto.EndDate - pto.StartDate).TotalDays + 1;
                int ri = _ptoGrid.Rows.Add(name, pto.StartDate.ToShortDateString(), pto.EndDate.ToShortDateString(), days, pto.Notes);
                _ptoGrid.Rows[ri].Tag = pto;
            }
            _btnDelPTO.Enabled = false;
        }

        private void RefreshCalendar()
        {
            _calMonthLbl.Text = _calMonth.ToString("MMMM yyyy");
            _calPanel.SetMonth(_calMonth.Year, _calMonth.Month);
            _calPanel.Width = _calScroll.ClientSize.Width > 0 ? _calScroll.ClientSize.Width : 900;
            _calPanel.UpdateLayout();
        }

        // ================================================================
        //  EMPLOYEE ACTIONS
        // ================================================================
        private void DoAddEmployee()
        {
            using var dlg = new EmployeeDialog();
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                _ds.Data.Employees.Add(dlg.Result);
                _ds.Save();
                RefreshEmployeeGrid();
            }
        }

        private void DoEditEmployee()
        {
            if (_empGrid.SelectedRows.Count == 0) return;
            if (_empGrid.SelectedRows[0].Tag is not Employee emp) return;
            using var dlg = new EmployeeDialog(emp);
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                int idx = _ds.Data.Employees.FindIndex(e => e.Id == emp.Id);
                if (idx >= 0) _ds.Data.Employees[idx] = dlg.Result;
                _ds.Save();
                RefreshEmployeeGrid();
            }
        }

        private void DoDeleteEmployee()
        {
            if (_empGrid.SelectedRows.Count == 0) return;
            if (_empGrid.SelectedRows[0].Tag is not Employee emp) return;
            if (MessageBox.Show($"Delete {emp.Name}?", "Confirm", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            _ds.Data.Employees.RemoveAll(e => e.Id == emp.Id);
            _ds.Data.PTORequests.RemoveAll(p => p.EmployeeId == emp.Id);
            _ds.Save();
            RefreshEmployeeGrid();
            RefreshPTOGrid();
        }

        private void DoToggleActive()
        {
            if (_empGrid.SelectedRows.Count == 0) return;
            if (_empGrid.SelectedRows[0].Tag is not Employee emp) return;
            emp.IsActive = !emp.IsActive;
            _ds.Save();
            RefreshEmployeeGrid();
        }

        // ================================================================
        //  PTO ACTIONS
        // ================================================================
        private void DoAddPTO()
        {
            var actives = _ds.Data.Employees.Where(e => e.IsActive).ToList();
            if (actives.Count == 0) { ShowInfo("Add active employees first."); return; }
            using var dlg = new PTODialog(actives);
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                _ds.Data.PTORequests.Add(dlg.Result);
                _ds.Save();
                RefreshPTOGrid();
            }
        }

        private void DoDeletePTO()
        {
            if (_ptoGrid.SelectedRows.Count == 0) return;
            if (_ptoGrid.SelectedRows[0].Tag is not PTORequest pto) return;
            if (MessageBox.Show("Delete this PTO request?", "Confirm", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            _ds.Data.PTORequests.RemoveAll(p => p.Id == pto.Id);
            _ds.Save();
            RefreshPTOGrid();
        }

        // ================================================================
        //  EXCEL ACTIONS
        // ================================================================
        private void DoCreateNew()
        {
            if (!File.Exists(TemplatePath))
            {
                MessageBox.Show(
                    $"Template file not found:\n{TemplatePath}\n\nPlace xlsched.xlsx next to EmployeeScheduler.exe.",
                    "Template Missing", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var sfd = new SaveFileDialog
            {
                Title = "Create New Schedule File",
                Filter = "Excel Files|*.xlsx",
                FileName = $"Schedule_{DateTime.Today:yyyy-MM}.xlsx"
            };
            if (sfd.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                ExcelService.CreateNew(_ds, TemplatePath, sfd.FileName);
                ShowInfo($"Created: {Path.GetFileName(sfd.FileName)}");
            }
            catch (Exception ex) { MessageBox.Show("Error: " + ex.Message); }
        }

        private void DoExport()
        {
            if (!File.Exists(TemplatePath))
            {
                MessageBox.Show(
                    $"Template file not found:\n{TemplatePath}\n\nPlace xlsched.xlsx next to EmployeeScheduler.exe.",
                    "Template Missing", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var sfd = new SaveFileDialog
            {
                Title = "Export Schedule",
                Filter = "Excel Files|*.xlsx",
                FileName = $"ScheduleExport_{DateTime.Today:yyyy-MM-dd}.xlsx"
            };
            if (sfd.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                ExcelService.Export(_ds, TemplatePath, sfd.FileName);
                ShowInfo($"Exported: {Path.GetFileName(sfd.FileName)}");
            }
            catch (Exception ex) { MessageBox.Show("Error: " + ex.Message); }
        }

        private void DoImport()
        {
            using var ofd = new OpenFileDialog
            {
                Title = "Import Schedule XLSX",
                Filter = "Excel Files|*.xlsx"
            };
            if (ofd.ShowDialog(this) != DialogResult.OK) return;

            var result = ExcelService.Import(_ds, ofd.FileName);
            MessageBox.Show(result.BuildSummary(), result.Success ? "Import Complete" : "Import Failed",
                MessageBoxButtons.OK, result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Error);

            if (result.Success) Refresh_All();
        }

        // ================================================================
        //  HELPERS
        // ================================================================
        private static Button Btn(string text, Color back, int width)
        {
            var b = new Button
            {
                Text = text, Width = width, Height = 30,
                BackColor = back, ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8.5f),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private static DataGridView MakeGrid()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                ReadOnly = true, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false, RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 9f)
            };
            g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(45, 55, 80);
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            g.EnableHeadersVisualStyles = false;
            return g;
        }

        private void ShowInfo(string msg)
            => MessageBox.Show(msg, "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
