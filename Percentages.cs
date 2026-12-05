using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace VACalculatorApp
{
    public class Percentages : INotifyPropertyChanged
    {
        private int _value;
        private bool _isBilateral;
        private string _display = "0%";

        public int Value
        {
            get => _value;
            set
            {
                if (_value != value)
                {
                    _value = value;
                    UpdateDisplay();
                    OnPropertyChanged("Value");
                }
            }
        }

        /// <summary>Marked by the user as a bilateral disability (38 CFR 4.26).</summary>
        public bool IsBilateral
        {
            get => _isBilateral;
            set
            {
                if (_isBilateral != value)
                {
                    _isBilateral = value;
                    UpdateDisplay();
                    OnPropertyChanged("IsBilateral");
                }
            }
        }

        private void UpdateDisplay() => Display = _isBilateral ? $"{_value}% B" : $"{_value}%";

        public string Display
        {
            get => _display;
            set
            {
                if (_display != value)
                {
                    _display = value;
                    OnPropertyChanged("Display");
                }
            }
        }

        public override string ToString() => Display;

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}