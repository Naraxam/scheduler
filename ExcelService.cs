using System;
using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;

namespace SchedulerApp
{
    /// <summary>
    /// Opens xlsched.xlsx as a template and writes ONLY to:
    ///   Roster  — col A = Employee Name, col B = Shift  (data from row 3, rows 1-2 are headers)
    ///   PTO     — col A = Employee Name, col B = Date   (data from row 2, one row per calendar date)
    /// All other sheets (April–December, etc.) and their formulas are untouched.
    /// </summary>
    public static class ExcelService
    {
        private const string SH_ROSTER = "Roster";
        private const string SH_PTO    = "PTO";

        // Roster data starts at row 3 (rows 1-2 are headers)
        private const int ROSTER_DATA_START = 3;
        // PTO data starts at row 2 (row 1 is header)
        private const int PTO_DATA_START = 2;

        // ================================================================
        //  EXPORT — load template, write Roster + PTO, save to new path
        // ================================================================
        public static void Export(DataService ds, string templatePath, string savePath)
        {
            using var wb = new XLWorkbook(templatePath);

            WriteRoster(wb, ds);
            WritePTO(wb, ds);

            wb.SaveAs(savePath);
        }

        // ================================================================
        //  CREATE NEW — identical to Export
        // ================================================================
        public static void CreateNew(DataService ds, string templatePath, string savePath)
            => Export(ds, templatePath, savePath);

        // ── Roster: col A = Name, col B = Shift, from row 3 ──────────
        private static void WriteRoster(XLWorkbook wb, DataService ds)
        {
            if (!wb.TryGetWorksheet(SH_ROSTER, out var ws)) return;

            // Clear any existing data rows (keep header rows 1 & 2)
            int lastUsed = ws.LastRowUsed()?.RowNumber() ?? ROSTER_DATA_START;
            for (int r = ROSTER_DATA_START; r <= lastUsed; r++)
                for (int c = 1; c <= 16; c++)
                    ws.Cell(r, c).Value = Blank.Value;

            // Write employees sorted by name
            int row = ROSTER_DATA_START;
            foreach (var emp in ds.Data.Employees.Where(e => e.IsActive).OrderBy(e => e.Name))
            {
                ws.Cell(row, 1).Value = emp.Name;
                ws.Cell(row, 2).Value = ShiftHelper.GetShiftName(emp.ShiftType);
                // Columns C-P (3-16) = 14 work days, TRUE/FALSE
                for (int d = 0; d < 14; d++)
                    ws.Cell(row, 3 + d).Value = emp.WorkDays[d];
                row++;
            }
        }

        // ── PTO: col A = Employee Name, col B = Date, from row 2 ─────
        // One row per calendar date (ranges are expanded)
        private static void WritePTO(XLWorkbook wb, DataService ds)
        {
            if (!wb.TryGetWorksheet(SH_PTO, out var ws)) return;

            // Clear existing data rows (keep header row 1)
            int lastUsed = ws.LastRowUsed()?.RowNumber() ?? PTO_DATA_START;
            for (int r = PTO_DATA_START; r <= lastUsed; r++)
            {
                ws.Cell(r, 1).Value = Blank.Value;
                ws.Cell(r, 2).Value = Blank.Value;
            }

            var empMap = ds.Data.Employees.ToDictionary(e => e.Id);

            // Expand each PTO request into individual dates, sorted by date then name
            var rows = new List<(string name, DateTime date)>();
            foreach (var pto in ds.Data.PTORequests)
            {
                if (!empMap.TryGetValue(pto.EmployeeId, out var emp)) continue;
                for (var d = pto.StartDate.Date; d <= pto.EndDate.Date; d = d.AddDays(1))
                    rows.Add((emp.Name, d));
            }
            rows.Sort((a, b) => a.date != b.date ? a.date.CompareTo(b.date) : string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));

            int row = PTO_DATA_START;
            foreach (var (name, date) in rows)
            {
                ws.Cell(row, 1).Value = name;
                ws.Cell(row, 2).Value = date.ToString("MM/dd/yyyy");
                row++;
            }
        }

