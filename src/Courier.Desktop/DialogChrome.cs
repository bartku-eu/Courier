using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.VisualTree;
namespace Courier;
public partial class MainWindow {
 void ApplyDialogChrome(Window dialog,Control content){
  dialog.Icon=Icon;dialog.Background=Brushes.Transparent;dialog.TransparencyBackgroundFallback=Surface;
  dialog.TransparencyLevelHint=new[]{WindowTransparencyLevel.AcrylicBlur,WindowTransparencyLevel.Blur,WindowTransparencyLevel.None};
  dialog.ExtendClientAreaToDecorationsHint=true;dialog.ExtendClientAreaChromeHints=ExtendClientAreaChromeHints.NoChrome;dialog.ExtendClientAreaTitleBarHeightHint=44;
  var shell=new Grid{RowDefinitions=new RowDefinitions("44,*")};
  var bar=new Grid{ColumnDefinitions=new ColumnDefinitions("*,Auto"),Background=Brush.Parse(dark?"#9C18283E":"#ADE3EFFC")};
  var heading=new StackPanel{Orientation=Orientation.Horizontal,Spacing=10,Margin=new Thickness(14,0),VerticalAlignment=VerticalAlignment.Center};heading.Children.Add(Logo(24));var title=Text(dialog.Title??"Courier",14);title.FontWeight=FontWeight.SemiBold;heading.Children.Add(title);bar.Children.Add(heading);
  var buttons=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
  buttons.Children.Add(ChromeButton("minimize",T("Minimalizuj","Minimize"),()=>dialog.WindowState=WindowState.Minimized,40,Brush.Parse("#53A7FF")));
  if(dialog.CanResize)buttons.Children.Add(ChromeButton("maximize",T("Maksymalizuj / przywróć","Maximize / restore"),()=>dialog.WindowState=dialog.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized,40,Brush.Parse("#45CD87")));
  buttons.Children.Add(ChromeButton("close",T("Zamknij","Close"),dialog.Close,40,Brush.Parse("#F36678")));Grid.SetColumn(buttons,1);bar.Children.Add(buttons);shell.Children.Add(bar);
  bar.AddHandler(PointerPressedEvent,(_,e)=>{for(var v=e.Source as Visual;v!=null&&v!=bar;v=v.GetVisualParent())if(v is Button)return;if(!e.GetCurrentPoint(bar).Properties.IsLeftButtonPressed)return;if(e.ClickCount==2&&dialog.CanResize)dialog.WindowState=dialog.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;else dialog.BeginMoveDrag(e);e.Handled=true;},RoutingStrategies.Tunnel,true);
  var body=new Border{Background=Surface,Child=content};Grid.SetRow(body,1);shell.Children.Add(body);
  var frame=new Border{CornerRadius=new CornerRadius(10),ClipToBounds=true,BorderThickness=new Thickness(1),BorderBrush=Line,Child=shell};dialog.Content=frame;
  void Insets(){frame.Margin=dialog.WindowState==WindowState.Maximized?dialog.OffScreenMargin:new Thickness(0);frame.CornerRadius=new CornerRadius(dialog.WindowState==WindowState.Maximized?0:10);}
  dialog.PropertyChanged+=(_,e)=>{if(e.Property==Window.WindowStateProperty)Insets();};dialog.Opened+=(_,_)=>Insets();_ = new TransientScrollBars(dialog);
 }
}
