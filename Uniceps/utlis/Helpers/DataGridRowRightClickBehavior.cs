using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Uniceps.utlis.Helpers
{
    public static class DataGridRowRightClickBehavior
    {
        public static readonly DependencyProperty OpenPopupOnRightClickProperty =
            DependencyProperty.RegisterAttached(
                "OpenPopupOnRightClick",
                typeof(bool),
                typeof(DataGridRowRightClickBehavior),
                new PropertyMetadata(false, OnOpenPopupOnRightClickChanged));

        public static bool GetOpenPopupOnRightClick(DependencyObject obj) =>
            (bool)obj.GetValue(OpenPopupOnRightClickProperty);

        public static void SetOpenPopupOnRightClick(DependencyObject obj, bool value) =>
            obj.SetValue(OpenPopupOnRightClickProperty, value);

        private static void OnOpenPopupOnRightClickChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DataGridRow row)
            {
                if ((bool)e.NewValue)
                    row.PreviewMouseRightButtonUp += Row_PreviewMouseRightButtonUp;
                else
                    row.PreviewMouseRightButtonUp -= Row_PreviewMouseRightButtonUp;
            }
        }

        private static void Row_PreviewMouseRightButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is DataGridRow row)
            {
                // 1. تحديد السطر بصرياً عند النقر بالزر الأيمن
                row.IsSelected = true;

                // 2. تفعيل خاصية IsOpen في موديل السطر ليفتح الـ Popup
                var item = row.Item;
                var isOpenProp = item?.GetType().GetProperty("IsOpen");
                if (isOpenProp != null && isOpenProp.CanWrite)
                {
                    isOpenProp.SetValue(item, true);
                    e.Handled = true; // منع ظهور قائمة الويندوز الافتراضية
                }
            }
        }
    }
}
