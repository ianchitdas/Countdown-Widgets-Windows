namespace CountdownWidget.Models;

public class TargetDateItem
{
    public string Title { get; set; } = "New Year";
    public DateTime CreatedDate { get; set; } = DateTime.Today;
    public DateTime TargetDateTime { get; set; } = new DateTime(DateTime.Now.Year + 1, 1, 1);
}

public class WidgetSettings
{
    public int SettingsVersion { get; set; } = 2;
    public bool IsDarkTheme { get; set; } = true;
    public bool AlwaysOnTop { get; set; } = false;
    public double WindowLeft { get; set; } = double.NaN;
    public double WindowTop { get; set; } = double.NaN;
    public int SelectedIndex { get; set; } = 0;
    public List<TargetDateItem> Events { get; set; } = new();
}
