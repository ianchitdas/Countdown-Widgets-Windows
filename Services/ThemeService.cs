using System.Windows;

namespace CountdownWidget.Services;

public static class ThemeService
{
    public static void ApplyTheme(bool isDark)
    {
        var themeUri = new Uri(
            isDark ? "Themes/DarkTheme.xaml" : "Themes/LightTheme.xaml",
            UriKind.Relative);

        var dictionaries = System.Windows.Application.Current.Resources.MergedDictionaries;
        dictionaries.Clear();
        dictionaries.Add(new ResourceDictionary { Source = themeUri });
    }
}
