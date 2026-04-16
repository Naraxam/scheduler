using System;
using System.Drawing;
using System.Windows.Forms;

namespace SchedulerApp
{
    public class EmployeeDialog : Form
    {
        public Employee Result { get; private set; }

        private TextBox _tbName = null!;
        private ComboBox _cbShift = null!;
        private CheckBox[] _dayChecks = new CheckBox[14];

        public EmployeeDialog(Employee? existing = null)
        {
            Result = existing != null
                ? new Employee
                {
                    Id = existing.Id, Name = existing.Name,
                    ShiftType = existing.ShiftType,
                    WorkDays = (bool[])existing.WorkDays.Clone(),
                    IsActive = existing.IsActive
                }
                : new Employee();

            Build();
            Load_Fields();
        }

        private void Build()
        {
            Text = "Employee";
            Size = new Size(560, 440);
            MinimumSize = new Size(500, 400);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            var main = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12),
                RowCount = 10, ColumnCount = 2,
                AutoSize = true
            };
            main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
            main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Controls.Add(main);

            int r = 0;

            // Name
            AddLabel(main, r, "Name:");
            _tbName = new TextBox { Dock = DockStyle.Fill };
            main.Controls.Add(_tbName, 1, r++);

            // Shift
            AddLabel(main, r, "Shift:");
            _cbShift = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            _cbShift.Items.AddRange(ShiftHelper.AllShiftNames());
            main.Controls.Add(_cbShift, 1, r++);

            // 14-day pattern
            var patLabel = new Label { Text = "Work Pattern:", Anchor = AnchorStyles.Right | AnchorStyles.Top, TextAlign = ContentAlignment.TopRight, Padding = new Padding(0, 4, 0, 0) };
            main.Controls.Add(patLabel, 0, r);

            var patPanel = new Panel { Dock = DockStyle.Fill, Height = 130 };

            string[] dayAbbr = { "Su","Mo","Tu","We","Th","Fr","Sa" };

            // Week labels + checkboxes
            var wkLabel1 = new Label { Text = "Week 1:", Left = 0, Top = 8,  Width = 50, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            var wkLabel2 = new Label { Text = "Week 2:", Left = 0, Top = 72, Width = 50, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            patPanel.Controls.Add(wkLabel1);
            patPanel.Controls.Add(wkLabel2);

            for (int d = 0; d < 7; d++)
            {
                int xi = 55 + d * 42;
                patPanel.Controls.Add(new Label { Text = dayAbbr[d], Left = xi, Top = 8,  Width = 30, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 8f) });
                patPanel.Controls.Add(new Label { Text = dayAbbr[d], Left = xi, Top = 72, Width = 30, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 8f) });

                _dayChecks[d]     = new CheckBox { Left = xi + 6, Top = 30, Width = 20 };
                _dayChecks[d + 7] = new CheckBox { Left = xi + 6, Top = 94, Width = 20 };
                patPanel.Controls.Add(_dayChecks[d]);
                patPanel.Controls.Add(_dayChecks[d + 7]);
            }

            main.Controls.Add(patPanel, 1, r++);
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, 130));

            // Active
            AddLabel(main, r, "Active:");
            var cbActive = new CheckBox { Checked = Result.IsActive, Dock = DockStyle.Fill, Tag = "active" };
            main.Controls.Add(cbActive, 1, r++);

            // Buttons
            var btnPanel = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 40, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(6, 6, 6, 0) };
            var btnOk  = new Button { Text = "Save",   DialogResult = DialogResult.OK,     Width = 80 };
            var btnCnl = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 80 };
            btnOk.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(_tbName.Text)) { MessageBox.Show("Name required."); return; }
                Result.Name = _tbName.Text.Trim();
                Result.ShiftType = (ShiftType)_cbShift.SelectedIndex;
                Result.IsActive = cbActive.Checked;
                for (int i = 0; i < 14; i++)
                    Result.WorkDays[i] = _dayChecks[i].Checked;
                DialogResult = DialogResult.OK;
                Close();
            };
            btnPanel.Controls.Add(btnCnl);
            btnPanel.Controls.Add(btnOk);
            AcceptButton = btnOk;
            CancelButton = btnCnl;
            Controls.Add(btnPanel);
        }

        private void AddLabel(TableLayoutPanel tbl, int row, string text)
        {
            tbl.Controls.Add(new Label { Text = text, Anchor = AnchorStyles.Right, TextAlign = ContentAlignment.MiddleRight }, 0, row);
        }

        private void Load_Fields()
        {
            _tbName.Text = Result.Name;
            _cbShift.SelectedIndex = (int)Result.ShiftType;
            for (int i = 0; i < 14; i++)
                _dayChecks[i].Checked = Result.WorkDays[i];
        }    }
}
