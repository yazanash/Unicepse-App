using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Uniceps.utlis.Dictionaries.ThemeSystem
{
    /// <summary>
    /// Interaction logic for UiGalleryWindow.xaml
    /// </summary>
    public partial class UiGalleryWindow : Window
    {
        // عدّل المسارين حسب مكان ملفي الثيم عندك
        private const string DarkThemePath = "/utlis/Dictionaries/ThemeSystem/DarkTheme.xaml";
        private const string LightThemePath = "/utlis/Dictionaries/ThemeSystem/LightTheme.xaml";

        private bool _isDark = true;

        public UiGalleryWindow()
        {
            InitializeComponent();
            Dp.SelectedDate = DateTime.Today;
        }

        private void OnToggleTheme(object sender, RoutedEventArgs e)
        {
            _isDark = !_isDark;
            ApplyTheme(_isDark ? DarkThemePath : LightThemePath);
        }

        // يبدّل قاموس الثيم على مستوى التطبيق. إذا تبديل الثيم عندك بطريقة ثانية (مثلاً قاموس متداخل)، استعمل خدمتك بدل هالدالة
        private static void ApplyTheme(string path)
        {
            var dicts = Application.Current.Resources.MergedDictionaries;
            var next = new ResourceDictionary { Source = new Uri(path, UriKind.Relative) };
            var current = dicts.FirstOrDefault(d => d.Contains("Color.Background"));
            if (current != null) dicts[dicts.IndexOf(current)] = next;
            else dicts.Add(next);
        }
    }
}
