using System.Collections.Generic;
using System.Linq;
using KSP.Game;
using KSP.Sim.impl;
using UitkForKsp2.API;
using UitkForKsp2.Controls;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alarmy
{
    // The main "Alarm Clock" window: the list of alarms, filters, and the buttons below it.
    public static class AlarmClockWindow
    {
        private static GameObject _window;
        private static ScrollView _list;
        private static Label _clock;
        private static Label _info;
        private static ToggleChip _activeOnly;
        private static ToggleChip _vesselOnly;
        private static Button _edit;
        private static Button _switchTo;
        private static Button _warpNext;

        private static string _selectedId = "";
        private static string _drawnState = "";
        private static readonly Dictionary<string, Label> RemainingLabels = new Dictionary<string, Label>();

        public static void SetOpen(bool open)
        {
            if (open && _window == null) Create();
            else if (!open && _window != null)
            {
                Object.Destroy(_window);
                _window = null;
                // Switch the app bar button's light off, or the next click on it would just toggle it back on.
                SetAppButtonOff();
            }
        }

        // AppbarBackend is internal to the game, so it is reached by reflection. If the game changes it, the light just stays as before.
        private static void SetAppButtonOff()
        {
            try
            {
                const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic
                    | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
                var type = System.Type.GetType("Redux.UI.AppBar.AppbarBackend, Ksp2Redux");
                var instance = type?.GetProperty("Instance", all)?.GetValue(null);
                type?.GetMethod("SetFlightButtonState", all)?.Invoke(instance, new object[] { AlarmyPlugin.AppButtonId, false });
            }
            catch (System.Exception e)
            {
                AlarmyPlugin.Log.LogWarning("Alarmy could not reset the app bar button: " + e.Message);
            }
        }

        private static void Create()
        {
            var shell = new AppShell { Title = "Alarm Clock" };
            shell.style.width = 480;
            shell.style.height = 440;
            shell.CloseClicked += () => SetOpen(false);

            var body = GameUi.Body();
            body.style.flexGrow = 1; // takes the extra space when the window is resized
            shell.Add(body);

            _list = new ScrollView();
            _list.style.flexGrow = 1;
            _list.style.minHeight = 100;
            body.Add(_list);

            _activeOnly = new ToggleChip("Active alarms only");
            _vesselOnly = new ToggleChip("Active vessel only");
            _activeOnly.ValueChanged += _ => Refresh(true);
            _vesselOnly.ValueChanged += _ => Refresh(true);
            var filters = new VisualElement();
            filters.style.flexDirection = FlexDirection.Row;
            filters.style.marginTop = 8;
            filters.Add(_activeOnly);
            filters.Add(_vesselOnly);
            body.Add(filters);

            _info = GameUi.WrappedLabel();
            _info.style.minHeight = 64;
            _info.style.marginTop = 10;
            _info.style.paddingLeft = 4;
            body.Add(_info);

            _clock = new Label();
            _clock.style.marginTop = 4;
            _clock.style.marginBottom = 6;
            _clock.style.paddingLeft = 4;
            body.Add(_clock);

            var actions = new VisualElement();
            actions.AddToClassList("oab-window-actions");
            shell.Add(actions);

            _edit = GameUi.ActionButton("Edit", () => AlarmEditorWindow.Open(SelectedAlarm()));
            actions.Add(_edit);
            _switchTo = GameUi.ActionButton("Switch To", SwitchToSelected);
            actions.Add(_switchTo);
            _warpNext = GameUi.ActionButton("Warp Next", WarpToNext);
            actions.Add(_warpNext);
            actions.Add(GameUi.ActionButton("Create Alarm", () => AlarmEditorWindow.Open(null)));

            _window = GameUi.Show(shell, "Alarmy_AlarmClock", resizable: true, minWidth: 420, minHeight: 360);

            _drawnState = "";
            shell.schedule.Execute(() => Refresh(false)).Every(500);
            Refresh(true);
        }

        // Redraws the list at once, for example after an alarm was created or edited.
        internal static void RefreshNow() => Refresh(true);

        // Updates the clock and remaining times every call, and redraws the rows when the list changed.
        private static void Refresh(bool force)
        {
            var game = GameManager.Instance?.Game;
            if (_window == null || game?.UniverseModel == null) return;

            double now = game.UniverseModel.UniverseTime;
            _clock.text = TimeText.Date(now);

            var activeVessel = game.ViewController?.GetActiveSimVessel(true);
            string activeVesselId = activeVessel?.GlobalId.Guid.ToString("N") ?? "";

            var visible = AlarmyPlugin.Manager.Alarms
                .Where(a => !_activeOnly.Value || !a.Fired)
                .Where(a => !_vesselOnly.Value || a.VesselId == activeVesselId)
                .OrderBy(a => a.TriggerUT)
                .ToList();

            string state = string.Join(",", visible.Select(a => a.Id)) + "|" + _selectedId;
            if (force || state != _drawnState)
            {
                _drawnState = state;
                Redraw(visible);
            }

            foreach (var alarm in visible)
            {
                if (RemainingLabels.TryGetValue(alarm.Id, out var label)) label.text = TimeText.Remaining(alarm.TriggerUT - now);
            }

            _info.text = VesselInfo.Describe(game, SelectedAlarm());
            _edit.SetEnabled(SelectedAlarm() != null);
            _switchTo.SetEnabled(SelectedAlarm() != null);
            _warpNext.SetEnabled(NextAlarm(now) != null);
        }

        private static void Redraw(List<Alarm> visible)
        {
            _list.Clear();
            RemainingLabels.Clear();

            if (visible.Count == 0) _list.Add(new Label("No alarms"));

            foreach (var alarm in visible)
            {
                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                row.style.alignItems = Align.Center;
                if (alarm.Id == _selectedId) row.style.backgroundColor = new Color(1f, 1f, 1f, 0.12f);

                string id = alarm.Id;
                row.RegisterCallback<ClickEvent>(_ =>
                {
                    _selectedId = id;
                    Refresh(true);
                });

                var title = new Label(alarm.Title);
                title.style.flexGrow = 1;
                row.Add(title);

                var remaining = new Label();
                RemainingLabels[alarm.Id] = remaining;
                row.Add(remaining);

                var delete = new Button { text = "x" };
                delete.AddToClassList("destructive");
                delete.clicked += () =>
                {
                    AlarmyPlugin.Manager.Remove(id);
                    Refresh(true);
                };
                row.Add(delete);

                _list.Add(row);
            }
        }

        private static Alarm SelectedAlarm() =>
            AlarmyPlugin.Manager.Alarms.FirstOrDefault(a => a.Id == _selectedId);

        // The next enabled alarm that has not fired yet, soonest first.
        private static Alarm NextAlarm(double now) =>
            AlarmyPlugin.Manager.Alarms
                .Where(a => a.Enabled && !a.Fired && a.TriggerUT > now)
                .OrderBy(a => a.TriggerUT)
                .FirstOrDefault();

        private static void SwitchToSelected()
        {
            var alarm = SelectedAlarm();
            if (alarm != null) AlarmPopup.JumpToVessel(alarm);
        }

        private static void WarpToNext()
        {
            var game = GameManager.Instance?.Game;
            if (game?.UniverseModel == null) return;

            var next = NextAlarm(game.UniverseModel.UniverseTime);
            if (next != null)
            {
                game.ViewController.TimeWarp.WarpTo(next.TriggerUT, TimeWarp.DEFAULT_MIN_WARP_TO, TimeWarp.DEFAULT_MAX_WARP_TO);
            }
        }
    }
}
