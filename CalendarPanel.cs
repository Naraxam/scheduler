using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

namespace SchedulerApp
{
    /// <summary>
    /// Custom-drawn monthly calendar panel.
    /// Day cells are FIXED size — the panel scrolls rather than cells shrinking.
    /// </summary>
    public class CalendarPanel : Panel
    {
        private readonly ScheduleService _svc;
        private readonly DataService _ds;

        private int _year;
        private int _month;

        // ── Fixed cell dimensions (the key change) ────────────────────
        private const int HeaderH   = 28;   // day-name header row
        private const int CellW     = 160;  // fixed column width (overridden by panel width / 7 if larger)
        private const int CellH     = 180;  // FIXED row height — no dynamic sizing
        private const int DateNumH  = 22;
        private const int ShiftBarH = 14;
        private const int EmpLineH  = 12;
        private const int ShiftGap  = 2;

        public CalendarPanel(ScheduleService svc, DataService ds)
        {
            _svc = svc;
            _ds  = ds;
            _year  = DateTime.Today.Year;
            _month = DateTime.Today.Month;
            DoubleBuffered = true;
            BackColor = Color.White;
        }

        public void SetMonth(int year, int month)
        {
            _year  = year;
            _month = month;
        }

        /// <summary>Recalculates total height and triggers repaint.</summary>
        public void UpdateLayout()
        {
            if (Width <= 0) return;
            int rows  = GetWeekRows();
            Height = HeaderH + rows * CellH + 4;
            Invalidate();
        }

        private int GetWeekRows()
        {
            var first    = new DateTime(_year, _month, 1);
            int startCol = (int)first.DayOfWeek;   // 0=Sun
            int days     = DateTime.DaysInMonth(_year, _month);
            return (int)Math.Ceiling((startCol + days) / 7.0);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Width <= 10) return;
            DrawCalendar(e.Graphics);
        }

        public void DrawCalendar(Graphics g)
        {
            g.SmoothingMode      = SmoothingMode.AntiAlias;
            g.TextRenderingHint  = TextRenderingHint.ClearTypeGridFit;

            int W      = Width;
            float colW = (float)W / 7f;
            int rows   = GetWeekRows();
            int cellH  = CellH;   // FIXED

            using var hdrFont   = new Font("Segoe UI", 9f,  FontStyle.Bold);
            using var dateFont  = new Font("Segoe UI", 10f, FontStyle.Bold);
            using var shiftFont = new Font("Segoe UI", 6.5f,FontStyle.Bold);
            using var empFont   = new Font("Segoe UI", 7.5f);
            using var gridPen   = new Pen(Color.FromArgb(180, 180, 180), 1f);
            using var borderPen = new Pen(Color.FromArgb(80, 80, 100),  1.5f);
            using var todayPen  = new Pen(Color.DodgerBlue, 2f);

            // ── Day-name header ───────────────────────────────────────
            string[] dayNames = { "Sunday","Monday","Tuesday","Wednesday","Thursday","Friday","Saturday" };
            using var hdrBrush = new SolidBrush(Color.FromArgb(45, 55, 80));
            g.FillRectangle(hdrBrush, 0, 0, W, HeaderH);
            for (int d = 0; d < 7; d++)
            {
                var hRect = new RectangleF(d * colW, 0, colW, HeaderH);
                g.DrawString(dayNames[d], hdrFont, Brushes.White, hRect,
                    new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
                if (d > 0) g.DrawLine(new Pen(Color.FromArgb(80, 255, 255, 255), 1f),
                    d * colW, 2, d * colW, HeaderH - 2);
            }

            // ── Cells ─────────────────────────────────────────────────
            var first    = new DateTime(_year, _month, 1);
            int startCol = (int)first.DayOfWeek;
            int daysInMonth = DateTime.DaysInMonth(_year, _month);

            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < 7; col++)
                {
                    int dayNum = row * 7 + col - startCol + 1;
                    float x = col * colW;
                    float y = HeaderH + row * cellH;
                    var cellRect = new RectangleF(x, y, colW, cellH);

                    // Background
                    bool isWeekend = col == 0 || col == 6;
                    Color bg = isWeekend ? Color.FromArgb(248, 248, 252) : Color.White;

                    if (dayNum < 1 || dayNum > daysInMonth)
                        bg = Color.FromArgb(240, 240, 244);

                    using (var bgBrush = new SolidBrush(bg))
                        g.FillRectangle(bgBrush, cellRect);

                    // Grid lines
                    g.DrawRectangle(gridPen, cellRect.X, cellRect.Y, cellRect.Width, cellRect.Height);

                    if (dayNum < 1 || dayNum > daysInMonth) continue;

                    var date = new DateTime(_year, _month, dayNum);
                    bool isToday = date == DateTime.Today;

                    // Today highlight border
                    if (isToday)
                        g.DrawRectangle(todayPen, cellRect.X + 1, cellRect.Y + 1, cellRect.Width - 2, cellRect.Height - 2);

                    // Date number
                    using var dateBg = new SolidBrush(isToday ? Color.DodgerBlue : Color.FromArgb(235, 238, 248));
                    g.FillRectangle(dateBg, x + 1, y + 1, colW - 2, DateNumH);
                    using var dateFg = new SolidBrush(isToday ? Color.White : Color.FromArgb(30, 30, 60));
                    g.DrawString(dayNum.ToString(), dateFont, dateFg,
                        new RectangleF(x + 2, y + 1, colW - 4, DateNumH),
                        new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center });

                    // PTO badge
                    var ptoList = _svc.GetPTOEmployees(date);
                    if (ptoList.Count > 0)
                    {
                        string ptoBadge = $"🏖 {ptoList.Count} PTO";
                        g.DrawString(ptoBadge, new Font("Segoe UI", 6.5f), Brushes.DarkSlateGray,
                            new RectangleF(x + 2, y + 1, colW - 32, DateNumH),
                            new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center });
                    }

