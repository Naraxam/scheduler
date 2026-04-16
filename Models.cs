using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace SchedulerApp
{
    public enum ShiftType
    {
        FirstShift  = 0,
        SecondShift = 1,
        ThirdShift  = 2,
        DayShift    = 3,
        NightShift  = 4
    }

    public static class ShiftHelper
    {
        public static string GetShiftName(ShiftType shift) => shift switch
        {
            ShiftType.FirstShift  => "1st Shift",
            ShiftType.SecondShift => "2nd Shift",
            ShiftType.ThirdShift  => "3rd Shift",
            ShiftType.DayShift    => "Day Shift",
            ShiftType.NightShift  => "Night Shift",
            _                     => "Unknown"
        };

        public static Color GetShiftColor(ShiftType shift) => shift switch
        {
            ShiftType.FirstShift  => Color.FromArgb(190, 225, 255),
            ShiftType.SecondShift => Color.FromArgb(190, 240, 190),
            ShiftType.ThirdShift  => Color.FromArgb(255, 255, 175),
            ShiftType.DayShift    => Color.FromArgb(255, 215, 175),
            ShiftType.NightShift  => Color.FromArgb(215, 190, 255),
            _                     => Color.White
        };

        public static string[] AllShiftNames() =>
            new[] { "1st Shift", "2nd Shift", "3rd Shift", "Day Shift", "Night Shift" };
    }

    public class Employee
    {
        public Guid      Id        { get; set; } = Guid.NewGuid();
        public string    Name      { get; set; } = string.Empty;
        public ShiftType ShiftType { get; set; } = ShiftType.FirstShift;
        // 14-day pattern: index 0-6 = Week1 Sun-Sat, 7-13 = Week2 Sun-Sat
        public bool[]    WorkDays  { get; set; } = new bool[14];
        public bool      IsActive  { get; set; } = true;

        public string GetShiftDisplay() => ShiftHelper.GetShiftName(ShiftType);

        public string GetPatternSummary()
        {
            var w1 = string.Join("", WorkDays[..7].Select((b, i) => b ? "SMTWTFS"[i].ToString() : ""));
            var w2 = string.Join("", WorkDays[7..].Select((b, i) => b ? "SMTWTFS"[i].ToString() : ""));
            return $"W1:{(w1.Length > 0 ? w1 : "–")}  W2:{(w2.Length > 0 ? w2 : "–")}";
        }
    }

    public class PTORequest
    {
        public Guid     Id         { get; set; } = Guid.NewGuid();
        public Guid     EmployeeId { get; set; }
        public DateTime StartDate  { get; set; }
        public DateTime EndDate    { get; set; }
        public string   Notes      { get; set; } = string.Empty;
    }

    public class ShiftSlotConfig
    {
        public ShiftType ShiftType { get; set; }
        public int MaxSlots { get; set; } = 5;
    }

    public class AppData
    {
        public List<Employee>       Employees      { get; set; } = new();
        public List<PTORequest>     PTORequests    { get; set; } = new();
        public List<ShiftSlotConfig> ShiftConfigs  { get; set; } = new();
        public DateTime ScheduleCycleStart          { get; set; } = DateTime.Today;
    }
}
