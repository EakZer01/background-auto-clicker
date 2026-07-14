using System;
using System.ComponentModel;
using BackgroundAutoClicker.Enums;
using BackgroundAutoClicker.Models;

namespace BackgroundAutoClicker.ViewModels
{
    /// <summary>
    /// Wraps a <see cref="ClickPoint"/> for display and in-place editing in the
    /// DataGrid, with per-cell validation via IDataErrorInfo.
    /// </summary>
    public class ClickPointViewModel : ViewModelBase, IDataErrorInfo
    {
        private readonly ClickPoint _model;

        public ClickPointViewModel(ClickPoint model)
        {
            if (model == null)
            {
                throw new ArgumentNullException("model");
            }
            _model = model;
        }

        public ClickPoint Model
        {
            get { return _model; }
        }

        public int Id
        {
            get { return _model.Id; }
        }

        public int Order
        {
            get { return _model.Order; }
            set
            {
                if (_model.Order != value)
                {
                    _model.Order = value;
                    RaisePropertyChanged();
                }
            }
        }

        public string Name
        {
            get { return _model.Name; }
            set
            {
                if (_model.Name != value)
                {
                    _model.Name = value;
                    RaisePropertyChanged();
                }
            }
        }

        public int X
        {
            get { return _model.X; }
            set
            {
                if (_model.X != value)
                {
                    _model.X = value;
                    RaisePropertyChanged();
                }
            }
        }

        public int Y
        {
            get { return _model.Y; }
            set
            {
                if (_model.Y != value)
                {
                    _model.Y = value;
                    RaisePropertyChanged();
                }
            }
        }

        public int DelayBeforeMilliseconds
        {
            get { return _model.DelayBeforeMilliseconds; }
            set
            {
                if (_model.DelayBeforeMilliseconds != value)
                {
                    _model.DelayBeforeMilliseconds = value;
                    RaisePropertyChanged();
                }
            }
        }

        public int DelayAfterMilliseconds
        {
            get { return _model.DelayAfterMilliseconds; }
            set
            {
                if (_model.DelayAfterMilliseconds != value)
                {
                    _model.DelayAfterMilliseconds = value;
                    RaisePropertyChanged();
                }
            }
        }

        public int RepeatCount
        {
            get { return _model.RepeatCount; }
            set
            {
                if (_model.RepeatCount != value)
                {
                    _model.RepeatCount = value;
                    RaisePropertyChanged();
                }
            }
        }

        public MouseButtonType Button
        {
            get { return _model.Button; }
            set
            {
                if (_model.Button != value)
                {
                    _model.Button = value;
                    RaisePropertyChanged();
                }
            }
        }

        public ClickActionType Action
        {
            get { return _model.Action; }
            set
            {
                if (_model.Action != value)
                {
                    _model.Action = value;
                    RaisePropertyChanged();
                }
            }
        }

        public bool IsEnabled
        {
            get { return _model.IsEnabled; }
            set
            {
                if (_model.IsEnabled != value)
                {
                    _model.IsEnabled = value;
                    RaisePropertyChanged();
                }
            }
        }

        // ----- IDataErrorInfo -----

        public string Error
        {
            get { return _model.ValidationError; }
        }

        public string this[string columnName]
        {
            get
            {
                switch (columnName)
                {
                    case "X":
                        return X < 0 ? "X must not be negative." : null;
                    case "Y":
                        return Y < 0 ? "Y must not be negative." : null;
                    case "DelayBeforeMilliseconds":
                        return DelayBeforeMilliseconds < 0 ? "Delay must not be negative." : null;
                    case "DelayAfterMilliseconds":
                        return DelayAfterMilliseconds < 0 ? "Delay must not be negative." : null;
                    case "RepeatCount":
                        return RepeatCount <= 0 ? "Repeat count must be greater than 0." : null;
                    case "Name":
                        return string.IsNullOrWhiteSpace(Name) ? "Name must not be empty." : null;
                    default:
                        return null;
                }
            }
        }

        /// <summary>Re-raises change notifications for every property (after external model edits).</summary>
        public void RefreshAll()
        {
            RaisePropertyChanged("Order");
            RaisePropertyChanged("Name");
            RaisePropertyChanged("X");
            RaisePropertyChanged("Y");
            RaisePropertyChanged("DelayBeforeMilliseconds");
            RaisePropertyChanged("DelayAfterMilliseconds");
            RaisePropertyChanged("RepeatCount");
            RaisePropertyChanged("Button");
            RaisePropertyChanged("Action");
            RaisePropertyChanged("IsEnabled");
        }
    }
}
