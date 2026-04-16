using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Windows.Forms;

namespace SchedulerApp
{
    public static class PrintHelper
    {
        public static void PrintMonth(ScheduleService svc, DateTime month)
            => DoPrint(svc, new[] { month });

        public static void PrintTwoMonths(ScheduleService svc, DateTime month)
            => DoPrint(svc, new[] { month, month.AddMonths(1) });

        private static void DoPrint(ScheduleService svc, DateTime[] months)
        {
            int pageIndex = 0;
            var doc = new PrintDocument();
            doc.DefaultPageSettings.Landscape = true;
            doc.DefaultPageSettings.Margins = new Margins(40, 40, 40, 40);

            doc.PrintPage += (s, e) =>
            {
                if (pageIndex >= months.Length) { e.HasMorePages = false; return; }
                DrawPrintPage(e.Graphics!, e.MarginBounds, svc, months[pageIndex]);
                pageIndex++;
                e.HasMorePages = pageIndex < months.Length;
            };

            using var dlg = new PrintPreviewDialog { Document = doc, WindowState = FormWindowState.Maximized };
            dlg.ShowDialog();
        }

        private static void DrawPrintPage(Graphics g, Rectangle bounds, ScheduleService svc, DateTime month)
        {
            int W = bounds.Width, H = bounds.Height;
            int ox = bounds.Left, oy = bounds.Top;

            using var titleFont = new Font("Arial", 14f, FontStyle.Bold);
            using var hdrFont   = new Font("Arial", 8f,  FontStyle.Bold);
            using var dateFont  = new Font("Arial", 9f,  FontStyle.Bold);
            using var empFont   = new Font("Arial", 6f);
            using var shiftFont = new Font("Arial", 5.5f,FontStyle.Bold);

            string title = month.ToString("MMMM yyyy") + "  —  Schedule";
            g.DrawString(title, titleFont, Brushes.Black, ox, oy);
            int ty = oy + 24;

            string[] dayNames = { "Sun","Mon","Tue","Wed","Thu","Fri","Sat" };
            float colW = W / 7f;
            int hdrH = 18;

            using var hdrBrush = new SolidBrush(Color.FromArgb(45, 55, 80));
            g.FillRectangle(hdrBrush, ox, ty, W, hdrH);
            for (int d = 0; d < 7; d++)
                g.DrawString(dayNames[d], hdrFont, Brushes.White,
                    new RectangleF(ox + d * colW, ty, colW, hdrH),
                    new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
            ty += hdrH;

            var first = new DateTime(month.Year, month.Month, 1);
            int startCol = (int)first.DayOfWeek;
            int daysInMonth = DateTime.DaysInMonth(month.Year, month.Month);
            int rows = (int)Math.Ceiling((startCol + daysInMonth) / 7.0);
            float cellH = (float)(H - ty + oy) / rows;

            using var gridPen  = new Pen(Color.LightGray);
            using var borderPen = new Pen(Color.DimGray, 1.5f);

            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < 7; col++)
                {
                    int dayNum = row * 7 + col - startCol + 1;
                    float x = ox + col * colW;
                    float y = ty + row * cellH;
                    g.DrawRectangle(gridPen, x, y, colW, cellH);

                    if (dayNum < 1 || dayNum > daysInMonth) continue;

                    var date = new DateTime(month.Year, month.Month, dayNum);
                    g.DrawString(dayNum.ToString(), dateFont, Brushes.Black,
                        new RectangleF(x + 1, y + 1, colW - 2, 14),
                        new StringFormat { Alignment = StringAlignment.Far });

                    float cy = y + 15;
                    float cb = y + cellH - 2;
                    var sched = svc.GetDaySchedule(date);
                    foreach (var (st, emps) in sched.OrderBy(k => (int)k.Key))
                    {
                        if (cy + 9 > cb) break;
                        var sc = ShiftHelper.GetShiftColor(st);
                        using var sb = new SolidBrush(Color.FromArgb(160, sc.R, sc.G, sc.B));
                        g.FillRectangle(sb, x + 1, cy, colW - 2, 9);
                        g.DrawString(ShiftHelper.GetShiftName(st), shiftFont, Brushes.DarkSlateGray,
                            new RectangleF(x + 2, cy, colW - 4, 9),
                            new StringFormat { LineAlignment = StringAlignment.Center });
                        cy += 9;
                        foreach (var emp in emps.OrderBy(e => e.Name))
                        {
                            if (cy + 8 > cb) break;
                            g.DrawString(emp.Name, empFont, Brushes.Black,
                                new RectangleF(x + 3, cy, colW - 5, 8),
                                new StringFormat { Trimming = StringTrimming.EllipsisCharacter });
                            cy += 8;
                        }
                    }
                }
            }
            g.DrawRectangle(borderPen, ox, ty, W, rows * cellH);
        }
    }
}
