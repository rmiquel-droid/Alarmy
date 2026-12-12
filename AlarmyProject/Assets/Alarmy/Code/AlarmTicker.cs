using KSP.Game;
using UnityEngine;

namespace Alarmy
{
    // GeneralMod has no per-frame update, so the plugin adds this component while a campaign is loaded.
    // Unity calls Update() once per frame.
    public class AlarmTicker : MonoBehaviour
    {
        [System.NonSerialized] public AlarmManager Manager;

        private readonly MarkerAlarmButton _markerButton = new MarkerAlarmButton();

        private void OnDestroy()
        {
            _markerButton.Dispose();
            AlarmSound.Dispose();
        }

        private void Update()
        {
            var game = GameManager.Instance?.Game;
            if (game?.UniverseModel == null) return;

            _markerButton.Update();

            EventTimes.SyncManeuverAlarms(game, Manager);

            foreach (var alarm in Manager.CheckDue(game.UniverseModel.UniverseTime))
            {
                AlarmyPlugin.Log.LogInfo("Alarm due: " + alarm.Title);
                ApplyWarpAction(game, alarm);
                if (alarm.PlaySound) AlarmSound.Play();
                if (ShouldShowMessage(game, alarm)) AlarmPopup.Show(alarm);
                if (alarm.DeleteWhenDone) Manager.Remove(alarm.Id); // the popup, if shown, keeps its own copy of the reference
            }
        }

        private static void ApplyWarpAction(GameInstance game, Alarm alarm)
        {
            var view = game.ViewController;
            if (view == null) return;

            if (alarm.Warp != WarpAction.DoNothing) view.TimeWarp?.StopTimeWarp(true);
            // SetPause is the game's real pause. TimeWarp.SetIsPaused only broadcasts a flag and did not pause.
            if (alarm.Warp == WarpAction.PauseGame) view.SetPause(true);
        }

        private static bool ShouldShowMessage(GameInstance game, Alarm alarm)
        {
            if (alarm.Message == MessageMode.None) return false;
            if (alarm.Message == MessageMode.Show) return true;

            // ShowIfOtherVessel: skip the message while the alarm's own vessel is the active one.
            var active = game.ViewController?.GetActiveSimVessel(true);
            return active == null || active.GlobalId.Guid.ToString("N") != alarm.VesselId;
        }
    }
}
