using System;

namespace Alarmy
{
    // Saved as numbers, so only ever add new types at the end.
    public enum AlarmType { Manual, Maneuver, Apoapsis, Periapsis, AscendingNode, DescendingNode, SoiChange }

    public enum WarpAction { DoNothing, KillWarp, PauseGame }

    public enum MessageMode { None, Show, ShowIfOtherVessel }

    [Serializable]
    public class Alarm
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Title = "";
        public string Notes = "";
        public AlarmType Type = AlarmType.Manual;

        // Universal time (seconds) of the event itself. The alarm fires MarginSeconds earlier.
        public double EventUT;
        public double MarginSeconds;

        // Global id of the linked vessel, or empty.
        public string VesselId = "";
        public string NodeId = ""; // maneuver alarms: the node whose time this alarm follows

        public WarpAction Warp = WarpAction.KillWarp;
        public MessageMode Message = MessageMode.Show;
        public bool PlaySound;
        public bool DeleteWhenDone;

        public bool Enabled = true;
        public bool Fired;

        public double TriggerUT => EventUT - MarginSeconds;

        // A copy with the same id, so the editor can change it freely and write it back on Apply.
        public Alarm Clone() => (Alarm)MemberwiseClone();
    }
}
