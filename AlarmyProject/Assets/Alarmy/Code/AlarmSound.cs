using UitkForKsp2.API;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alarmy
{
    // Plays one of the game's own UI sounds when an alarm rings.
    public static class AlarmSound
    {
        // A sound event name the game's own UI uses. If it is not the "ding" you want, swap in another of:
        // Play_ui_extended_button_select, Play_ui_extended_toggle_ON, Play_ui_extended_button_hover.
        private const string SoundEvent = "Play_ui_extended_stagging_add_select";

        private static GameObject _window;
        private static VisualElement _anchor;

        // The game's sound player wants a UI element to play "at", so a 1 pixel invisible one is kept for it.
        public static void Play()
        {
            var player = IUISoundPlayer.Instance;
            if (player == null) return;

            if (_window == null)
            {
                _anchor = new VisualElement();
                _anchor.style.position = Position.Absolute;
                _anchor.style.width = 1;
                _anchor.style.height = 1;
                _anchor.pickingMode = PickingMode.Ignore;

                var options = WindowOptions.Default;
                options.WindowId = "Alarmy_SoundAnchor";
                options.IsHidingEnabled = false;
                options.BlockGameInput = false;
                var move = MoveOptions.Default;
                move.IsMovingEnabled = false;
                options.MoveOptions = move;
                _window = Window.Create(options, _anchor).gameObject;
            }

            player.PostAKEventWithPositionalRTPC(SoundEvent, _anchor);
        }

        public static void Dispose()
        {
            if (_window != null) Object.Destroy(_window);
            _window = null;
        }
    }
}
