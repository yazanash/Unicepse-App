using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace Uniceps.utlis.common
{
    public class UiAssist
    {
        public static readonly DependencyProperty PlaceholderProperty =
           DependencyProperty.RegisterAttached("Placeholder", typeof(string), typeof(UiAssist),
               new PropertyMetadata(string.Empty));

        public static string GetPlaceholder(DependencyObject obj) => (string)obj.GetValue(PlaceholderProperty);
        public static void SetPlaceholder(DependencyObject obj, string value) => obj.SetValue(PlaceholderProperty, value);
    }
}
