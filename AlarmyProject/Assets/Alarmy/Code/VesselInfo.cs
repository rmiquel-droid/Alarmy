using System;
using System.Linq;
using KSP.Game;
using KSP.Sim.impl;

namespace Alarmy
{
    // A short description of the vessel an alarm belongs to, for the list window.
    public static class VesselInfo
    {
        public static string Describe(GameInstance game, Alarm alarm)
        {
            if (alarm == null) return "Select an alarm to see its vessel.";
            if (!Guid.TryParse(alarm.VesselId, out var guid)) return "No vessel linked to this alarm.";

            var vessel = game.UniverseModel.FindVesselComponent(new IGGuid(guid));
            if (vessel == null) return "Vessel not found. It may have been destroyed or recovered.";

            int crew = game.SessionManager.KerbalRosterManager.GetAllKerbalsInVessel(vessel.GlobalId).Count();
            string body = vessel.mainBody != null ? vessel.mainBody.bodyName : "unknown";
            return vessel.DisplayName + "\nCrew: " + crew + "\n" + vessel.Situation + " (" + body + ")";
        }
    }
}
