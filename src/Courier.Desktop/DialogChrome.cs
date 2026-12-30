using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
namespace Courier;
public partial class MainWindow {
 void ApplyDialogChrome(Window dialog,Control content){
  dialog.Icon=Icon;dialog.Background=PageSurface;dialog.TransparencyBackgroundFallback=PageSurface;
  dialog.ExtendClientAreaToDecorationsHint=true;dialog.ExtendClientAreaChromeHints=ExtendClientAreaChromeHints.NoChrome;dialog.ExtendClientAreaTitleBarHeightHint=UiTokens.TitleBarHeight;
  var shell=new Grid{RowDefinitions=new RowDefinitions($"{UiTokens.TitleBarHeight},*")};
  var bar=new Grid{ColumnDefinitions=new ColumnDefinitions("*,Auto"),Background=TitleSurface};
  var heading=new StackPanel{Orientation=Orientation.Horizontal,Spacing=10,Margin=new Thickness(14,0),VerticalAlignment=VerticalAlignment.Center};heading.Children.Add(Logo(22));var title=Text(dialog.Title??"Courier",14);title.FontWeight=FontWeight.SemiBold;heading.Children.Add(title);bar.Children.Add(heading);
  var buttons=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
  buttons.Children.Add(ChromeButton("minimize",T("Minimalizuj","Minimize"),()=>dialog.WindowState=WindowState.Minimized,40,Brush.Parse("#53A7FF")));
  if(dialog.CanResize)buttons.Children.Add(ChromeButton("maximize",T("Maksymalizuj / przywróć","Maximize / restore"),()=>dialog.WindowState=dialog.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized,40,Brush.Parse("#45CD87")));
  buttons.Children.Add(ChromeButton("close",T("Zamknij","Close"),dialog.Close,40,Brush.Parse("#F36678")));Grid.SetColumn(buttons,1);bar.Children.Add(buttons);
  var titleDivider=new Border{Name="TitleBarDivider",Height=1,VerticalAlignment=VerticalAlignment.Bottom,Background=Line,Opacity=0.45,IsHitTestVisible=false};Grid.SetColumnSpan(titleDivider,2);bar.Children.Add(titleDivider);shell.Children.Add(bar);
  AttachMoveDrag(dialog,bar,dialog.CanResize);
  var body=new Border{Background=Surface,Child=content};Grid.SetRow(body,1);shell.Children.Add(body);
  var frame=new Border{CornerRadius=new CornerRadius(UiTokens.DialogRadius),ClipToBounds=true,BorderThickness=new Thickness(1),BorderBrush=Line,Child=shell};dialog.Content=frame;
  void Insets(){frame.Margin=dialog.WindowState==WindowState.Maximized?dialog.OffScreenMargin:new Thickness(0);frame.CornerRadius=new CornerRadius(UiTokens.DialogRadius);}
  void PostInsets()=>Dispatcher.UIThread.Post(Insets);
  dialog.PropertyChanged+=(_,e)=>{if(e.Property==Window.WindowStateProperty||e.Property?.Name=="RenderScaling")PostInsets();};dialog.PositionChanged+=(_,_)=>PostInsets();dialog.Opened+=(_,_)=>{Insets();PostInsets();};_ = new TransientScrollBars(dialog);
 }
}
