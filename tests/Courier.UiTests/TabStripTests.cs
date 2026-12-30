using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Courier;
using Courier.Core;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(Courier.UiTests.TestAppBuilder))]
[assembly: CollectionBehavior(DisableTestParallelization = true)]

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

    internal static void Pump()
    {
        for (var i = 0; i < 8; i++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Thread.Sleep(1);
        }
        Dispatcher.UIThread.RunJobs();
    }
    internal static T Field<T>(object target, string name) =>
        (T)(target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(target)
            ?? throw new MissingFieldException(target.GetType().Name, name));
    static void Call(object target, string method, params object?[] args) =>
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(target, args);
    internal static void Render(MainWindow window) => Call(window, "Render");
    static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    internal static MainWindow OpenWindow(string root)
    {
        var window = new MainWindow(new LocalFileProvider(), new StateStore(Path.Combine(root, "state.json")));
        window.Show();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        while (!Field<bool>(window, "stateInitialized") && watch.ElapsedMilliseconds < 5000) { Pump(); }
        Pump();
        return window;
    }
    internal static T Named<T>(MainWindow window, string name) where T : Control =>
        window.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);
    static FlatTabSurface[] TabsIn(Control strip) => strip.GetVisualDescendants().OfType<FlatTabSurface>().ToArray();

    [AvaloniaFact]
    public void TabsHaveFixed180By36Size()
    {
        var window = OpenWindow(root);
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
        var window = OpenWindow(root);
        Assert.False(Named<StackPanel>(window, "LeftTabScrollArrows").IsVisible);
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<Control>(), c => c.Name == "RightTabScrollArrows");
        window.Close();
    }

    [AvaloniaFact]
    public void ManyTabsShowArrowsScrollBothWaysAndHideAfterWidening()
    {
        var window = OpenWindow(root);
        var vm = Field<ShellViewModel>(window, "vm");
        for (var i = 0; i < 8; i++) vm.Add();
        vm.Select(vm.Left.Tabs[0]);
        Render(window);
        Pump();
        var scroll = Named<ScrollViewer>(window, "LeftTabScroll");
        var left = Named<Button>(window, "LeftTabScrollLeft");
        var right = Named<Button>(window, "LeftTabScrollRight");
        var arrows = Named<StackPanel>(window, "LeftTabScrollArrows");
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
        var window = OpenWindow(root);
        var vm = Field<ShellViewModel>(window, "vm");
        for (var i = 0; i < 8; i++) vm.Add();
        Render(window);
        Pump();
        var scroll = Named<ScrollViewer>(window, "LeftTabScroll");
        vm.Select(vm.Left.Tabs[^1]);
        Render(window);
        Pump();
        Assert.True(scroll.Offset.X > 0);
        var active = window.GetVisualDescendants().OfType<FlatTabSurface>().Single(t => ReferenceEquals(t.Tag, vm.Current));
        Assert.InRange(active.Bounds.X - scroll.Offset.X, -0.5, Math.Max(0, scroll.Viewport.Width - active.Bounds.Width + 0.5));
        window.Close();
    }

    [AvaloniaFact]
    public void SplitShowsTwoIndependentTabStripsAndFocusAccents()
    {
        var window = OpenWindow(root);
        var vm = Field<ShellViewModel>(window, "vm");
        var leftStart = vm.Left.Current;
        leftStart.Title = "Start";
        var moved = vm.Add();
        moved.Title = "Projekty";
        vm.SplitTabToRight(moved);
        Render(window);
        Pump();

        Assert.True(vm.Split);
        Assert.True(vm.ActiveRight);
        var leftStrip = Named<Border>(window, "LeftTabStrip");
        var rightStrip = Named<Border>(window, "RightTabStrip");
        Assert.Single(TabsIn(leftStrip));
        Assert.Single(TabsIn(rightStrip));
        Assert.Single(window.GetVisualDescendants().OfType<Border>(), b => b.Name == "PaneHostLeft");
        Assert.Single(window.GetVisualDescendants().OfType<Border>(), b => b.Name == "PaneHostRight");

        var leftSurface = TabsIn(leftStrip).Single();
        var rightSurface = TabsIn(rightStrip).Single();
        Assert.Null(leftSurface.AccentBrush);
        Assert.NotNull(rightSurface.AccentBrush);

        vm.SelectGroup(false);
        Call(window, "UpdatePaneFocusVisuals");
        Pump();
        Assert.NotNull(leftSurface.AccentBrush);
        Assert.Null(rightSurface.AccentBrush);

        vm.SelectGroup(true);
        for (var i = 0; i < 8; i++) vm.Add();
        Render(window);
        Pump();
        Assert.True(Named<StackPanel>(window, "RightTabScrollArrows").IsVisible);
        Assert.False(Named<StackPanel>(window, "LeftTabScrollArrows").IsVisible);
        var rightScroll = Named<ScrollViewer>(window, "RightTabScroll");
        var leftScroll = Named<ScrollViewer>(window, "LeftTabScroll");
        Assert.Equal(0, leftScroll.Offset.X);
        Click(Named<Button>(window, "RightTabScrollRight"));
        Pump();
        Assert.True(rightScroll.Offset.X > 0);
        Assert.Equal(0, leftScroll.Offset.X);
        window.Close();
    }

    [AvaloniaFact]
    public void ClosingLastRightTabCollapsesSplitAndRestoresSingleStrip()
    {
        var window = OpenWindow(root);
        var vm = Field<ShellViewModel>(window, "vm");
        var moved = vm.Add();
        vm.SplitTabToRight(moved);
        Render(window);
        Pump();
        Assert.True(vm.Split);
        Assert.Single(window.GetVisualDescendants().OfType<Border>(), b => b.Name == "PaneHostRight");

        vm.Close(moved);
        Render(window);
        Pump();
        Assert.False(vm.Split);
        Assert.False(vm.ActiveRight);
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<Border>(), b => b.Name == "PaneHostRight");
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<Border>(), b => b.Name == "RightTabStrip");
        Assert.Single(window.GetVisualDescendants().OfType<Border>(), b => b.Name == "LeftTabStrip");
        window.Close();
    }

    [AvaloniaFact]
    public void PlusInRightPaneAddsTabOnlyToRightPane()
    {
        var window = OpenWindow(root);
        var vm = Field<ShellViewModel>(window, "vm");
        var moved = vm.Add();
        vm.SplitTabToRight(moved);
        Render(window);
        Pump();
        Assert.Single(vm.Left.Tabs);
        Assert.Single(vm.Right!.Tabs);
        var rightStrip = Named<Border>(window, "RightTabStrip");
        var plus = rightStrip.GetVisualDescendants().OfType<Button>()
            .First(b => AutomationProperties.GetName(b) == "Nowa karta");
        Click(plus);
        Pump();
        Assert.Single(vm.Left.Tabs);
        Assert.Equal(2, vm.Right!.Tabs.Count);
        Assert.Same(vm.Right.Current, vm.Current);
        window.Close();
    }

    [AvaloniaFact]
    public void DraggingTabToRightHalfSplitsPanes()
    {
        var window = OpenWindow(root);
        var vm = Field<ShellViewModel>(window, "vm");
        var leftStart = vm.Current;
        var moved = vm.Add();
        moved.Title = "Projekty";
        vm.Select(leftStart);
        Render(window);
        Pump();
        var surface = window.GetVisualDescendants().OfType<FlatTabSurface>()
            .Single(t => ReferenceEquals(t.Tag, moved));
        var start = surface.TranslatePoint(new Point(40, 18), window)!.Value;
        var end = new Point(window.Bounds.Width * 0.8, start.Y);
        window.MouseDown(start, MouseButton.Left);
        Pump();
        window.MouseMove(new Point(start.X + 30, start.Y));
        Pump();
        window.MouseMove(end);
        Pump();
        window.MouseUp(end, MouseButton.Left);
        Pump();
        Assert.True(vm.Split);
        Assert.True(vm.ActiveRight);
        Assert.Same(moved, vm.Right!.Current);
        Assert.Single(vm.Left.Tabs);
        Assert.Same(leftStart, vm.Left.Current);
        Assert.True(Named<StackPanel>(window, "RightTabScrollArrows").IsVisible || vm.Right.Tabs.Count == 1);
        window.Close();
    }

    [AvaloniaFact]
    public void PopupOverlayCornerRadiusUsesOneDipHairline()
    {
        var window = OpenWindow(root);
        var value = Application.Current!.Resources["OverlayCornerRadius"];
        Assert.Equal(new CornerRadius(UiTokens.HairlineRadius), Assert.IsType<CornerRadius>(value));
        window.Close();
    }

    [AvaloniaFact]
    public void TitleBarHasDelicateBottomDivider()
    {
        var window = OpenWindow(root);
        var divider = Named<Border>(window, "TitleBarDivider");
        Assert.Equal(1, divider.Height);
        Assert.Equal(0.45, divider.Opacity);
        Assert.False(divider.IsHitTestVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void TitleBarShowsApplicationNameOnlyWithoutExplorerActions()
    {
        var window = OpenWindow(root);
        var name = Named<TextBlock>(window, "TitleBarAppName");
        Assert.Equal("Courier", name.Text);
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "Nowy");

        var vm = Field<ShellViewModel>(window, "vm");
        vm.Current.IsStart = false;
        vm.Current.View = "Files";
        Render(window);
        Pump();
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<TextBlock>(), t => t.Name == "TitleBarAppName");

        Call(window, "OpenPage", "Settings");
        Pump();
        Assert.Equal("Courier", Named<TextBlock>(window, "TitleBarAppName").Text);
        window.Close();
    }

    [AvaloniaFact]
    public void DefaultSplitOpensSecondPaneWithItsOwnTab()
    {
        File.WriteAllText(Path.Combine(root, "state.json"),
            StateStore.Serialize(new ApplicationState { Preferences = new UserPreferences { DefaultSplit = true } }));
        var window = OpenWindow(root);
        var vm = Field<ShellViewModel>(window, "vm");
        var task = (Task)typeof(MainWindow).GetMethod("OpenLocalAsync", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(window, new object[] { root })!;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        while ((!task.IsCompleted || vm.Right == null) && watch.ElapsedMilliseconds < 5000) Pump();
        Assert.True(vm.Split);
        Assert.Single(vm.Left.Tabs);
        Assert.Single(vm.Right!.Tabs);
        Assert.Equal("Files", vm.Left.Current.View);
        Assert.Equal("Files", vm.Right.Current.View);
        Render(window);
        Pump();
        Assert.Single(window.GetVisualDescendants().OfType<Border>(), b => b.Name == "LeftTabStrip");
        Assert.Single(window.GetVisualDescendants().OfType<Border>(), b => b.Name == "RightTabStrip");
        Assert.Equal(2, window.GetVisualDescendants().OfType<FlatTabSurface>().Count());
        window.Close();
    }

    [AvaloniaFact]
    public void SplitButtonAppearsInSingleModeAndOpensSecondPaneWithOwnTab()
    {
        var window = OpenWindow(root);
        var vm = Field<ShellViewModel>(window, "vm");
        vm.Current.View = "Files";
        vm.Current.IsStart = false;
        vm.Current.Title = "Dokumenty";
        Render(window);
        Pump();
        var split = window.GetVisualDescendants().OfType<Button>()
            .Single(b => b.Name == "SplitPaneButton");
        Click(split);
        Pump();
        Assert.True(vm.Split);
        Assert.Single(vm.Left.Tabs);
        Assert.Single(vm.Right!.Tabs);
        Assert.Equal("Files", vm.Right.Current.View);
        Assert.Single(window.GetVisualDescendants().OfType<Border>(), b => b.Name == "LeftTabStrip");
        Assert.Single(window.GetVisualDescendants().OfType<Border>(), b => b.Name == "RightTabStrip");
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<Button>(), b => b.Name == "SplitPaneButton");
        Assert.Equal(2, window.GetVisualDescendants().OfType<Button>().Count(b => b.Name == "ClosePaneButton"));
        window.Close();
    }

    [AvaloniaFact]
    public void SplitCloseButtonsCloseTheChosenPane()
    {
        var window = OpenWindow(root);
        var vm = Field<ShellViewModel>(window, "vm");
        vm.Current.View = "Files";
        vm.Current.IsStart = false;
        vm.Current.Title = "Dokumenty";
        var leftTab = vm.Current;
        Render(window);
        Pump();

        Click(window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "SplitPaneButton"));
        Pump();
        Assert.True(vm.Split);
        var rightHost = Named<Border>(window, "PaneHostRight");
        Click(rightHost.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "ClosePaneButton"));
        Pump();
        Assert.False(vm.Split);
        Assert.Single(vm.Left.Tabs);
        Assert.Same(leftTab, vm.Left.Current);

        Click(window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "SplitPaneButton"));
        Pump();
        Assert.True(vm.Split);
        var rightTab = vm.Right!.Current;
        var leftHost = Named<Border>(window, "PaneHostLeft");
        Click(leftHost.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "ClosePaneButton"));
        Pump();
        Assert.False(vm.Split);
        Assert.Single(vm.Left.Tabs);
        Assert.Same(rightTab, vm.Current);
        window.Close();
    }

    [AvaloniaFact]
    public void SplitPanesStartEqualKeepResizedRatioAndRightTabsTouchDivider()
    {
        var window = OpenWindow(root);
        var vm = Field<ShellViewModel>(window, "vm");
        vm.Current.View = "Files";
        vm.Current.IsStart = false;
        Render(window);
        Pump();
        Click(window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "SplitPaneButton"));
        Pump();

        var workspace = Named<Grid>(window, "Workspace");
        var left = workspace.ColumnDefinitions[0];
        var right = workspace.ColumnDefinitions[2];
        Assert.InRange(Math.Abs(left.ActualWidth - right.ActualWidth), 0, 1);
        var rightTab = Named<Border>(window, "RightTabStrip").GetVisualDescendants().OfType<FlatTabSurface>().First();
        var rightX = rightTab.TranslatePoint(new Point(0, 0), workspace)!.Value.X;
        Assert.InRange(Math.Abs(rightX - (left.ActualWidth + 6)), 0, 1);

        left.Width = new GridLength(2, GridUnitType.Star);
        right.Width = new GridLength(1, GridUnitType.Star);
        workspace.InvalidateMeasure();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        while (Field<double>(window, "splitRatio") < 0.64 && watch.ElapsedMilliseconds < 2000) Pump();
        Assert.InRange(Field<double>(window, "splitRatio"), 0.64, 0.69);

        Render(window);
        Pump();
        var rebuilt = Named<Grid>(window, "Workspace");
        var total = rebuilt.ColumnDefinitions[0].ActualWidth + rebuilt.ColumnDefinitions[2].ActualWidth;
        var ratio = rebuilt.ColumnDefinitions[0].ActualWidth / total;
        Assert.InRange(ratio, 0.64, 0.69);
        window.Close();
    }

    [AvaloniaFact]
    public void OtherPaneToolbarIconsPointTowardTheOtherPanel()
    {
        var window = OpenWindow(root);
        var vm = Field<ShellViewModel>(window, "vm");
        vm.Current.View = "Files";
        vm.Current.IsStart = false;
        Render(window);
        Pump();
        Click(window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "SplitPaneButton"));
        Pump();
        Button NamedAction(string name) => window.GetVisualDescendants().OfType<Button>()
            .Single(b => AutomationProperties.GetName(b) == name);

        Assert.NotNull(NamedAction("Kopiuj do prawego panelu"));
        Assert.NotNull(NamedAction("Przenieś do prawego panelu"));
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<Button>(),
            b => AutomationProperties.GetName(b) == "Kopiuj do lewego panelu");

        Call(window, "ActivateGroup", vm.Right!);
        Pump();
        Assert.NotNull(NamedAction("Kopiuj do lewego panelu"));
        Assert.NotNull(NamedAction("Przenieś do lewego panelu"));
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<Button>(),
            b => AutomationProperties.GetName(b) == "Kopiuj do prawego panelu");
        window.Close();
    }

    [AvaloniaFact]
    public void ClosingOnlyLocationTabOpensStartWhileClosingOnlyStartClosesApplication()
    {
        var window = OpenWindow(root);
        var vm = Field<ShellViewModel>(window, "vm");
        var closeTab = (Action<TabState>)Delegate.CreateDelegate(
            typeof(Action<TabState>),
            window,
            typeof(MainWindow).GetMethod("CloseTab", BindingFlags.Instance | BindingFlags.NonPublic)!);
        vm.Current.IsStart = false;
        vm.Current.View = "Files";
        vm.Current.Title = "Dokumenty";
        Render(window);
        Pump();
        closeTab(vm.Current);
        Pump();
        Assert.True(window.IsVisible);
        Assert.Single(vm.Left.Tabs);
        Assert.True(vm.Current.IsStart);
        Assert.Equal("Start", vm.Current.Title);

        closeTab(vm.Current);
        Pump();
        Assert.False(window.IsVisible);
    }
}
