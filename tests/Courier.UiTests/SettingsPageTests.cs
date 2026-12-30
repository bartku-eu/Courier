using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Courier;
using Courier.Core;
using Xunit;

namespace Courier.UiTests;

public sealed class SettingsPageTests : IDisposable
{
    readonly string root = Path.Combine(Path.GetTempPath(), "Courier-SettingsUiTests-" + Guid.NewGuid().ToString("N"));

    public SettingsPageTests()
    {
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "state.json"), StateStore.Serialize(new ApplicationState()));
    }

    public void Dispose()
    {
        try { Directory.Delete(root, true); } catch { }
    }

    static void Pump()
    {
        for (var i = 0; i < 8; i++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Thread.Sleep(1);
        }
        Dispatcher.UIThread.RunJobs();
    }

    static void WaitUntil(Func<bool> condition, int timeoutMs = 4000)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        while (!condition() && watch.ElapsedMilliseconds < timeoutMs) Pump();
        Assert.True(condition(), "Timed out waiting for the expected UI state.");
    }

    static T Field<T>(object target, string name) =>
        (T)(target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(target)
            ?? throw new MissingFieldException(target.GetType().Name, name));

    static void Call(object target, string method, params object?[] args) =>
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(target, args);

    static void Click(Button button)
    {
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Pump();
    }

    static Button NamedButton(MainWindow window, string accessibleName) =>
        window.GetVisualDescendants().OfType<Button>()
            .First(b => AutomationProperties.GetName(b) == accessibleName);

    MainWindow OpenSettings()
    {
        var window = new MainWindow(new LocalFileProvider(), new StateStore(Path.Combine(root, "state.json")));
        window.Show();
        WaitUntil(() => Field<bool>(window, "stateInitialized"));
        Pump();
        Call(window, "OpenPage", "Settings");
        Pump();
        return window;
    }

    [AvaloniaFact]
    public void SettingsPageUsesCardsSquareControlsAndAccessibleSwitches()
    {
        var window = OpenSettings();

        var cards = window.GetVisualDescendants().OfType<Border>()
            .Where(b => b.CornerRadius == new CornerRadius(4) && b.Padding == new Thickness(16) &&
                        b.BorderThickness == new Thickness(1))
            .ToArray();
        Assert.True(cards.Length >= 3, $"Expected at least 3 setting cards, found {cards.Length}.");

        var switches = window.GetVisualDescendants().OfType<SettingsSwitch>().ToArray();
        Assert.Equal(3, switches.Length);
        Assert.All(switches, sw =>
        {
            Assert.Equal(44, sw.Width);
            Assert.Equal(24, sw.Height);
            Assert.False(string.IsNullOrWhiteSpace(AutomationProperties.GetName(sw)));
        });
        Assert.Equal(new[] { "SettingsConfirmDelete", "SettingsDefaultSplit", "SettingsShowHidden" },
            switches.Select(s => s.Name).OrderBy(n => n).ToArray());
        Assert.False(switches.Single(s => s.Name == "SettingsDefaultSplit").IsChecked);
        Assert.False(switches.Single(s => s.Name == "SettingsShowHidden").IsChecked);
        Assert.True(switches.Single(s => s.Name == "SettingsConfirmDelete").IsChecked);
        Assert.Empty(window.GetVisualDescendants().OfType<ToggleSwitch>());

        var combos = window.GetVisualDescendants().OfType<ComboBox>().ToArray();
        Assert.Equal(2, combos.Length);
        Assert.All(combos, combo =>
        {
            Assert.Equal(36, combo.Height);
            Assert.Equal(new CornerRadius(4), combo.CornerRadius);
            Assert.Equal(new Thickness(1), combo.BorderThickness);
            Assert.False(string.IsNullOrWhiteSpace(AutomationProperties.GetName(combo)));
        });
        Assert.Contains("Polski", combos.SelectMany(c => c.ItemsSource!.Cast<object>().Select(i => i.ToString())).ToArray());
        Assert.Equal(220, combos.Single(c => AutomationProperties.GetName(c) == "Język interfejsu").Width);
        Assert.Equal(280, combos.Single(c => AutomationProperties.GetName(c) == "Akcja przy istniejącym pliku").Width);

        window.Close();
    }

    [AvaloniaFact]
    public void SettingsSectionsAreDistinctAndThemeCanBeChanged()
    {
        var window = OpenSettings();
        Assert.Equal("Ogólne", Field<string>(window, "section"));

        Click(NamedButton(window, "Wygląd"));
        Assert.Equal("Wygląd", Field<string>(window, "section"));
        var tiles = window.GetVisualDescendants().OfType<Button>()
            .Where(b => b.Name is "ThemeDark" or "ThemeLight" or "ThemeSystem")
            .ToArray();
        Assert.Equal(3, tiles.Length);
        Assert.Empty(window.GetVisualDescendants().OfType<ComboBox>());
        Assert.Empty(window.GetVisualDescendants().OfType<SettingsSwitch>());

        var lightTile = tiles.Single(b => b.Name == "ThemeLight");
        Click(lightTile);
        WaitUntil(() => Field<ApplicationState>(window, "appState").Preferences.Theme == ThemeChoice.Light);
        WaitUntil(() => Application.Current!.RequestedThemeVariant == ThemeVariant.Light);
        Pump();
        Assert.Equal("Wygląd", Field<string>(window, "section"));
        Assert.Equal(new CornerRadius(4), window.GetVisualDescendants().OfType<Border>().First(b => b.Name == "SettingsNav").CornerRadius);

        window.Close();
    }

    [AvaloniaFact]
    public void SettingsSwitchesAndLanguagePersistPreferences()
    {
        var window = OpenSettings();
        var split = window.GetVisualDescendants().OfType<SettingsSwitch>().Single(s => s.Name == "SettingsDefaultSplit");
        split.IsChecked = true;
        WaitUntil(() => Field<ApplicationState>(window, "appState").Preferences.DefaultSplit);
        Pump();
        Assert.True(window.GetVisualDescendants().OfType<SettingsSwitch>().Single(s => s.Name == "SettingsDefaultSplit").IsChecked);

        var language = window.GetVisualDescendants().OfType<ComboBox>()
            .Single(c => AutomationProperties.GetName(c) == "Język interfejsu");
        Assert.Equal(new[] { "Polski", "English" }, language.ItemsSource!.Cast<object>().Select(i => i.ToString()).ToArray());
        language.SelectedIndex = 1;
        WaitUntil(() => Field<ApplicationState>(window, "appState").Preferences.Language == "en");
        Pump();
        Assert.NotNull(NamedButton(window, "General"));
        Assert.NotNull(NamedButton(window, "Appearance"));
        Assert.Contains(window.GetVisualDescendants().OfType<SettingsSwitch>(),
            s => AutomationProperties.GetName(s) == "Default split view");
        Assert.Empty(window.GetVisualDescendants().OfType<ToggleSwitch>());
        Assert.Contains("en", File.ReadAllText(Path.Combine(root, "state.json")));

        window.Close();
    }

    [AvaloniaFact]
    public void SettingsLayoutAdaptsToNarrowWindowAndBack()
    {
        var window = OpenSettings();
        var layout = window.GetVisualDescendants().OfType<Grid>().First(g => g.Name == "SettingsLayout");
        var nav = window.GetVisualDescendants().OfType<Border>().First(b => b.Name == "SettingsNav");
        Assert.Equal(3, layout.ColumnDefinitions.Count);
        Assert.Single(layout.RowDefinitions);
        Assert.Equal(224, nav.Width);

        window.Width = 600;
        WaitUntil(() => layout.ColumnDefinitions.Count == 1 && layout.RowDefinitions.Count == 3);
        Pump();
        Assert.True(double.IsNaN(nav.Width));
        Assert.NotEmpty(window.GetVisualDescendants().OfType<WrapPanel>());
        foreach (var label in new[] { "Ogólne", "Wygląd", "Transfery", "Połączenia", "Skróty", "O aplikacji" })
            Assert.NotNull(NamedButton(window, label));

        var split = window.GetVisualDescendants().OfType<SettingsSwitch>().Single(s => s.Name == "SettingsDefaultSplit");
        var row = split.GetVisualAncestors().OfType<SettingsRow>().First();
        Assert.True(row.Bounds.Width < row.StackBelowWidth);
        Assert.Equal(0, split.Bounds.X);

        window.Width = 1120;
        WaitUntil(() => layout.ColumnDefinitions.Count == 3 && layout.RowDefinitions.Count == 1);
        Pump();
        Assert.Equal(224, nav.Width);
        Assert.Empty(window.GetVisualDescendants().OfType<WrapPanel>());
        var wideRow = window.GetVisualDescendants().OfType<SettingsSwitch>()
            .Single(s => s.Name == "SettingsDefaultSplit").GetVisualAncestors().OfType<SettingsRow>().First();
        Assert.True(wideRow.Bounds.Width >= wideRow.StackBelowWidth);

        window.Close();
    }

    [AvaloniaFact]
    public void AboutPanelShowsSeparateVersionBuildCreatorLinksAndPlaceholders()
    {
        var window = OpenSettings();
        Click(NamedButton(window, "O aplikacji"));
        Pump();
        var card = window.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "AboutCard");
        Assert.Equal(new CornerRadius(4), card.CornerRadius);
        var texts = card.GetVisualDescendants().OfType<TextBlock>()
            .Select(t => t.Text).Where(t => t != null).Cast<string>().ToArray();
        Assert.Contains("WERSJA", texts);
        Assert.Contains("BUILD", texts);
        Assert.Contains(BuildMetadata.Version, texts);
        Assert.Contains(BuildMetadata.BuildId, texts);
        Assert.Contains("TWÓRCA", texts);
        Assert.Contains("BARTKU.EU", texts);
        Assert.Contains($"© {DateTime.Now.Year} BARTKU.EU", texts);
        Assert.Contains("Strona internetowa", texts);
        Assert.Contains("GitHub", texts);
        Assert.Contains("Facebook", texts);
        Assert.Contains("X", texts);
        Assert.Equal(2, texts.Count(t => t == "wkrótce"));
        Assert.DoesNotContain(texts, t => t.Contains("DEV STUDIO"));
        Assert.DoesNotContain(texts, t => t.Contains("· Build"));
        Assert.DoesNotContain(texts, t => t.Contains("Wkrótce — brak"));
        Assert.DoesNotContain(texts, t => t.Contains("facebook.com") || t.Contains("x.com"));

        var links = card.GetVisualDescendants().OfType<Button>().ToArray();
        Assert.Equal(2, links.Length);
        Assert.Equal("Strona internetowa — https://bartku.eu", AutomationProperties.GetName(links[0]));
        Assert.Equal("https://bartku.eu", ToolTip.GetTip(links[0])?.ToString());
        Assert.Equal("GitHub — https://github.bartku.eu", AutomationProperties.GetName(links[1]));
        Assert.Equal("https://github.bartku.eu", ToolTip.GetTip(links[1])?.ToString());
        var facebook = card.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "AboutInactiveFacebook");
        var x = card.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "AboutInactiveX");
        Assert.False(facebook.IsHitTestVisible);
        Assert.False(x.IsHitTestVisible);

        var all = window.GetVisualDescendants().OfType<TextBlock>()
            .Select(t => t.Text).Where(t => t != null).Cast<string>().ToArray();
        Assert.Contains("System:", all);
        Assert.Contains(System.Runtime.InteropServices.RuntimeInformation.OSDescription, all);
        Assert.Contains("Dane aplikacji:", all);
        Assert.Contains(Path.Combine(root, "state.json"), all);
        window.Close();
    }

    [AvaloniaFact]
    public void AboutPanelStacksVerticallyBelow560Dip()
    {
        var window = OpenSettings();
        Click(NamedButton(window, "O aplikacji"));
        Pump();
        var grid = window.GetVisualDescendants().OfType<Grid>().Single(g => g.Name == "AboutPanel");
        var left = window.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "AboutAppPane");
        var right = window.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "AboutCreatorPane");
        var sep = window.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "AboutSeparator");
        Assert.Equal(3, grid.ColumnDefinitions.Count);
        Assert.Single(grid.RowDefinitions);
        Assert.Equal(24, left.Padding.Left);
        Assert.Equal(1, sep.Width);

        window.MinWidth = 400;
        window.Width = 520;
        WaitUntil(() => grid.ColumnDefinitions.Count == 1 && grid.RowDefinitions.Count == 3);
        Pump();
        Assert.Equal(0, Grid.GetRow(left));
        Assert.Equal(1, Grid.GetRow(sep));
        Assert.Equal(2, Grid.GetRow(right));
        Assert.Equal(1, sep.Height);
        Assert.Equal(16, left.Padding.Left);
        Assert.Equal(16, right.Padding.Left);

        window.Width = 1120;
        WaitUntil(() => grid.ColumnDefinitions.Count == 3 && grid.RowDefinitions.Count == 1);
        Pump();
        Assert.Equal(24, left.Padding.Left);
        Assert.Equal(1, sep.Width);
        window.Close();
    }
}
