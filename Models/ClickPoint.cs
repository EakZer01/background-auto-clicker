using System;
using BackgroundAutoClicker.Enums;
using Newtonsoft.Json;

namespace BackgroundAutoClicker.Models
{
    /// <summary>
    /// A single click position (client coordinates of the target window) with its own settings.
    /// </summary>
    public class ClickPoint
    {
        public ClickPoint()
        {
            Name = "Point";
            RepeatCount = 1;
            Button = MouseButtonType.Left;
            Action = ClickActionType.SingleClick;
            IsEnabled = true;
        }

        public int Id { get; set; }

        /// <summary>Execution order (1-based). Duplicates are re-normalized automatically.</summary>
        public int Order { get; set; }

        public string Name { get; set; }

        /// <summary>X in client coordinates of the target window (physical pixels).</summary>
        public int X { get; set; }

        /// <summary>Y in client coordinates of the target window (physical pixels).</summary>
        public int Y { get; set; }

        public int DelayBeforeMilliseconds { get; set; }

        public int DelayAfterMilliseconds { get; set; }

        public int RepeatCount { get; set; }

        public MouseButtonType Button { get; set; }

        public ClickActionType Action { get; set; }

        public bool IsEnabled { get; set; }

        /// <summary>
        /// Returns null when the point is valid, otherwise a human readable error message.
        /// </summary>
        [JsonIgnore]
        public string ValidationError
        {
            get
            {
                if (X < 0 || Y < 0)
                {
                    return "X and Y must not be negative.";
                }
                if (DelayBeforeMilliseconds < 0 || DelayAfterMilliseconds < 0)
                {
                    return "Delays must not be negative.";
                }
                if (RepeatCount <= 0)
                {
                    return "Repeat count must be greater than 0.";
                }
                return null;
            }
        }

        [JsonIgnore]
        public bool IsValid
        {
            get { return ValidationError == null; }
        }

        public ClickPoint Clone()
        {
            return new ClickPoint
            {
                Id = Id,
                Order = Order,
                Name = Name,
                X = X,
                Y = Y,
                DelayBeforeMilliseconds = DelayBeforeMilliseconds,
                DelayAfterMilliseconds = DelayAfterMilliseconds,
                RepeatCount = RepeatCount,
                Button = Button,
                Action = Action,
                IsEnabled = IsEnabled
            };
        }
    }
}
