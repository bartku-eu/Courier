using System.Diagnostics;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Courier;
using Courier.Core;

namespace Courier.Screenshots;

/// <summary>
/// Renders the main Courier windows off-screen with Avalonia.Headless and saves PNG files
/// used by the project documentation. Run from the repository root:
/// dotnet run --project tools/Courier.Screenshots -c Release -- docs/screenshots
/// </summary>
internal static class Program
{
    static readonly Dictionary<string, string> Captured = new();

    static int Main(string[] args)
    {
        var output = Path.GetFullPath(args.Length > 0 ? args[0] : "docs/screenshots");
        Directory.CreateDirectory(output);

        var sample = SampleData.Create();

        var lifetime = new ClassicDesktopStyleApplicationLifetime { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        AppBuilder.Configure<App>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .UseSkia()
            .SetupWithLifetime(lifetime);

        // 1. Start page, dark theme, saved favorites and recent folders.
        var dark = OpenWindow(sample, ThemeChoice.Dark, "dark");
        Capture(dark, output, "01-start-dark.png", darkTheme: true);
        var startVm = Field<ShellViewModel>(dark, "vm");
        startVm.Add();
        Call(dark, "ConfigureNewTab");
        Call(dark, "Render");
        Pump();
        Capture(dark, output, "12-new-tab-dark.png", darkTheme: true);
        var manyVm = Field<ShellViewModel>(dark, "vm");
        for (var i = 0; i < 7; i++) { var added = manyVm.Add(); Call(dark, "ConfigureNewTab", added); }
        for (var i = 0; i < manyVm.Left.Tabs.Count; i++) manyVm.Left.Tabs[i].Title = i == 0 ? "Start" : "Dokumenty " + i;
        manyVm.Select(manyVm.Left.Tabs[0]);
        Call(dark, "Render");
        Pump();
        Capture(dark, output, "13-many-tabs-dark.png", darkTheme: true);
        dark.Close();
        Pump();

        // 2. Single local explorer.
        dark = OpenWindow(sample, ThemeChoice.Dark, "dark");
        ShowExplorer(dark, sample, split: false);
        Capture(dark, output, "02-explorer-dark.png", darkTheme: true);
        Call(dark, "ToggleTitleSearch");
        var searchBox = Field<TextBox?>(dark, "titleSearchBox");
        if (searchBox != null) searchBox.Text = "faktury";
        Pump();
        Capture(dark, output, "09-search-open-dark.png", darkTheme: true);
        Call(dark, "CloseTitleSearch");
        var explorerVm = Field<ShellViewModel>(dark, "vm");
        explorerVm.Current.Panel.ShowHidden = true;
        Call(dark, "Render");
        Pump();
        Capture(dark, output, "10-hidden-files-dark.png", darkTheme: true);
        var pick = dark.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Flyout is MenuFlyout && Avalonia.Automation.AutomationProperties.GetName(b)?.Contains("Wybierz") == true);
        if (pick?.Flyout != null) { pick.Flyout.ShowAt(pick); Pump(); Capture(dark, output, "11-location-menu-dark.png", darkTheme: true); pick.Flyout.Hide(); Pump(); }
        dark.Close();
        Pump();

        // 3. Split view with two independent local panels.
        dark = OpenWindow(sample, ThemeChoice.Dark, "dark");
        Resize(dark, 1280, 820);
        ShowExplorer(dark, sample, split: true);
        Capture(dark, output, "03-split-dark.png", darkTheme: true);
        var splitVm = Field<ShellViewModel>(dark, "vm");
        var leftActive = splitVm.Left.Current;
        var leftExtra = splitVm.Left.Add();
        leftExtra.Title = "Start";
        splitVm.Left.Select(leftActive);
        var rightActive = splitVm.Right!.Current;
        var rightExtra = new TabState { Title = "Start" };
        splitVm.Right.Tabs.Add(rightExtra);
        splitVm.Right.Select(rightActive);
        splitVm.SelectGroup(true);
        Call(dark, "Render");
        Pump();
        Capture(dark, output, "19-split-tabs-dark.png", darkTheme: true);
        dark.Close();
        Pump();

        // 4. Saved locations.
        dark = OpenWindow(sample, ThemeChoice.Dark, "dark");
        Call(dark, "OpenPage", "Locations");
        Pump();
        Capture(dark, output, "04-locations-dark.png", darkTheme: true);
        dark.Close();
        Pump();

        // 5. Settings: general, appearance, shortcuts, connections and about sections.
        dark = OpenWindow(sample, ThemeChoice.Dark, "dark");
        Call(dark, "OpenPage", "Settings");
        Pump();
        Capture(dark, output, "05-settings-dark.png", darkTheme: true);
        SetField(dark, "section", "Wygląd"); Call(dark, "Render"); Pump();
        Capture(dark, output, "14-settings-appearance-dark.png", darkTheme: true);
        SetField(dark, "section", "Skróty"); Call(dark, "Render"); Pump();
        Capture(dark, output, "15-settings-shortcuts-dark.png", darkTheme: true);
        SetField(dark, "section", "Połączenia"); Call(dark, "Render"); Pump();
        Capture(dark, output, "16-settings-connections-dark.png", darkTheme: true);
        SetField(dark, "section", "O aplikacji"); Call(dark, "Render"); Pump();
        Capture(dark, output, "17-settings-about-dark.png", darkTheme: true);
        dark.Close();
        Pump();

        // 6. Transfer queue with a completed local copy.
        dark = OpenWindow(sample, ThemeChoice.Dark, "dark");
        Resize(dark, 1280, 900);
        ShowExplorer(dark, sample, split: true);
        RunTransfer(dark, sample);
        Capture(dark, output, "06-transfer-queue-dark.png", darkTheme: true);
        dark.Close();
        Pump();

        // 7. New SFTP location dialog.
        dark = OpenWindow(sample, ThemeChoice.Dark, "dark");
        CaptureLocationDialog(lifetime, dark, output, "07-new-location-sftp-dark.png");
        dark.Close();
        Pump();

        // 8. Start page and settings, light theme.
        var light = OpenWindow(sample, ThemeChoice.Light, "light");
        Capture(light, output, "08-start-light.png", darkTheme: false);
        Call(light, "OpenPage", "Settings"); Pump();
        Capture(light, output, "18-settings-light.png", darkTheme: false);
        SetField(light, "section", "O aplikacji"); Call(light, "Render"); Pump();
        Capture(light, output, "20-settings-about-light.png", darkTheme: false);
        light.Close();
        Pump();

        foreach (var (name, size) in Captured) Console.WriteLine($"{name}  {size}");
        return 0;
    }

