using System;
using System.Collections.Generic;

namespace Alarmy
{
    // Holds the alarms and decides which ones are due. No game or Unity references on purpose,
    // so the logic can be checked on its own.
    public class AlarmManager
    {
        public readonly List<Alarm> Alarms = new List<Alarm>();

        public void Add(Alarm alarm) => Alarms.Add(alarm);

        public bool Remove(string id) => Alarms.RemoveAll(a => a.Id == id) > 0;

        // Returns the alarms that became due at this universal time. Time warp can jump past an
        // alarm's time, so the test is "reached or passed", and each alarm fires once.
        public List<Alarm> CheckDue(double universalTime)
        {
            var due = new List<Alarm>();
            foreach (var alarm in Alarms)
            {
                // A revert or quickload can put a fired alarm back in the future: arm it again.
                if (alarm.Fired && universalTime < alarm.TriggerUT) alarm.Fired = false;

                if (alarm.Enabled && !alarm.Fired && universalTime >= alarm.TriggerUT)
                {
                    alarm.Fired = true;
                    due.Add(alarm);
                }
            }
            return due;
        }
    }

    // Small self-check, run once when the mod starts. Throws if the firing rules break.
    internal static class AlarmManagerChecks
    {
        public static void Run()
        {
            var manager = new AlarmManager();
            var alarm = new Alarm { EventUT = 100, MarginSeconds = 10 };
            manager.Add(alarm);

            Check(manager.CheckDue(89).Count == 0, "not due before event minus margin");
            Check(manager.CheckDue(5000).Count == 1, "due after warp jumped past the time");
            Check(manager.CheckDue(5001).Count == 0, "fires only once");
            Check(manager.CheckDue(50).Count == 0 && !alarm.Fired, "a revert re-arms the alarm");
            Check(manager.CheckDue(95).Count == 1, "fires again after the revert");

            alarm.Enabled = false;
            alarm.Fired = false;
            Check(manager.CheckDue(5000).Count == 0, "a disabled alarm never fires");
        }

        private static void Check(bool condition, string what)
        {
            if (!condition) throw new InvalidOperationException("Alarmy self-check failed: " + what);
        }
    }
}
