using System.Windows;
using Microsoft.Win32;
using Verger.Core.Settings;
using Verger.Core.Theming;

namespace Verger.App.Services;

/// <summary>Applique le thème clair, sombre ou automatique (RG-03) et suit les changements de Windows (NF-11).</summary>
internal sealed class ThemeManager : IDisposable
{
    private ThemePreference _preference;

    public ResolvedTheme Current { get; private set; }

    public event EventHandler? ThemeChanged;

    public ThemeManager(ThemePreference preference)
    {
        _preference = preference;
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        Apply();
    }

    public static SystemAppearance ReadSystem()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        var light = key?.GetValue("AppsUseLightTheme") is int value ? value != 0 : false;
        return new SystemAppearance(light, SystemParameters.HighContrast, !SystemParameters.ClientAreaAnimation);
    }

    public void SetPreference(ThemePreference preference)
    {
        _preference = preference;
        Apply();
    }

    private void Apply()
    {
        Current = ThemeResolver.Resolve(_preference, ReadSystem());
        var dictionaries = Application.Current.Resources.MergedDictionaries;
        var colors = new ResourceDictionary { Source = new Uri(ThemeResolver.ColorDictionary(Current.Kind), UriKind.Relative) };
        var index = dictionaries.ToList().FindIndex(d => d.Source?.OriginalString.Contains("Colors.", StringComparison.Ordinal) == true);
        if (index >= 0) dictionaries[index] = colors;
        else dictionaries.Add(colors);
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Color or UserPreferenceCategory.Accessibility or UserPreferenceCategory.VisualStyle)
            Application.Current.Dispatcher.BeginInvoke(Apply);
    }

    public void Dispose() => SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
}