    static Window OpenWindow(Sample sample, ThemeChoice theme, string suffix)
    {
        var statePath = Path.Combine(sample.Root, $"state-{suffix}.json");
        File.WriteAllText(statePath, StateStore.Serialize(SampleData.State(sample, theme)));
        var window = new MainWindow(new LocalFileProvider(), new StateStore(statePath));
        window.Show();
        PumpUntil(() => Field<bool>(window, "stateInitialized"), 15000);
        Pump();
        return window;
    }

    static void Resize(Window window, double width, double height)
    {
        window.Width = width;
        window.Height = height;
        Pump();
    }

    static void ShowExplorer(Window window, Sample sample, bool split)
    {
        var vm = Field<ShellViewModel>(window, "vm");
        var tab = vm.Current;
        tab.IsStart = false;
        tab.View = "Files";
        tab.Title = "Dokumenty";
        ConfigurePanel(tab.Panel, sample.Documents);
        if (split)
        {
            var rightGroup = new PaneGroup(false);
            var rightTab = new TabState { View = "Files", IsStart = false, Title = "Projekty" };
            ConfigurePanel(rightTab.Panel, sample.Projects);
            rightGroup.Tabs.Add(rightTab);
            rightGroup.Select(rightTab);
            vm.AttachRight(rightGroup, false);
        }

        Call(window, "Render");
        PumpUntil(() => tab.Panel.Loaded && (!split || vm.Right!.Current.Panel.Loaded), 15000);

        tab.Panel.Selected.Add(Path.Combine(sample.Documents, "Prezentacja firmy.pptx"));
        tab.Panel.Selected.Add(Path.Combine(sample.Documents, "Notatki ze spotkania.txt"));
        if (split) vm.Right!.Current.Panel.Selected.Add(Path.Combine(sample.Projects, "Budżet 2026.xlsx"));
        Call(window, "Render");
        Pump();
    }

