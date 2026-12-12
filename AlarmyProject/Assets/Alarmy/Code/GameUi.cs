using UitkForKsp2.API;
using UitkForKsp2.Controls;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alarmy
{
    // Shared pieces that give every Alarmy window the game's look.
    internal static class GameUi
    {
        // The dark panel with notched corners that holds a window's content.
        public static InvertedCornerBox Body()
        {
            var body = new InvertedCornerBox
            {
                BorderThickness = 1,
                NotchSize = 5,
                BorderColor = new Color32(0x74, 0x76, 0x80, 255),
                BackgroundColor = new Color32(0x1b, 0x1e, 0x24, 255)
            };
            body.AddToClassList("oab-window-body");
            return body;
        }

        public static Button ActionButton(string text, System.Action onClick, bool enabled = true)
        {
            var button = new Button { text = text };
            button.AddToClassList("oab-window-action-button");
            if (onClick != null) button.clicked += onClick;
            button.SetEnabled(enabled);
            return button;
        }

        // A label whose text wraps onto more lines instead of running past the window edge.
        public static Label WrappedLabel(string text = "")
        {
            var label = new Label(text);
            label.style.whiteSpace = WhiteSpace.Normal;
            return label;
        }

        // Puts the window on screen, centered at first and movable by its title bar.
        // resizable adds a drag handle in the lower-right corner.
        public static GameObject Show(AppShell shell, string windowId, bool resizable = false, float minWidth = 0, float minHeight = 0)
        {
            var options = WindowOptions.Default;
            options.WindowId = windowId;
            var move = MoveOptions.Default;
            move.HandleElementName = "header";
            options.MoveOptions = move;
            if (resizable)
            {
                var resize = ResizeOptions.Default;
                resize.IsResizingEnabled = true;
                resize.MinWidth = minWidth;
                resize.MinHeight = minHeight;
                options.ResizeOptions = resize;
            }

            shell.CenterByDefault();
            return Window.Create(options, shell).gameObject;
        }
    }

    // An on/off button used instead of a checkbox. The text colour never changes, only the background does.
    internal class ToggleChip : Button
    {
        private bool _value;

        public event System.Action<bool> ValueChanged;

        public bool Value
        {
            get => _value;
            set
            {
                _value = value;
                Paint();
            }
        }

        public ToggleChip(string text, bool value = false)
        {
            this.text = text;
            AddToClassList("oab-window-action-button");
            style.color = Color.white;
            style.flexGrow = 1;
            clicked += () =>
            {
                Value = !_value;
                ValueChanged?.Invoke(_value);
            };
            Value = value;
        }

        private void Paint()
        {
            // On: a blue-grey fill and a light border. Off: back to the game's own button look.
            if (_value)
            {
                style.backgroundColor = new Color(0.22f, 0.42f, 0.62f, 0.85f);
                style.borderBottomColor = style.borderTopColor = style.borderLeftColor = style.borderRightColor = new Color(0.7f, 0.85f, 1f, 1f);
            }
            else
            {
                style.backgroundColor = StyleKeyword.Null;
                style.borderBottomColor = style.borderTopColor = style.borderLeftColor = style.borderRightColor = StyleKeyword.Null;
            }
        }
    }
}
