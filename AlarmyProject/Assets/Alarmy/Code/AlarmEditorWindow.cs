using System.Collections.Generic;
using System.Linq;
using KSP.Game;
using KSP.Sim.Maneuver;
using UitkForKsp2.Controls;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alarmy
{
    // The window for creating a new alarm or editing an existing one. Changes are made on a copy
    // and only written back when the player presses Apply Changes.
    public static class AlarmEditorWindow
    {
        private static GameObject _window;

        public static void Close()
        {
            if (_window == null) return;
            Object.Destroy(_window);
            _window = null;
        }

        // existing == null creates a new alarm. prefill (with existing == null) opens Create Alarm with
        // that alarm's type and event time already set, for example from a right-click on a map marker.
        public static void Open(Alarm existing, Alarm prefill = null)
        {
            Close();
            var game = GameManager.Instance?.Game;
            if (game?.UniverseModel == null) return;

            bool isNew = existing == null;
            bool fixedEvent = isNew && prefill != null;
            var alarm = isNew ? prefill ?? NewAlarm(game) : existing.Clone();
            var vessel = game.ViewController?.GetActiveSimVessel(true);

            var shell = new AppShell { Title = isNew ? "Create Alarm" : "Edit Alarm" };
            shell.style.width = 480;
            shell.CloseClicked += Close;

            var typeNames = ((AlarmType[])System.Enum.GetValues(typeof(AlarmType))).Select(EventTimes.Name).ToArray();
            var type = new Selector("Type", typeNames) { value = (int)alarm.Type };
            type.SetEnabled(isNew && !fixedEvent); // the kind of an alarm is chosen when it is created
            var nodePicker = new Selector("Maneuver node", "none");
            var status = GameUi.WrappedLabel();

            var title = new TextField("Title") { value = alarm.Title };
            var notes = new TextField("Notes") { value = alarm.Notes, multiline = true };
            notes.style.height = 64;
            var warp = new Selector("Warp action", "Do nothing", "Kill warp", "Pause game") { value = (int)alarm.Warp };
            var message = new Selector("Message", "None", "Show", "Only if other vessel") { value = (int)alarm.Message };
            var sound = new ToggleChip("Play sound", alarm.PlaySound);
            var deleteWhenDone = new ToggleChip("Delete when done", alarm.DeleteWhenDone);
            var options = new VisualElement();
            options.style.flexDirection = FlexDirection.Row;
            options.Add(sound);
            options.Add(deleteWhenDone);

            var eventAt = new TimeFields(true) { Seconds = alarm.EventUT };
            var margin = new TimeFields(false) { Seconds = alarm.MarginSeconds };
            var timeOf = GameUi.WrappedLabel();
            var timeUntil = GameUi.WrappedLabel();
            Button apply = null;

            var nodes = new List<ManeuverNodeData>();
            double eventUT = alarm.EventUT;
            bool valid = true;

            double EventNow() => alarm.Type == AlarmType.Manual ? eventAt.Seconds : eventUT;

            void UpdateTimes()
            {
                double fires = EventNow() - margin.Seconds;
                timeOf.text = "Time of: " + TimeText.Date(fires);
                timeUntil.text = "Time until: " + TimeText.Remaining(fires - game.UniverseModel.UniverseTime);
                apply?.SetEnabled(valid);
            }

            // Looks up the event for a new vessel-event alarm and fills the date from it.
            void Recompute()
            {
                alarm.Type = (AlarmType)type.value;
                bool manual = alarm.Type == AlarmType.Manual;
                bool maneuver = alarm.Type == AlarmType.Maneuver;
                nodePicker.style.display = maneuver && isNew ? DisplayStyle.Flex : DisplayStyle.None;                eventAt.SetEnabled(manual);

                valid = true;
                status.text = "";
                if (isNew && !manual && !fixedEvent)
                {
                    double now = game.UniverseModel.UniverseTime;
                    ManeuverNodeData node = null;
                    if (maneuver && nodes.Count > 0) node = nodes[Mathf.Clamp(nodePicker.value, 0, nodes.Count - 1)];

                    valid = vessel != null && EventTimes.TryGet(alarm.Type, vessel, now, node, out eventUT);
                    if (valid)
                    {
                        eventAt.Seconds = eventUT;
                        alarm.NodeId = node != null ? node.NodeID.ToString("N") : "";                        alarm.VesselId = vessel.GlobalId.Guid.ToString("N");
                    }
                    else status.text = vessel == null ? "No active vessel." : "This event does not exist for the vessel's current orbit.";

                    title.value = (vessel != null ? vessel.DisplayName + ": " : "") + EventTimes.Name(alarm.Type).ToLower();
                }
                UpdateTimes();
            }

            type.OnValueChanged += _ =>
            {
                if (isNew && (AlarmType)type.value == AlarmType.Maneuver)
                {
                    nodes = EventTimes.Nodes(vessel, game.UniverseModel.UniverseTime);
                    string[] labels = nodes.Count == 0
                        ? new[] { "none" }
                        : nodes.Select((n, i) => "Node " + (i + 1) + " in " + TimeText.Remaining(n.Time - game.UniverseModel.UniverseTime)).ToArray();
                    nodePicker.SetChoices(0, false, labels);
                }
                Recompute();
            };
            nodePicker.OnValueChanged += _ => Recompute();
            eventAt.Changed += UpdateTimes;
            margin.Changed += UpdateTimes;

            var body = GameUi.Body();
            body.Add(type);
            body.Add(nodePicker);
            body.Add(status);
            body.Add(title);
            body.Add(notes);
            body.Add(warp);
            body.Add(message);
            body.Add(options);
            body.Add(GameUi.WrappedLabel("Event date (year, day, hours, minutes, seconds)"));
            body.Add(eventAt);
            body.Add(GameUi.WrappedLabel("Event margin (alarm rings this long before)"));
            body.Add(margin);
            body.Add(timeOf);
            body.Add(timeUntil);
            shell.Add(body);

            var actions = new VisualElement();
            actions.AddToClassList("oab-window-actions");
            actions.Add(GameUi.ActionButton("Cancel", Close));
            apply = GameUi.ActionButton("Apply Changes", () =>
            {
                alarm.Title = string.IsNullOrWhiteSpace(title.value) ? EventTimes.Name(alarm.Type) + " alarm" : title.value;
                alarm.Notes = notes.value;
                alarm.Warp = (WarpAction)warp.value;
                alarm.Message = (MessageMode)message.value;
                alarm.PlaySound = sound.Value;
                alarm.DeleteWhenDone = deleteWhenDone.Value;
                alarm.EventUT = EventNow();
                alarm.MarginSeconds = margin.Seconds;

                // Moving a fired alarm into the future arms it again.
                if (alarm.TriggerUT > game.UniverseModel.UniverseTime) alarm.Fired = false;

                var alarms = AlarmyPlugin.Manager.Alarms;
                int index = alarms.FindIndex(a => a.Id == alarm.Id);
                if (index >= 0) alarms[index] = alarm;
                else alarms.Add(alarm);

                AlarmClockWindow.RefreshNow();
                Close();
            });
            actions.Add(apply);
            shell.Add(actions);

            Recompute();
            _window = GameUi.Show(shell, "Alarmy_AlarmEditor");
        }

        // A manual alarm one hour from now, linked to the active vessel, ringing one minute early.
        private static Alarm NewAlarm(GameInstance game)
        {
            var vessel = game.ViewController?.GetActiveSimVessel(true);
            return new Alarm
            {
                Title = vessel != null ? vessel.DisplayName + ": manual" : "Manual alarm",
                EventUT = game.UniverseModel.UniverseTime + (double)KSPUtil.dateTimeFormatter.Hour,
                MarginSeconds = 60,
                VesselId = vessel?.GlobalId.Guid.ToString("N") ?? ""
            };
        }
    }
}
