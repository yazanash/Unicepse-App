using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using Uniceps.SystemServices;

namespace Uniceps.Helpers
{
    public class ThemeService
    {
        private const string DarkThemePath = "/utlis/Dictionaries/ThemeSystem/DarkTheme.xaml";
        private const string LightThemePath = "/utlis/Dictionaries/ThemeSystem/LightTheme.xaml";
        public static void ApplyTheme(AppTheme theme)
        {
            var dicts = Application.Current.Resources.MergedDictionaries;

            // احذف الثيم القديم
            var oldTheme = dicts.FirstOrDefault(d =>
                d.Source != null &&
                (d.Source.OriginalString.Contains("LightTheme.xaml") ||
                 d.Source.OriginalString.Contains("DarkTheme.xaml")));

            int index = 0;
            if (oldTheme != null)
            {
                index = dicts.IndexOf(oldTheme);
                dicts.RemoveAt(index);
            }

            // أضف الثيم الجديد
            var themePath = theme == AppTheme.Light ? LightThemePath : DarkThemePath;

            dicts.Insert(index, new ResourceDictionary
            {
                Source = new Uri(themePath, UriKind.Relative)
            });
            SettingsManager.Current.AppTheme = theme.ToString();
            SettingsManager.Save();

        }

    }
    public enum AppTheme
    {
        Light,
        Dark
    }
}
