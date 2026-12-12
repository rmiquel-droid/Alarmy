using KSP.Game;
using KSP.Sim.impl;
using UitkForKsp2.API;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alarmy
{
    // The window shown when an alarm fires: Dismiss, or Dismiss and jump to the alarm's vessel.
    public static class AlarmPopup
    {
        public static void Show(Alarm alarm)
        {
            var root = Element.Root();
            root.style.minWidth = 320;
            root.style.paddingTop = 8;
            root.style.paddingBottom = 8;
            root.style.paddingLeft = 8;
            root.style.paddingRight = 8;

            root.Add(Element.Label(text: alarm.Title));
            if (!string.IsNullOrEmpty(alarm.Notes)) root.Add(Element.Label(text: alarm.Notes));

            // The window object only exists after Window.Create, so the buttons reach it through this variable.
            GameObject window = null;

            var dismiss = Element.Button(text: "Dismiss");
            dismiss.clicked += () => Close(alarm, window, jump: false);
            root.Add(dismiss);

            if (!string.IsNullOrEmpty(alarm.VesselId))
            {
                var dismissAndJump = Element.Button(text: "Dismiss and jump to ship");
                dismissAndJump.clicked += () => Close(alarm, window, jump: true);
                root.Add(dismissAndJump);
            }

            root.CenterByDefault();

            var options = WindowOptions.Default;
            options.WindowId = "Alarmy_Alarm_" + alarm.Id;
            window = Window.Create(options, root).gameObject;
        }

        private static void Close(Alarm alarm, GameObject window, bool jump)
        {
            AlarmyPlugin.Manager.Remove(alarm.Id);
            if (jump) JumpToVessel(alarm);
            if (window != null) Object.Destroy(window);
        }

        internal static void JumpToVessel(Alarm alarm)
        {
            var game = GameManager.Instance?.Game;
            if (game == null || !System.Guid.TryParse(alarm.VesselId, out var guid)) return;

            var vessel = game.UniverseModel.FindVesselComponent(new IGGuid(guid));
            if (vessel == null)
            {
                AlarmyPlugin.Log.LogInfo("Alarm vessel no longer exists: " + alarm.VesselId);
                return;
            }
            game.ViewController.SetActiveVehicle(vessel, true, false);
        }
    }
}
