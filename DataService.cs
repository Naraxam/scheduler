using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SchedulerApp
{
    public class DataService
    {
        private static readonly string DataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "EmployeeScheduler");
        private static readonly string DataPath = Path.Combine(DataFolder, "schedule_data.json");

        private AppData _data;
        public AppData Data => _data;

        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public DataService()
        {
            _data = Load();
            EnsureDefaults();
        }

        private void EnsureDefaults()
        {
            bool changed = false;
            foreach (ShiftType st in Enum.GetValues<ShiftType>())
            {
                if (!_data.ShiftConfigs.Exists(c => c.ShiftType == st))
                {
                    _data.ShiftConfigs.Add(new ShiftSlotConfig { ShiftType = st, MaxSlots = 5 });
                    changed = true;
                }
            }
            if (changed) Save();
        }

        private AppData Load()
        {
            try
            {
                if (File.Exists(DataPath))
                {
                    var json = File.ReadAllText(DataPath);
                    return JsonSerializer.Deserialize<AppData>(json, Options) ?? new AppData();
                }
            }
            catch { }
            return new AppData();
        }

        public void Save()
        {
            Directory.CreateDirectory(DataFolder);
            File.WriteAllText(DataPath, JsonSerializer.Serialize(_data, Options));
        }
    }
}
