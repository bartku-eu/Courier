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
            "home"=>"M3,11 L12,3 L21,11 M6,9 L6,21 L10,21 L10,15 L14,15 L14,21 L18,21 L18,9",
            "folder"=>"M3,7 L3,20 L21,20 L21,7 L12,7 L10,4 L3,4 Z",
            "file"=>"M5,3 L14,3 L19,8 L19,21 L5,21 Z M14,3 L14,8 L19,8 M8,12 L16,12 M8,16 L14,16",
            "server"=>"M4,3 L20,3 L20,10 L4,10 Z M4,14 L20,14 L20,21 L4,21 Z M7,6 L9,6 M7,17 L9,17",
            _=>"M9,2 L15,2 L16,5 L19,7 L22,8 L22,14 L19,15 L17,18 L16,21 L10,21 L9,18 L6,16 L3,15 L3,9 L6,8 L8,5 Z M16,12 A4,4 0 1 1 8,12 A4,4 0 1 1 16,12"
        };
        return new Viewbox { Width=size,Height=size,Child=new Canvas { Width=24,Height=24,Children={new Avalonia.Controls.Shapes.Path { Data=Geometry.Parse(data),Stroke=ink??Ink,StrokeThickness=1.6,StrokeLineCap=PenLineCap.Round,StrokeJoin=PenLineJoin.Round }} } };
    }
    Button ChromeButton(string icon,string label,Action action,double width=40)
    {
        var button=new Button { Content=Glyph(icon,width==26?12:16),Width=width,Height=36,Padding=new Thickness(0),Background=Brushes.Transparent,BorderThickness=new Thickness(0),HorizontalContentAlignment=HorizontalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center,VerticalAlignment=VerticalAlignment.Center };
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
        tabs=new StackPanel { Orientation=Orientation.Horizontal,Spacing=5,VerticalAlignment=VerticalAlignment.Bottom };
        foreach(var tab in vm.Tabs)
        {
            var active=tab==vm.Current;
            var row=new Grid { ColumnDefinitions=new ColumnDefinitions("*,28") };
            var caption=new Border { Background=Brushes.Transparent,Padding=new Thickness(14,0,10,0),Cursor=new Cursor(StandardCursorType.Hand) };
            var label=new StackPanel { Orientation=Orientation.Horizontal,Spacing=9,VerticalAlignment=VerticalAlignment.Center };label.Children.Add(Glyph(tab.IsStart?"home":tab.Title is "Settings" or "Ustawienia"?"settings":"folder",17,Accent));var text=Text(tab.Title,13);text.MaxWidth=135;text.TextTrimming=TextTrimming.CharacterEllipsis;label.Children.Add(text);caption.Child=label;row.Children.Add(caption);
            var close=ChromeButton("close",T("Zamknij kartę","Close tab"),()=>{vm.Close(tab);Render();},26);Grid.SetColumn(close,1);row.Children.Add(close);
            var surface=new Border { Tag=tab,Child=row,MinWidth=148,MaxWidth=220,Height=38,Margin=new Thickness(0,6,0,0),CornerRadius=new CornerRadius(9,9,0,0),Background=active?Brush.Parse(dark?"#101824":"#F5F9FF"):Brush.Parse(dark?"#481D3552":"#407EB7EB"),BorderBrush=active?Brush.Parse(dark?"#475F80":"#B7D2EF"):Brushes.Transparent,BorderThickness=new Thickness(1,1,1,0) };
            AutomationProperties.SetName(caption,tab.Title);EnableTabReordering(caption,surface,tab);tabs.Children.Add(surface);
        }
        tabs.Children.Add(ChromeButton("plus",T("Nowa karta","New tab"),()=>{vm.Add();Render();},36));
        var scroll=new ScrollViewer { Content=tabs,HorizontalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden,VerticalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };Grid.SetColumn(scroll,1);bar.Children.Add(scroll);
        var actions=new StackPanel { Orientation=Orientation.Horizontal,Spacing=0,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center };
        actions.Children.Add(ChromeButton("settings",T("Ustawienia","Settings"),()=>{vm.Current.Title=T("Ustawienia","Settings");vm.Current.IsStart=false;Render();}));actions.Children.Add(ChromeButton("minimize",T("Minimalizuj","Minimize"),()=>WindowState=WindowState.Minimized));actions.Children.Add(ChromeButton(WindowState==WindowState.Maximized?"restore":"maximize",T("Maksymalizuj / przywróć","Maximize / restore"),()=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized));actions.Children.Add(ChromeButton("close",T("Zamknij","Close"),Close));Grid.SetColumn(actions,2);bar.Children.Add(actions);
        bar.AddHandler(PointerPressedEvent,(_,e)=>{
            // Decorative children also belong to the drag area. Tabs and buttons own their gestures.
            for(var node=e.Source as Visual;node!=null&&node!=bar;node=node.GetVisualParent())if(node is Button || node is Border {Tag:TabState})return;
            if(!e.GetCurrentPoint(bar).Properties.IsLeftButtonPressed)return;
            if(e.ClickCount==2)WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;else BeginMoveDrag(e);e.Handled=true;
        },RoutingStrategies.Tunnel,true);
        return bar;
    }
    void EnableTabReordering(Border caption,Border surface,TabState tab)
    {
        Point? start=null;bool dragging=false;
        void Reset(){start=null;dragging=false;surface.RenderTransform=null;surface.Opacity=1;surface.ZIndex=0;}
        caption.PointerPressed+=(_,e)=>{if(!e.GetCurrentPoint(caption).Properties.IsLeftButtonPressed)return;start=e.GetPosition(tabs);e.Pointer.Capture(caption);e.Handled=true;};
        caption.PointerMoved+=(_,e)=>{
            if(start is not {} origin)return;var delta=e.GetPosition(tabs).X-origin.X;if(Math.Abs(delta)>6)dragging=true;
            if(dragging){surface.RenderTransform=new TranslateTransform(delta,0);surface.Opacity=.8;surface.ZIndex=10;}
        };
        caption.PointerReleased+=(_,e)=>{
            if(start is null)return;var moved=dragging;var x=e.GetPosition(tabs).X;
            var destination=tabs.Children.OfType<Border>().Select((b,i)=>(Index:i,Distance:Math.Abs(b.Bounds.Center.X-x))).OrderBy(v=>v.Distance).First().Index;
            Reset();e.Pointer.Capture(null);e.Handled=true;if(moved)vm.MoveTab(tab,destination);else vm.Select(tab);Render();
        };
        caption.PointerCaptureLost+=(_,_)=>Reset();
    }
}
