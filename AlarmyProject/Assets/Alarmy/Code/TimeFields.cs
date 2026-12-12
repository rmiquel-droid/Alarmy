using UnityEngine.UIElements;

namespace Alarmy
{
    // Five number boxes (years, days, hours, minutes, seconds) in the game's calendar.
    // absolute = true is a date, where years and days start at 1. false is a duration.
    public class TimeFields : VisualElement
    {
        private readonly TextField[] _boxes = new TextField[5];
        private readonly bool _absolute;

        public event System.Action Changed;

        public TimeFields(bool absolute)
        {
            _absolute = absolute;
            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.Center;

            string[] units = { "y", "d", "h", "m", "s" };
            for (int i = 0; i < _boxes.Length; i++)
            {
                var box = new TextField();
                box.style.width = 52;
                box.RegisterValueChangedCallback(_ => Changed?.Invoke());
                _boxes[i] = box;
                Add(box);
                Add(new Label(units[i]));
            }
        }

        public double Seconds
        {
            get
            {
                var calendar = KSPUtil.dateTimeFormatter;
                int first = _absolute ? 1 : 0;
                return (Number(0, first) - first) * (double)calendar.Year
                     + (Number(1, first) - first) * (double)calendar.Day
                     + Number(2, 0) * (double)calendar.Hour
                     + Number(3, 0) * (double)calendar.Minute
                     + Number(4, 0);
            }
            set
            {
                TimeText.Split(value, out long years, out long days, out long hours, out long minutes, out long secs);
                int first = _absolute ? 1 : 0;
                _boxes[0].SetValueWithoutNotify((years + first).ToString());
                _boxes[1].SetValueWithoutNotify((days + first).ToString());
                _boxes[2].SetValueWithoutNotify(hours.ToString());
                _boxes[3].SetValueWithoutNotify(minutes.ToString());
                _boxes[4].SetValueWithoutNotify(secs.ToString());
            }
        }

        // The number typed in a box. Anything that is not a number, or is below the minimum, counts as the minimum.
        private long Number(int box, int minimum) =>
            long.TryParse(_boxes[box].value, out long value) && value >= minimum ? value : minimum;
    }
}
