using System;
using System.Collections.Generic;
using System.Linq;
using KSP.Game;
using KSP.Sim;
using KSP.Sim.impl;
using KSP.Sim.Maneuver;

namespace Alarmy
{
    // Works out when a vessel event (apoapsis, node, maneuver, ...) happens, as a universal time.
    public static class EventTimes
    {
        public static string Name(AlarmType type)
        {
            switch (type)
            {
                case AlarmType.Maneuver: return "Maneuver";
                case AlarmType.Apoapsis: return "Apoapsis";
                case AlarmType.Periapsis: return "Periapsis";
                case AlarmType.AscendingNode: return "Ascending node";
                case AlarmType.DescendingNode: return "Descending node";
                case AlarmType.SoiChange: return "SOI change";
                default: return "Manual";
            }
        }

        // The vessel's upcoming maneuver nodes, soonest first.
        public static List<ManeuverNodeData> Nodes(VesselComponent vessel, double now)
        {
            var plan = vessel?.SimulationObject?.ManeuverPlan;
            if (plan == null) return new List<ManeuverNodeData>();
            return plan.GetNodes().Where(n => n.Time > now).OrderBy(n => n.Time).ToList();
        }

        // False when the event does not exist, for example no apoapsis on an escape orbit.
        public static bool TryGet(AlarmType type, VesselComponent vessel, double now, ManeuverNodeData node, out double ut)
        {
            ut = 0;
            var orbit = vessel?.Orbit;
            if (orbit == null) return false;

            switch (type)
            {
                case AlarmType.Maneuver:
                    if (node == null) return false;
                    ut = node.Time;
                    return true;
                case AlarmType.Apoapsis:
                    if (orbit.eccentricity >= 1) return false;
                    ut = now + orbit.TimeToAp;
                    break;
                case AlarmType.Periapsis:
                    if (orbit.eccentricity >= 1) return false;
                    ut = now + orbit.TimeToPe;
                    break;
                case AlarmType.AscendingNode:
                case AlarmType.DescendingNode:
                    return TryNode(type == AlarmType.AscendingNode, orbit, now, out ut);
                case AlarmType.SoiChange:
                    // The current patch ends in another body's sphere of influence (or escapes this one).
                    if (orbit.PatchEndTransition != PatchTransitionType.Encounter && orbit.PatchEndTransition != PatchTransitionType.Escape) return false;
                    ut = orbit.EndUT;
                    break;
                default:
                    return false;
            }
            return !double.IsNaN(ut) && !double.IsInfinity(ut) && ut > now;
        }

        // The orbit crosses the equator at true anomaly -w (going up) and 180 degrees - w (going down),
        // where w is the argument of periapsis. Convert that to a time after the next periapsis.
        private static bool TryNode(bool ascending, IKeplerPatch orbit, double now, out double ut)
        {
            ut = 0;
            double e = orbit.eccentricity;
            if (e >= 1 || orbit.period <= 0) return false;

            double trueAnomaly = ascending ? -orbit.argumentOfPeriapsis : Math.PI - orbit.argumentOfPeriapsis;
            double eccentric = 2 * Math.Atan2(Math.Sqrt(1 - e) * Math.Sin(trueAnomaly / 2), Math.Sqrt(1 + e) * Math.Cos(trueAnomaly / 2));
            double meanAnomaly = eccentric - e * Math.Sin(eccentric);

            double afterPeriapsis = meanAnomaly / (2 * Math.PI) * orbit.period;
            double fromNow = orbit.TimeToPe + afterPeriapsis;
            fromNow -= Math.Floor(fromNow / orbit.period) * orbit.period;

            ut = now + fromNow;
            return !double.IsNaN(ut) && !double.IsInfinity(ut);
        }

        // Maneuver alarms follow their node: if the player drags it, the alarm moves with it.
        public static void SyncManeuverAlarms(GameInstance game, AlarmManager manager)
        {
            foreach (var alarm in manager.Alarms)
            {
                if (alarm.Type != AlarmType.Maneuver || alarm.Fired) continue;
                if (!Guid.TryParse(alarm.VesselId, out var vesselGuid) || !Guid.TryParse(alarm.NodeId, out var nodeGuid)) continue;

                var vessel = game.UniverseModel.FindVesselComponent(new IGGuid(vesselGuid));
                var plan = vessel?.SimulationObject?.ManeuverPlan;
                if (plan != null && plan.TryGetNode(nodeGuid, out var node)) alarm.EventUT = node.Time;
            }
        }
    }
}
