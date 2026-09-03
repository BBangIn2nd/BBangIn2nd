namespace NightTeam._01_Scripts.System
{
    public class N_NotifyValue<T>
    {
        private T _value;
        
        public delegate void ValueChanged(T prev, T now);
        public event ValueChanged OnValueChanged;

        public T Value
        {
            get => _value;
            set
            {
                T before = _value;
                _value = value;
                if (before == null && _value != null || !before.Equals(_value))
                {
                    OnValueChanged?.Invoke(before, _value);
                }
            }
        }

        public N_NotifyValue()
        {
            _value = default(T);
        }
        
        public N_NotifyValue(T value)
        {
            _value = value;
        }
    }
}