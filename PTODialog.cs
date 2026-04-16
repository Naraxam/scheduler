using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SchedulerApp
{
    public class PTODialog : Form
    {
        public PTORequest Result { get; private set; }

        public PTODialog(List<Employee> employees, PTORequest? existing = null)
        {
            Result = existing != null
                ? new PTORequest
                {
                    Id = existing.Id, EmployeeId = existing.EmployeeId,
                    StartDate = existing.StartDate, EndDate = existing.EndDate,
                    Notes = existing.Notes
                }
                : new PTORequest { StartDate = DateTime.Today, EndDate = DateTime.Today };

            Build(employees);
        }

        private void Build(List<Employee> employees)
        {
            Text = "PTO Request";
            Size = new Size(420, 260);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            var tbl = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12),
                RowCount = 5, ColumnCount = 2
            };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Controls.Add(tbl);

            int r = 0;
            L(tbl, r, "Employee:");
            var cbEmp = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            cbEmp.Items.AddRange(employees.Where(e => e.IsActive).OrderBy(e => e.Name).Cast<object>().ToArray());
            cbEmp.DisplayMember = "Name";
            if (Result.EmployeeId != Guid.Empty)
                cbEmp.SelectedItem = employees.FirstOrDefault(e => e.Id == Result.EmployeeId);
            tbl.Controls.Add(cbEmp, 1, r++);

            L(tbl, r, "Start Date:");
            var dtStart = new DateTimePicker { Dock = DockStyle.Fill, Value = Result.StartDate, Format = DateTimePickerFormat.Short };
            tbl.Controls.Add(dtStart, 1, r++);

            L(tbl, r, "End Date:");
            var dtEnd = new DateTimePicker { Dock = DockStyle.Fill, Value = Result.EndDate, Format = DateTimePickerFormat.Short };
            tbl.Controls.Add(dtEnd, 1, r++);

            L(tbl, r, "Notes:");
            var tbNotes = new TextBox { Dock = DockStyle.Fill, Text = Result.Notes };
            tbl.Controls.Add(tbNotes, 1, r++);

            var btnPanel = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 40, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(6, 6, 6, 0) };
            var btnOk  = new Button { Text = "Save",   Width = 80 };
            var btnCnl = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 80 };
            btnOk.Click += (s, e) =>
            {
                if (cbEmp.SelectedItem is not Employee emp) { MessageBox.Show("Select an employee."); return; }
                if (dtEnd.Value < dtStart.Value) { MessageBox.Show("End date must be >= start date."); return; }
                Result.EmployeeId = emp.Id;
                Result.StartDate  = dtStart.Value.Date;
                Result.EndDate    = dtEnd.Value.Date;
                Result.Notes      = tbNotes.Text.Trim();
                DialogResult = DialogResult.OK;
                Close();
            };
            btnPanel.Controls.Add(btnCnl);
            btnPanel.Controls.Add(btnOk);
            AcceptButton = btnOk;
            CancelButton = btnCnl;
            Controls.Add(btnPanel);
        }

        private void L(TableLayoutPanel tbl, int row, string text)
            => tbl.Controls.Add(new Label { Text = text, Anchor = AnchorStyles.Right, TextAlign = ContentAlignment.MiddleRight }, 0, row);
    }
}
