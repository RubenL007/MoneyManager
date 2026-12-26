using System.Reflection;

namespace MoneyManager.Shared.Components
{
    public class PropertyWrapper<T>
    {
        private readonly object _item;
        private readonly PropertyInfo _property;

        public PropertyWrapper(object item, PropertyInfo property)
        {
            _item = item;
            _property = property;
        }

        public T Value
        {
            get => (T)_property.GetValue(_item)!;
            set => _property.SetValue(_item, value);
        }

    }
    public static class PropertyWrapperHelper
    {
        //this changes the original Value given and not the copy, this ensures the bind and update are correctly done to the original value
        public static PropertyWrapper<string> GetStringWrapper(object item, PropertyInfo property)
        {
            return new PropertyWrapper<string>(item, property);
        }
        public static PropertyWrapper<decimal> GetDecimalWrapper(object item, PropertyInfo property)
        {
            return new PropertyWrapper<decimal>(item, property);
        }
        public static PropertyWrapper<int> GetIntWrapper(object item, PropertyInfo property)
        {
            return new PropertyWrapper<int>(item, property);
        }
        public static PropertyWrapper<bool> GetBoolWrapper(object item, PropertyInfo property)
        {
            return new PropertyWrapper<bool>(item, property);
        }

        #region Dates
        public static PropertyWrapper<DateTime> GetDateTimeWrapper(object item, PropertyInfo property)
        {
            return new PropertyWrapper<DateTime>(item, property);
        }
        public static PropertyWrapper<DateTime?> GetDateTimeWrapperNullable(object item, PropertyInfo property)
        {
            return new PropertyWrapper<DateTime?>(item, property);
        }   
        public static PropertyWrapper<DateTimeOffset> GetDateTimeOffsetWrapper(object item, PropertyInfo property)
        {
            return new PropertyWrapper<DateTimeOffset>(item, property);
        }
        public static PropertyWrapper<DateTimeOffset?> GetDateTimeOffsetWrapperNullable(object item, PropertyInfo property)
        {
            return new PropertyWrapper<DateTimeOffset?>(item, property);
        }
        #endregion

        public static PropertyWrapper<object> GetObjectWrapper(object item, PropertyInfo property)
        {
            return new PropertyWrapper<object>(item, property);
        }
        public static PropertyWrapper<List<object>> GetListWrapper(object item, PropertyInfo property)
        {
            return new PropertyWrapper<List<object>>(item, property);
        }
    }
}
