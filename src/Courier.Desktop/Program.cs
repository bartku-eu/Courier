using Avalonia; using Avalonia.Controls.ApplicationLifetimes; using Avalonia.Themes.Fluent;
namespace Courier;
class Program { [STAThread] public static void Main(string[] args)=>Build().StartWithClassicDesktopLifetime(args); public static AppBuilder Build()=>AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace(); }
class App:Application { public override void Initialize(){Styles.Add(new FluentTheme()); RequestedThemeVariant=Avalonia.Styling.ThemeVariant.Dark;} public override void OnFrameworkInitializationCompleted(){if(ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d)d.MainWindow=new MainWindow();base.OnFrameworkInitializationCompleted();} }