        // ================================================================
        //  IMPORT — read Roster and PTO back into AppData
        // ================================================================
        public static ImportResult Import(DataService ds, string path)
        {
            var result = new ImportResult();
            try
            {
                using var wb = new XLWorkbook(path);

                if (!wb.TryGetWorksheet(SH_ROSTER, out var rosterWs))
                {
                    result.Errors.Add($"No '{SH_ROSTER}' sheet found.");
                    result.Success = false;
                    return result;
                }

                // Read employees from col A (name) and col B (shift), starting row 3
                int added = 0, updated = 0;
                int lastRosterRow = rosterWs.LastRowUsed()?.RowNumber() ?? ROSTER_DATA_START - 1;
                for (int r = ROSTER_DATA_START; r <= lastRosterRow; r++)
                {
                    string name = rosterWs.Cell(r, 1).GetString().Trim();
                    if (string.IsNullOrWhiteSpace(name)) continue;

                    string shiftStr = rosterWs.Cell(r, 2).GetString().Trim();
                    var shiftType = ShiftHelper.AllShiftNames()
                        .Select((n, i) => (n, i))
                        .FirstOrDefault(x => x.n.Equals(shiftStr, StringComparison.OrdinalIgnoreCase))
                        is { i: var idx } ? (ShiftType)idx : ShiftType.FirstShift;

                    var existing = ds.Data.Employees.FirstOrDefault(
                        e => e.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

                    if (existing != null)
                    {
                        existing.ShiftType = shiftType;
                        for (int d = 0; d < 14; d++)
                        {
                            string v = rosterWs.Cell(r, 3 + d).GetString().Trim().ToUpperInvariant();
                            existing.WorkDays[d] = v == "TRUE";
                        }
                        updated++;
                    }
                    else
                    {
                        var newEmp = new Employee { Name = name, ShiftType = shiftType };
                        for (int d = 0; d < 14; d++)
                        {
                            string v = rosterWs.Cell(r, 3 + d).GetString().Trim().ToUpperInvariant();
                            newEmp.WorkDays[d] = v == "TRUE";
                        }
                        ds.Data.Employees.Add(newEmp);
                        added++;
                    }
                }
                result.Info.Add($"Roster: {added} added, {updated} updated.");

                // Read PTO from col A (name) and col B (date), starting row 2
                if (wb.TryGetWorksheet(SH_PTO, out var ptoWs))
                {
                    int ptoAdded = 0;
                    int lastPtoRow = ptoWs.LastRowUsed()?.RowNumber() ?? PTO_DATA_START - 1;

                    // Group consecutive dates per employee into ranges
                    var ptoEntries = new List<(string name, DateTime date)>();
                    for (int r = PTO_DATA_START; r <= lastPtoRow; r++)
                    {
                        string name = ptoWs.Cell(r, 1).GetString().Trim();
                        string dateStr = ptoWs.Cell(r, 2).GetString().Trim();
                        if (string.IsNullOrWhiteSpace(name)) continue;
                        if (!DateTime.TryParse(dateStr, out var date)) continue;
                        ptoEntries.Add((name, date.Date));
                    }

                    // Collapse into ranges and add as PTORequests
                    foreach (var grp in ptoEntries.GroupBy(x => x.name))
                    {
                        var emp = ds.Data.Employees.FirstOrDefault(
                            e => e.Name.Equals(grp.Key, StringComparison.OrdinalIgnoreCase));
                        if (emp == null) continue;

                        var dates = grp.Select(x => x.date).OrderBy(d => d).ToList();
                        DateTime rangeStart = dates[0], rangeEnd = dates[0];
                        for (int i = 1; i < dates.Count; i++)
                        {
                            if ((dates[i] - rangeEnd).TotalDays <= 1)
                                rangeEnd = dates[i];
                            else
                            {
                                if (!ds.Data.PTORequests.Any(p => p.EmployeeId == emp.Id
                                    && p.StartDate == rangeStart && p.EndDate == rangeEnd))
                                {
                                    ds.Data.PTORequests.Add(new PTORequest
                                        { EmployeeId = emp.Id, StartDate = rangeStart, EndDate = rangeEnd });
                                    ptoAdded++;
                                }
                                rangeStart = rangeEnd = dates[i];
                            }
                        }
                        if (!ds.Data.PTORequests.Any(p => p.EmployeeId == emp.Id
                            && p.StartDate == rangeStart && p.EndDate == rangeEnd))
                        {
                            ds.Data.PTORequests.Add(new PTORequest
                                { EmployeeId = emp.Id, StartDate = rangeStart, EndDate = rangeEnd });
                            ptoAdded++;
                        }
                    }
                    result.Info.Add($"PTO: {ptoAdded} records added.");
                }

                ds.Save();
                result.Success = true;
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Exception: {ex.Message}");
                result.Success = false;
            }
            return result;
        }
    }

    public class ImportResult
    {
        public bool         Success  { get; set; }
        public List<string> Info     { get; } = new();
        public List<string> Warnings { get; } = new();
        public List<string> Errors   { get; } = new();

        public string BuildSummary()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine(Success ? "✅ Import completed successfully.\n" : "❌ Import failed.\n");
            foreach (var s in Info)     sb.AppendLine("ℹ  " + s);
            foreach (var s in Warnings) sb.AppendLine("⚠  " + s);
            foreach (var s in Errors)   sb.AppendLine("🛑 " + s);
            return sb.ToString().Trim();
        }
    }
}