    static void ConfigurePanel(PanelState panel, string path)
    {
        panel.Path = path;
        panel.Loaded = false;
        panel.Filter = "";
        panel.Selected.Clear();
        panel.Back.Clear();
        panel.Forward.Clear();
    }

    static void RunTransfer(Window window, Sample sample)
    {
        var queue = Field<TransferQueue>(window, "transfers");
        var files = (IFileEndpoint)Field<IFileProvider>(window, "files");
        queue.Enqueue(new[]
        {
            new TransferRequest(files, Path.Combine(sample.Documents, "Prezentacja firmy.pptx"), files, sample.Projects)
        });
        PumpUntil(() => queue.Snapshot().Any(s => s.State is TransferState.Completed or TransferState.Failed), 20000);
        Call(window, "UpdateTransfers");
        PumpUntil(() => window.GetVisualDescendants().OfType<ProgressBar>().Any(), 5000);
        Pump();
    }

    static void CaptureLocationDialog(IClassicDesktopStyleApplicationLifetime lifetime, Window owner, string output, string fileName)
    {
        var pending = CallTask(owner, "EditLocationAsync", (SavedLocation?)null);
        Window? dialog = null;
        PumpUntil(() => (dialog = lifetime.Windows.FirstOrDefault(w => w.Title == "Nowa lokalizacja")) != null, 5000);

        var active = dialog!;
        var kind = active.GetVisualDescendants().OfType<ComboBox>()
            .FirstOrDefault(c => c.ItemsSource?.Cast<object>().Any(i => i?.ToString() == "Serwer SFTP") == true);
        if (kind != null) kind.SelectedIndex = 1;
        SetText(active, "np. Projekty", "Serwer produkcyjny");
        SetText(active, "Host / adres IP", "sftp.example.com");
        SetText(active, "Użytkownik", "deploy");
        SetText(active, "Folder początkowy: /home/user (opcjonalnie)", "/srv/app");
        PumpUntil(() => active.GetVisualDescendants().OfType<TextBox>().Any(t => t.Text == "sftp.example.com"), 3000);

        Capture(active, output, fileName, darkTheme: true);
        active.Close();
        PumpUntil(() => pending.IsCompleted, 5000);
    }

    static void SetText(Window window, string watermark, string value)
    {
        var box = window.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(t => t.Watermark?.ToString() == watermark);
        box?.SetCurrentValue(TextBox.TextProperty, value);
    }

    static void Capture(Window window, string output, string fileName, bool darkTheme)
    {
        Pump();
        var frame = window.CaptureRenderedFrame() ?? throw new InvalidOperationException("No rendered frame for " + fileName);
        frame.Save(Path.Combine(output, fileName));
        Captured[fileName] = $"{frame.PixelSize.Width}x{frame.PixelSize.Height}";
    }

    static void Pump()
    {
        for (var i = 0; i < 3; i++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
        Dispatcher.UIThread.RunJobs();
    }

    static void PumpUntil(Func<bool> condition, int timeoutMs = 5000)
    {
        var watch = Stopwatch.StartNew();
        while (!condition() && watch.ElapsedMilliseconds < timeoutMs)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Thread.Sleep(10);
        }
        Pump();
    }

    static object? Call(object target, string method, params object?[] args) =>
        FindMethod(target.GetType(), method, args.Length).Invoke(target, args);

    static Task CallTask(object target, string method, params object?[] args) =>
        (Task)FindMethod(target.GetType(), method, args.Length).Invoke(target, args)!;

    static MethodInfo FindMethod(Type type, string name, int parameters) =>
        type.GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            .FirstOrDefault(m => m.Name == name && m.GetParameters().Length == parameters && m.DeclaringType == type)
        ?? type.GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            .FirstOrDefault(m => m.Name == name && m.GetParameters().Length == parameters)
        ?? throw new MissingMethodException(type.Name, name);