                    // Scheduled employees grouped by shift
                    var sched = _svc.GetDaySchedule(date);
                    float contentY = y + DateNumH + 3;
                    float contentBottom = y + cellH - 3;

                    foreach (var (shiftType, emps) in sched.OrderBy(kv => (int)kv.Key))
                    {
                        if (contentY + ShiftBarH > contentBottom) break;

                        // Shift bar
                        var shiftColor = ShiftHelper.GetShiftColor(shiftType);
                        using var shiftBrush = new SolidBrush(Color.FromArgb(200, shiftColor.R, shiftColor.G, shiftColor.B));
                        g.FillRectangle(shiftBrush, x + 2, contentY, colW - 4, ShiftBarH);
                        int maxSlots = _svc.GetMaxSlots(shiftType);
                        string shiftLabel = $"{ShiftHelper.GetShiftName(shiftType)}  {emps.Count}/{maxSlots}";
                        bool understaffed = emps.Count < maxSlots;
                        g.DrawString(shiftLabel, shiftFont,
                            understaffed ? Brushes.DarkRed : Brushes.DarkGreen,
                            new RectangleF(x + 3, contentY, colW - 6, ShiftBarH),
                            new StringFormat { LineAlignment = StringAlignment.Center });
                        contentY += ShiftBarH + ShiftGap;

                        // Employee names
                        foreach (var emp in emps.OrderBy(e => e.Name))
                        {
                            if (contentY + EmpLineH > contentBottom) break;
                            g.DrawString("  " + emp.Name, empFont, Brushes.Black,
                                new RectangleF(x + 3, contentY, colW - 6, EmpLineH),
                                new StringFormat { Trimming = StringTrimming.EllipsisCharacter });
                            contentY += EmpLineH;
                        }
                        contentY += ShiftGap;
                    }
                }
            }

            // Outer border
            g.DrawRectangle(borderPen, 0, 0, W - 1, HeaderH + rows * cellH);
        }
    }
}
