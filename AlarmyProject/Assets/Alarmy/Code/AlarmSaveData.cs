using System.Collections.Generic;
using SpaceWarp2.API.Backend.SaveGameManager;
using SpaceWarp2.API.SaveGameManager;

namespace Alarmy
{
    // What gets written into the save file: just the alarm list.
    public class AlarmSaveData
    {
        public List<Alarm> Alarms = new List<Alarm>();

        private const string SaveId = "Alarmy.Alarms";

        // The game fills this object in place on load and reads it on save, so the live list is copied in and out.
        public static void Register(AlarmManager manager)
        {
            ModSaves.UnRegisterSaveLoadGameData(SaveId, PersistenceKind.PerSave); // safe if not registered; avoids a duplicate error on editor re-runs
            ModSaves.RegisterSaveLoadGameData<AlarmSaveData>(
                SaveId,
                onSave: data =>
                {
                    data.Alarms = new List<Alarm>(manager.Alarms);
                    AlarmyPlugin.Log.LogInfo("Alarmy saved " + data.Alarms.Count + " alarm(s)");
                },
                onLoad: data =>
                {
                    manager.Alarms.Clear();
                    if (data.Alarms != null) manager.Alarms.AddRange(data.Alarms);
                    AlarmyPlugin.Log.LogInfo("Alarmy loaded " + manager.Alarms.Count + " alarm(s)");
                },
                onNew: _ =>
                {
                    manager.Alarms.Clear();
                    return new AlarmSaveData();
                },
                persistenceKind: PersistenceKind.PerSave);
        }
    }
}