    static void SetField(object target, string name, object? value) =>
        (target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            ?? throw new MissingFieldException(target.GetType().Name, name)).SetValue(target, value);

    static T Field<T>(object target, string name) =>
        (T)(target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(target)
            ?? throw new MissingFieldException(target.GetType().Name, name));
}

internal sealed record Sample(string Root, string Documents, string Projects);

internal static class SampleData
{
    const string Marker = ".courier-screenshot-demo";

    static string RootDirectory => Environment.GetEnvironmentVariable("COURIER_SCREENSHOT_ROOT")
        ?? (OperatingSystem.IsWindows()
            ? Path.Combine(Path.GetTempPath(), "courier-screenshot-demo")
            : "/home/courier");

    public static Sample Create()
    {
        var root = RootDirectory;
        if (Directory.Exists(root))
        {
            if (!File.Exists(Path.Combine(root, Marker)))
                throw new IOException($"Refusing to delete {root}: it was not created by this screenshot tool.");
            Directory.Delete(root, true);
        }
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, Marker), "Synthetic demo data for Courier screenshots.\n");
        var documents = Directory.CreateDirectory(Path.Combine(root, "Dokumenty")).FullName;
        var projects = Directory.CreateDirectory(Path.Combine(root, "Projekty")).FullName;
        Directory.CreateDirectory(Path.Combine(documents, "Faktury"));
        Directory.CreateDirectory(Path.Combine(documents, "Umowy"));
        Directory.CreateDirectory(Path.Combine(projects, "Courier"));
        Directory.CreateDirectory(Path.Combine(projects, "Termsy"));
        File.WriteAllText(Path.Combine(documents, "Notatki ze spotkania.txt"), "Courier — notatki\n");
        File.WriteAllBytes(Path.Combine(documents, "Umowa ramowa 2026.pdf"), new byte[184_320]);
        File.WriteAllBytes(Path.Combine(documents, "Prezentacja firmy.pptx"), new byte[2_310_144]);
        File.WriteAllText(Path.Combine(projects, "README.md"), "# Projekty\n");
        File.WriteAllBytes(Path.Combine(projects, "Budżet 2026.xlsx"), new byte[48_128]);
        Stamp(documents, new DateTime(2026, 11, 18, 9, 14, 0));
        Stamp(projects, new DateTime(2026, 11, 20, 16, 42, 0));
        return new Sample(root, documents, projects);
    }

    static void Stamp(string directory, DateTime time)
    {
        foreach (var entry in Directory.EnumerateFileSystemEntries(directory, "*", SearchOption.AllDirectories))
            if (File.Exists(entry)) File.SetLastWriteTime(entry, time.AddHours(entry.Length % 7));
        foreach (var entry in Directory.EnumerateFileSystemEntries(directory, "*", SearchOption.AllDirectories).OrderByDescending(p => p.Length))
            if (Directory.Exists(entry)) Directory.SetLastWriteTime(entry, time);
        Directory.SetLastWriteTime(directory, time);
    }

    public static ApplicationState State(Sample sample, ThemeChoice theme) => new()
    {
        Locations = new List<SavedLocation>
        {
            new() { Name = "Dokumenty", Kind = LocationKind.Local, LocalPath = sample.Documents, Favorite = true },
            new() { Name = "Projekty", Kind = LocationKind.Local, LocalPath = sample.Projects, Favorite = true },
            new() { Name = "Serwer produkcyjny", Kind = LocationKind.Sftp, Host = "sftp.example.com", Port = 22, Username = "deploy", RemotePath = "/srv/app", Favorite = true },
            new() { Name = "Backup NAS", Kind = LocationKind.Sftp, Host = "192.168.1.20", Port = 22, Username = "backup", RemotePath = "/volume1/courier" }
        },
        Preferences = new UserPreferences { Theme = theme, Language = "pl" },
        Recent = new List<RecentLocation>
        {
            new(sample.Documents, DateTimeOffset.UtcNow.AddMinutes(-12)),
            new(Path.Combine(sample.Projects, "Courier"), DateTimeOffset.UtcNow.AddHours(-3)),
            new(Path.Combine(sample.Documents, "Faktury"), DateTimeOffset.UtcNow.AddDays(-1))
        }
    };
}
