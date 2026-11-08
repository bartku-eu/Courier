using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Controls.Presenters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Avalonia.Automation;
namespace Courier;
public partial class MainWindow
{
    void UpdateInsets() { layout.Margin=WindowState==WindowState.Maximized?OffScreenMargin:new Thickness(0); }
    Control Glyph(string name,double size=18,IBrush? ink=null)
    {
        var data=name switch {
            "close"=>"M5,5 L19,19 M19,5 L5,19",
            "minimize"=>"M5,12 L19,12",
            "maximize"=>"M5,5 L19,5 L19,19 L5,19 Z",
            "restore"=>"M8,5 L19,5 L19,16 M5,8 L16,8 L16,19 L5,19 Z",
            "plus"=>"M12,4 L12,20 M4,12 L20,12",
            "back"=>"M19,12 L5,12 M11,6 L5,12 L11,18",
            "forward"=>"M5,12 L19,12 M13,6 L19,12 L13,18",
            "up"=>"M12,20 L12,4 M6,10 L12,4 L18,10",
            "refresh"=>"M20,10 A8,8 0 1 0 20,16 M20,4 L20,10 L14,10",
            "split"=>"M3,4 L21,4 L21,20 L3,20 Z M12,4 L12,20",
            "single"=>"M3,4 L21,4 L21,20 L3,20 Z",
            "copy"=>"M9,8 L21,8 L21,21 L9,21 Z M15,8 L15,3 L3,3 L3,16 L9,16",
            "cut"=>"M8,9 L20,21 M8,15 L20,3 M9,6 A3,3 0 1 1 3,6 A3,3 0 1 1 9,6 M9,18 A3,3 0 1 1 3,18 A3,3 0 1 1 9,18",
            "paste"=>"M8,5 L4,5 L4,21 L20,21 L20,5 L16,5 M8,3 L16,3 L16,7 L8,7 Z",
            "rename"=>"M4,8 L4,18 L13,18 M4,8 L13,8 M17,3 L17,22 M14,3 L20,3 M14,22 L20,22",
            "delete"=>"M3,6 L21,6 M9,3 L15,3 L16,6 M6,6 L7,21 L17,21 L18,6 M10,10 L10,17 M14,10 L14,17",
            "copy-other"=>"M3,4 L12,4 L12,20 L3,20 Z M8,12 L22,12 M17,7 L22,12 L17,17",
            "move-other"=>"M3,7 L10,7 M3,12 L22,12 M3,17 L10,17 M17,7 L22,12 L17,17",
            "chevron"=>"M6,9 L12,15 L18,9",
            "home"=>"M3,11 L12,3 L21,11 M6,9 L6,21 L10,21 L10,15 L14,15 L14,21 L18,21 L18,9",
            "folder"=>"M3,7 L3,20 L21,20 L21,7 L12,7 L10,4 L3,4 Z",
            "file"=>"M5,3 L14,3 L19,8 L19,21 L5,21 Z M14,3 L14,8 L19,8 M8,12 L16,12 M8,16 L14,16",
            "server"=>"M4,3 L20,3 L20,10 L4,10 Z M4,14 L20,14 L20,21 L4,21 Z M7,6 L9,6 M7,17 L9,17",
            _=>"M9,3 L15,3 L15.7,5.5 L17.4,6.5 L20,6 L23,11 L21,13 L21,15 L23,17 L20,22 L17.4,21.5 L15.7,22.5 L15,25 L9,25 L8.3,22.5 L6.6,21.5 L4,22 L1,17 L3,15 L3,13 L1,11 L4,6 L6.6,6.5 L8.3,5.5 Z"
        };
        if(name=="settings") {
            var points=Enumerable.Range(0,32).Select(i=>{var a=(i*11.25-5.625)*Math.PI/180;var r=i%4 is 1 or 2?10:8;return (12+r*Math.Cos(a)).ToString(System.Globalization.CultureInfo.InvariantCulture)+","+(12+r*Math.Sin(a)).ToString(System.Globalization.CultureInfo.InvariantCulture);});
            data="M"+string.Join(" L",points)+" Z M15.5,12 A3.5,3.5 0 1 1 8.5,12 A3.5,3.5 0 1 1 15.5,12";
        }
        return new Viewbox { Width=size,Height=size,Child=new Canvas { Width=24,Height=24,Children={new Avalonia.Controls.Shapes.Path { Data=Geometry.Parse(data),Stroke=ink??Ink,StrokeThickness=1.6,StrokeLineCap=PenLineCap.Round,StrokeJoin=PenLineJoin.Round }} } };
    }
    Button ChromeButton(string icon,string label,Action action,double width=40,IBrush? ink=null)
    {
        var button=new Button { Content=Glyph(icon,width==26?12:18,ink),Width=width,Height=36,Padding=new Thickness(0),Background=Brushes.Transparent,BorderThickness=new Thickness(0),HorizontalContentAlignment=HorizontalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center,VerticalAlignment=VerticalAlignment.Center };
        button.Template=new FuncControlTemplate<Button>((owner,_)=>{
            var highlight=new Border { CornerRadius=new CornerRadius(5),Margin=new Thickness(2),Child=new ContentPresenter { Content=owner.Content,HorizontalContentAlignment=HorizontalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center } };
            void Update()=>highlight.Background=owner.IsPointerOver?Brush.Parse(icon=="close"?"#45E55B70":dark?"#283E91D9":"#25218BEE"):Brushes.Transparent;
            owner.PropertyChanged+=(_,e)=>{if(e.Property==IsPointerOverProperty)Update();};Update();return highlight;
        });
        ToolTip.SetTip(button,label);AutomationProperties.SetName(button,label);button.Click+=(_,_)=>action();return button;
    }
    Control BuildTitleBar()
    {
        var bar=new Grid { Name="TitleBar",ColumnDefinitions=new ColumnDefinitions("132,*,172"),Background=Brush.Parse(dark?"#9C18283E":"#ADE3EFFC") };
        var brand=new StackPanel { Orientation=Orientation.Horizontal,Spacing=9,Margin=new Thickness(14,0),VerticalAlignment=VerticalAlignment.Center };brand.Children.Add(Logo(24));var title=Text("Courier",14);title.FontWeight=FontWeight.SemiBold;brand.Children.Add(title);bar.Children.Add(brand);
        tabs=new StackPanel { Orientation=Orientation.Horizontal,Spacing=0,Margin=new Thickness(10,0,8,0),VerticalAlignment=VerticalAlignment.Stretch };
        foreach(var tab in vm.Tabs)
        {
            var active=tab==vm.Current;
            var row=new Grid { ColumnDefinitions=new ColumnDefinitions("*,28") };
            var caption=new Border { Background=Brushes.Transparent,Padding=new Thickness(14,0,10,0),Cursor=new Cursor(StandardCursorType.Hand) };
            var label=new StackPanel { Orientation=Orientation.Horizontal,Spacing=9,VerticalAlignment=VerticalAlignment.Center };label.Children.Add(Glyph(tab.IsStart?"home":tab.Title is "Settings" or "Ustawienia"?"settings":"folder",17,Accent));var text=Text(tab.Title,13);text.MaxWidth=135;text.TextTrimming=TextTrimming.CharacterEllipsis;label.Children.Add(text);caption.Child=label;row.Children.Add(caption);
            var close=ChromeButton("close",T("Zamknij kartę","Close tab"),()=>{vm.Close(tab);Render();},26);Grid.SetColumn(close,1);row.Children.Add(close);
            var surface=new EdgeTabSurface { IsActive=active,ZIndex=active?1:0, Tag=tab,Child=row,MinWidth=148,MaxWidth=220,Height=38,Margin=new Thickness(0,6,0,0),TabFill=active?Brush.Parse(dark?"#101824":"#F5F9FF"):Brush.Parse(dark?"#481D3552":"#407EB7EB"),Outline=active?Brush.Parse(dark?"#475F80":"#B7D2EF"):Brushes.Transparent };
            bool middlePressed=false;
            surface.AddHandler(PointerPressedEvent,(_,e)=>{if(e.GetCurrentPoint(surface).Properties.IsMiddleButtonPressed){middlePressed=true;e.Pointer.Capture(surface);e.Handled=true;}},RoutingStrategies.Tunnel,true);
            surface.AddHandler(PointerReleasedEvent,(_,e)=>{if(!middlePressed||e.InitialPressMouseButton!=MouseButton.Middle)return;middlePressed=false;var inside=new Rect(surface.Bounds.Size).Contains(e.GetPosition(surface));e.Pointer.Capture(null);e.Handled=true;if(inside){vm.Close(tab);Render();}},RoutingStrategies.Tunnel,true);
            surface.PointerCaptureLost+=(_,_)=>middlePressed=false;
            AutomationProperties.SetName(caption,tab.Title);EnableTabReordering(caption,surface,tab);tabs.Children.Add(surface);
        }
        var add=ChromeButton("plus",T("Nowa karta","New tab"),()=>{vm.Add();Render();},36);add.Margin=new Thickness(8,0,0,0);tabs.Children.Add(add);
        var scroll=new ScrollViewer { Content=tabs,HorizontalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden,VerticalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };Grid.SetColumn(scroll,1);bar.Children.Add(scroll);
        var actions=new StackPanel { Orientation=Orientation.Horizontal,Spacing=0,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center };
        actions.Children.Add(ChromeButton("settings",T("Ustawienia","Settings"),()=>{vm.Current.Title=T("Ustawienia","Settings");vm.Current.IsStart=false;Render();}));actions.Children.Add(ChromeButton("minimize",T("Minimalizuj","Minimize"),()=>WindowState=WindowState.Minimized,40,Brush.Parse("#53A7FF")));actions.Children.Add(ChromeButton(WindowState==WindowState.Maximized?"restore":"maximize",T("Maksymalizuj / przywróć","Maximize / restore"),()=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized,40,Brush.Parse("#45CD87")));actions.Children.Add(ChromeButton("close",T("Zamknij","Close"),Close,40,Brush.Parse("#F36678")));Grid.SetColumn(actions,2);bar.Children.Add(actions);
        bar.AddHandler(PointerPressedEvent,(_,e)=>{
            // Decorative children also belong to the drag area. Tabs and buttons own their gestures.
            for(var node=e.Source as Visual;node!=null&&node!=bar;node=node.GetVisualParent())if(node is Button || node is EdgeTabSurface)return;
            if(!e.GetCurrentPoint(bar).Properties.IsLeftButtonPressed)return;
            if(e.ClickCount==2)WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;else BeginMoveDrag(e);e.Handled=true;
        },RoutingStrategies.Tunnel,true);
        return bar;
    }
    void EnableTabReordering(Border caption,EdgeTabSurface surface,TabState tab)
    {
        Point? start=null;bool dragging=false;
        void Reset(){start=null;dragging=false;surface.RenderTransform=null;surface.Opacity=1;surface.ZIndex=tab==vm.Current?1:0;}
        caption.PointerPressed+=(_,e)=>{if(!e.GetCurrentPoint(caption).Properties.IsLeftButtonPressed)return;start=e.GetPosition(tabs);e.Pointer.Capture(caption);e.Handled=true;};
        caption.PointerMoved+=(_,e)=>{
            if(start is not {} origin)return;var delta=e.GetPosition(tabs).X-origin.X;if(Math.Abs(delta)>6)dragging=true;
            if(dragging){surface.RenderTransform=new TranslateTransform(delta,0);surface.Opacity=.8;surface.ZIndex=10;}
        };
        caption.PointerReleased+=(_,e)=>{
            if(start is null)return;var moved=dragging;var x=e.GetPosition(tabs).X;
            var destination=tabs.Children.OfType<EdgeTabSurface>().Select((b,i)=>(Index:i,Distance:Math.Abs(b.Bounds.Center.X-x))).OrderBy(v=>v.Distance).First().Index;
            Reset();e.Pointer.Capture(null);e.Handled=true;if(moved)vm.MoveTab(tab,destination);else vm.Select(tab);Render();
        };
        caption.PointerCaptureLost+=(_,_)=>Reset();
    }
}
