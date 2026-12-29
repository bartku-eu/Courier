using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Courier;
using Courier.Core;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(Courier.UiTests.TestAppBuilder))]

namespace Courier.UiTests;

public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = true });
}

public sealed class TabStripTests : IDisposable
{
    readonly string root = Path.Combine(Path.GetTempPath(), "Courier-UiTests-" + Guid.NewGuid().ToString("N"));
    public TabStripTests()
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
    static T Field<T>(object target, string name) =>
        (T)(target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(target)
            ?? throw new MissingFieldException(target.GetType().Name, name));
    static void Render(MainWindow window) =>
        typeof(MainWindow).GetMethod("Render", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(window, null);
    static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    MainWindow OpenWindow()
    {
        var window = new MainWindow(new LocalFileProvider(), new StateStore(Path.Combine(root, "state.json")));
        window.Show();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        while (!Field<bool>(window, "stateInitialized") && watch.ElapsedMilliseconds < 5000) { Pump(); }
        Pump();
        return window;
    }

    [AvaloniaFact]
    public void TabsHaveFixed180By36Size()
    {
        var window = OpenWindow();
        var tabs = window.GetVisualDescendants().OfType<FlatTabSurface>().ToArray();
        Assert.NotEmpty(tabs);
        Assert.All(tabs, tab =>
        {
            Assert.Equal(180d, tab.Width);
            Assert.Equal(180d, tab.MinWidth);
            Assert.Equal(180d, tab.MaxWidth);
            Assert.Equal(36d, tab.Height);
            Assert.Equal(180d, tab.Bounds.Width);
        });
        window.Close();
    }

    [AvaloniaFact]
    public void SingleTabHasNoOverflowArrows()
    {
        var window = OpenWindow();
        Assert.False(Field<StackPanel>(window, "tabArrows").IsVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void ManyTabsShowArrowsScrollBothWaysAndHideAfterWidening()
    {
        var window = OpenWindow();
        var vm = Field<ShellViewModel>(window, "vm");
        for (var i = 0; i < 8; i++) vm.Add();
        vm.Select(vm.Tabs[0]);
        Render(window);
        Pump();
        var scroll = Field<ScrollViewer>(window, "tabScroll");
        var left = Field<Button>(window, "tabScrollLeft");
        var right = Field<Button>(window, "tabScrollRight");
        var arrows = Field<StackPanel>(window, "tabArrows");
        Assert.True(arrows.IsVisible);
        Assert.True(scroll.Extent.Width > scroll.Viewport.Width);
        Assert.Equal(0, scroll.Offset.X);
        Assert.False(left.IsEnabled);
        Assert.True(right.IsEnabled);
        Click(right);
        Pump();
        Assert.True(scroll.Offset.X > 0);
        Assert.True(left.IsEnabled);
        Click(left);
        Pump();
        Assert.Equal(0, scroll.Offset.X);
        Assert.False(left.IsEnabled);
        window.Width = 2400;
        Pump();
        Assert.False(arrows.IsVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void SelectingLastTabScrollsItIntoView()
    {
        var window = OpenWindow();
        var vm = Field<ShellViewModel>(window, "vm");
        for (var i = 0; i < 8; i++) vm.Add();
        Render(window);
        Pump();
        var scroll = Field<ScrollViewer>(window, "tabScroll");
        vm.Select(vm.Tabs[^1]);
        Render(window);
        Pump();
        Assert.True(scroll.Offset.X > 0);
        var active = window.GetVisualDescendants().OfType<FlatTabSurface>().Single(t => ReferenceEquals(t.Tag, vm.Current));
        Assert.InRange(active.Bounds.X - scroll.Offset.X, -0.5, Math.Max(0, scroll.Viewport.Width - active.Bounds.Width + 0.5));
        window.Close();
    }
}
