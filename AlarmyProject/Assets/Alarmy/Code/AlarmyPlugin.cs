using KSP.Game;
using SpaceWarp2.API.Mods;
using SpaceWarp2.UI.API.Appbar;
using UnityEngine;
namespace Alarmy
{
    /* Extend KerbalMod instead if you need the MonoBehaviour update loop/references to game stuff like SW 1.x mods */
    public class AlarmyPlugin : GeneralMod
    {
        public static SpaceWarp2.API.Logging.ILogger Log;
        public static readonly AlarmManager Manager = new AlarmManager();

        public const string AppButtonId = "BTN-AlarmyAlarmClock";

        private GameObject _ticker;

        public override void OnPreInitialized() {
            /*
                Code that runs before addressables/assets are loaded goes here
                This is where you want to register loading actions or other such things 
            */
        }

        public override void OnInitialized() {
            /*
                Code that runs after addressables/assets are loaded goes here
                You are also generally free to interact with game code here
            */
            Log = SWLogger;
            AlarmManagerChecks.Run();
            Log.LogInfo("Alarmy self-check passed");

            AlarmSaveData.Register(Manager);
            Appbar.RegisterAppButton("Alarm Clock", AppButtonId, ClockIcon.Create(), AlarmClockWindow.SetOpen);
        }

        public override void OnCampaignLoaded()
        {
            // The alarm list is filled by the save system (AlarmSaveData), so it is not touched here.
            _ticker = new GameObject("AlarmyTicker");
            Object.DontDestroyOnLoad(_ticker);
            _ticker.AddComponent<AlarmTicker>().Manager = Manager;
            Log.LogInfo("Alarmy ticker started");
        }

        public override void OnCampaignUnloading()
        {
            AlarmClockWindow.SetOpen(false);
            AlarmEditorWindow.Close();
            if (_ticker != null) Object.Destroy(_ticker);
            Manager.Alarms.Clear(); // the next campaign loads its own
        }

        public override void OnPostInitialized() {
            /*
                Code that runs after all mods have been initialized goes here
            */
        }
    }
}