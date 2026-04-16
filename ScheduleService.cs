using System;
using System.Collections.Generic;
using System.Linq;

namespace SchedulerApp
{
    /// <summary>Returns schedule data for any date by computing the 14-day cycle offset.</summary>
    public class ScheduleService
    {
        private readonly DataService _ds;

        public ScheduleService(DataService ds) => _ds = ds;

        /// <summary>
        /// Returns a dictionary: ShiftType -> list of employees scheduled on that date.
        /// Excludes employees on PTO. Only includes active employees.
        /// </summary>
        public Dictionary<ShiftType, List<Employee>> GetDaySchedule(DateTime date)
        {
            var result = new Dictionary<ShiftType, List<Employee>>();
            var ptoSet = new HashSet<Guid>(
                _ds.Data.PTORequests
                    .Where(p => date >= p.StartDate.Date && date <= p.EndDate.Date)
                    .Select(p => p.EmployeeId));

            int dayIndex = GetDayIndex(date);

            foreach (var emp in _ds.Data.Employees.Where(e => e.IsActive))
            {
                if (ptoSet.Contains(emp.Id)) continue;
                if (dayIndex >= 0 && dayIndex < 14 && emp.WorkDays[dayIndex])
                {
                    if (!result.ContainsKey(emp.ShiftType))
                        result[emp.ShiftType] = new List<Employee>();
                    result[emp.ShiftType].Add(emp);
                }
            }
            return result;
        }

        public List<Employee> GetPTOEmployees(DateTime date)
        {
            var ids = new HashSet<Guid>(
                _ds.Data.PTORequests
                    .Where(p => date >= p.StartDate.Date && date <= p.EndDate.Date)
                    .Select(p => p.EmployeeId));
            return _ds.Data.Employees.Where(e => ids.Contains(e.Id)).ToList();
        }

        private int GetDayIndex(DateTime date)
        {
            var cycleStart = _ds.Data.ScheduleCycleStart.Date;
            int totalDays  = (int)(date.Date - cycleStart).TotalDays;
            // Which half of the 14-day cycle is this date in? (0 = week 1, 1 = week 2)
            int cycleOffset = ((totalDays % 14) + 14) % 14;
            int weekNumber  = cycleOffset / 7;          // 0 or 1
            int dayOfWeek   = (int)date.DayOfWeek;      // 0=Sun … 4=Thu … 6=Sat
            return weekNumber * 7 + dayOfWeek;
        }

        public int GetMaxSlots(ShiftType st)
        {
            var cfg = _ds.Data.ShiftConfigs.FirstOrDefault(c => c.ShiftType == st);
            return cfg?.MaxSlots ?? 5;
        }
    }
}
