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
    TextBox? titleSearchBox; Border? titleSearchFrame; Button? titleSearchButton; Button? titleHiddenButton; bool titleSearchOpen, syncingTitleSearch;
    bool IsExplorerTab => !vm.Current.IsStart && vm.Current.View=="Files";
    void UpdateInsets() { layout.Margin=WindowState==WindowState.Maximized?OffScreenMargin:new Thickness(0); }
    Control Glyph(string name,double size=18,IBrush? ink=null)
    {
        // Outline icon family: 24x24 grid, 1.6 DIP stroke, rounded caps and joins.
        var data=name switch {
            "close"=>"M6,6 L18,18 M18,6 L6,18",
            "minimize"=>"M5,12 L19,12",
            "maximize"=>"M5,5 L19,5 L19,19 L5,19 Z",
            "restore"=>"M8,5 L19,5 L19,16 M5,8 L16,8 L16,19 L5,19 Z",
            "plus"=>"M12,5 L12,19 M5,12 L19,12",
            "back"=>"M19,12 L5,12 M11,6 L5,12 L11,18",
            "forward"=>"M5,12 L19,12 M13,6 L19,12 L13,18",
            "up"=>"M12,20 L12,4 M6,10 L12,4 L18,10",
            "refresh"=>"M20,10 A8,8 0 1 0 20,16 M20,4 L20,10 L14,10",
            "split"=>"M4,5 L20,5 L20,19 L4,19 Z M12,5 L12,19",
            "single"=>"M4,5 L20,5 L20,19 L4,19 Z",
            "copy"=>"M9,8 L20,8 L20,20 L9,20 Z M15,8 L15,4 L4,4 L4,16 L9,16",
            "cut"=>"M8,9 L20,21 M8,15 L20,3 M9,6 A3,3 0 1 1 3,6 A3,3 0 1 1 9,6 M9,18 A3,3 0 1 1 3,18 A3,3 0 1 1 9,18",
            "paste"=>"M8,5 L5,5 L5,21 L19,21 L19,5 L16,5 M8,3 L16,3 L16,7 L8,7 Z",
            "rename"=>"M4,8 L4,19 L14,19 M4,8 L14,8 M17,3 L17,21 M14,3 L20,3 M14,21 L20,21",
            "delete"=>"M4,6 L20,6 M9,3 L15,3 L16,6 M6,6 L7,20 L17,20 L18,6 M10,10 L10,16 M14,10 L14,16",
            "copy-other"=>"M3,5 L11,5 L11,19 L3,19 Z M8,12 L21,12 M16,7 L21,12 L16,17",
            "move-other"=>"M3,7 L10,7 M3,12 L21,12 M3,17 L10,17 M16,7 L21,12 L16,17",
            "chevron"=>"M7,9 L12,14 L17,9",
            "search"=>"M10.5,4 A6.5,6.5 0 1 1 10.5,17 A6.5,6.5 0 1 1 10.5,4 Z M15.5,15.5 L20.5,20.5",
            "eye"=>"M2,12 C5,6.8 8.3,4 12,4 C15.7,4 19,6.8 22,12 C19,17.2 15.7,20 12,20 C8.3,20 5,17.2 2,12 Z M15,12 A3,3 0 1 1 9,12 A3,3 0 1 1 15,12",
            "home"=>"M3,11 L12,3 L21,11 M6,9 L6,20 L10,20 L10,15 L14,15 L14,20 L18,20 L18,9",
            "folder"=>"M4,7 Q4,5.5 5.5,5 L9.5,5 Q10.4,5 11,5.6 L12.2,7 L18.5,7 Q20,7 20,8.5 L20,18 Q20,19.5 18.5,19.5 L5.5,19.5 Q4,19.5 4,18 Z",
            "file"=>"M6,3 L14,3 L19,8 L19,20 L6,20 Z M14,3 L14,8 L19,8 M9,12 L16,12 M9,16 L14,16",
            "server"=>"M5,4 L19,4 Q20,4 20,5 L20,9 Q20,10 19,10 L5,10 Q4,10 4,9 L4,5 Q4,4 5,4 Z M5,14 L19,14 Q20,14 20,15 L20,19 Q20,20 19,20 L5,20 Q4,20 4,19 L4,15 Q4,14 5,14 Z M7,7 L9,7 M7,17 L9,17",
            _=>"M9,3 L15,3 L15.7,5.5 L17.4,6.5 L20,6 L23,11 L21,13 L21,15 L23,17 L20,22 L17.4,21.5 L15.7,22.5 L15,25 L9,25 L8.3,22.5 L6.6,21.5 L4,22 L1,17 L3,15 L3,13 L1,11 L4,6 L6.6,6.5 L8.3,5.5 Z"
        };
        if(name=="settings") {
            var points=Enumerable.Range(0,32).Select(i=>{var a=(i*11.25-5.625)*Math.PI/180;var r=i%4 is 1 or 2?10:8;return (12+r*Math.Cos(a)).ToString(System.Globalization.CultureInfo.InvariantCulture)+","+(12+r*Math.Sin(a)).ToString(System.Globalization.CultureInfo.InvariantCulture);});
            data="M"+string.Join(" L",points)+" Z M15.5,12 A3.5,3.5 0 1 1 8.5,12 A3.5,3.5 0 1 1 15.5,12";
        }
        return new Viewbox { Width=size,Height=size,VerticalAlignment=VerticalAlignment.Center,Child=new Canvas { Width=24,Height=24,Children={new Avalonia.Controls.Shapes.Path { Data=Geometry.Parse(data),Stroke=ink??IconInk,StrokeThickness=1.6,StrokeLineCap=PenLineCap.Round,StrokeJoin=PenLineJoin.Round }} } };
    }
    Button ChromeButton(string icon,string label,Action action,double width=40,IBrush? ink=null,double glyphSize=18)
    {
        var button=new Button { Content=Glyph(icon,glyphSize,ink),Width=width,Height=36,Padding=new Thickness(0),Background=Brushes.Transparent,BorderThickness=new Thickness(0),HorizontalContentAlignment=HorizontalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center,VerticalAlignment=VerticalAlignment.Center };
        button.Template=new FuncControlTemplate<Button>((owner,_)=>{
            var highlight=new Border { CornerRadius=new CornerRadius(6),Margin=new Thickness(2),Child=new ContentPresenter { Content=owner.Content,HorizontalContentAlignment=HorizontalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center } };
            void Update(){
                var hover=owner.IsPointerOver;
                highlight.Background=!hover?Brushes.Transparent:icon=="close"?(dark?Brush.Parse("#33F36678"):Brush.Parse("#22D6455B")):SoftHover;
            }
            owner.PropertyChanged+=(_,e)=>{if(e.Property==IsPointerOverProperty)Update();};Update();return highlight;
        });
        ToolTip.SetTip(button,label);AutomationProperties.SetName(button,label);button.Click+=(_,_)=>action();return button;
    }
    void ApplyFilterText(string text)
    {
        var panel=ActivePanel;panel.Filter=text??"";
        if(listUpdaters.TryGetValue(panel,out var update))update();
    }
    void CloseTitleSearch()
    {
        titleSearchOpen=false;
        ApplyFilterText("");
        if(titleSearchBox!=null){syncingTitleSearch=true;titleSearchBox.Text="";syncingTitleSearch=false;}
        if(titleSearchFrame!=null)titleSearchFrame.IsVisible=false;
        if(titleSearchButton!=null)titleSearchButton.IsVisible=true;
    }
    void ToggleTitleSearch()
    {
        if(titleSearchOpen||ActivePanel.Filter.Length>0){CloseTitleSearch();return;}
        titleSearchOpen=true;
        if(titleSearchFrame!=null)titleSearchFrame.IsVisible=true;
        if(titleSearchButton!=null)titleSearchButton.IsVisible=false;
        titleSearchBox?.Focus();
    }
    void ToggleHiddenFiles()
    {
        var panel=ActivePanel;panel.ShowHidden=!panel.ShowHidden;
        if(listUpdaters.TryGetValue(panel,out var update))update();
        SyncTitleBarState();
    }
    void SyncTitleBarState()
    {
        if(titleSearchBox!=null){
            syncingTitleSearch=true;titleSearchBox.Text=ActivePanel.Filter;syncingTitleSearch=false;
            var show=titleSearchOpen||ActivePanel.Filter.Length>0;
            if(titleSearchFrame!=null)titleSearchFrame.IsVisible=show;
            if(titleSearchButton!=null)titleSearchButton.IsVisible=!show;
        }
        if(titleHiddenButton!=null){
            titleHiddenButton.Content=Glyph("eye",17,ActivePanel.ShowHidden?Accent:IconInk);
            ToolTip.SetTip(titleHiddenButton,ActivePanel.ShowHidden?T("Ukryte pliki: widoczne","Hidden files: shown"):T("Ukryte pliki: ukryte","Hidden files: hidden"));
        }
    }
    Control BuildTitleBar()
    {
        titleSearchBox=null;titleSearchFrame=null;titleSearchButton=null;titleHiddenButton=null;
        var bar=new Grid { Name="TitleBar",ColumnDefinitions=new ColumnDefinitions("*,Auto"),Background=TitleSurface };
        var left=new StackPanel { Orientation=Orientation.Horizontal,Spacing=2,Margin=new Thickness(10,0,0,0),VerticalAlignment=VerticalAlignment.Center };
        left.Children.Add(new Border{Width=34,Height=34,Child=Logo(24),VerticalAlignment=VerticalAlignment.Center});
        if(IsExplorerTab){
            left.Children.Add(new Border{Width=1,Height=18,Background=Line,Margin=new Thickness(4,0)});
            var newContent=new StackPanel{Orientation=Orientation.Horizontal,Spacing=6,VerticalAlignment=VerticalAlignment.Center};
            newContent.Children.Add(Glyph("plus",16,Accent));newContent.Children.Add(Text(T("Nowy","New"),12));
            var newButton=SubtleButton(newContent,()=>{});
            var newMenu=new MenuFlyout();
            foreach(var (label,icon,command) in new[]{(T("Nowy folder","New folder"),"folder","new"),(T("Nowy plik","New file"),"file","new-file")}){
                var item=new MenuItem{Header=label,Icon=Glyph(icon,18,Accent)};item.Click+=(_,_)=>_ = ExecuteAsync(command,ActivePanel);newMenu.Items.Add(item);
            }
            newButton.Flyout=newMenu;AutomationProperties.SetName(newButton,T("Nowy — folder lub plik","New — folder or file"));ToolTip.SetTip(newButton,T("Nowy — folder lub plik","New — folder or file"));left.Children.Add(newButton);
            left.Children.Add(new Border{Width=1,Height=18,Background=Line,Margin=new Thickness(4,0)});
            Button ActionIcon(string icon,string tip,string cmd)=>ChromeButton(icon,tip,()=>_ = ExecuteAsync(cmd,ActivePanel),36,IconInk,17);
            left.Children.Add(ActionIcon("cut",T("Wytnij (Ctrl+X)","Cut (Ctrl+X)"),"cut"));
            left.Children.Add(ActionIcon("copy",T("Kopiuj (Ctrl+C)","Copy (Ctrl+C)"),"copy"));
            left.Children.Add(ActionIcon("paste",T("Wklej (Ctrl+V)","Paste (Ctrl+V)"),"paste"));
            left.Children.Add(ActionIcon("rename",T("Zmień nazwę (F2)","Rename (F2)"),"rename"));
            left.Children.Add(ActionIcon("delete",Endpoint(ActivePanel).IsRemote?T("Usuń TRWALE z SFTP (Delete)","Delete PERMANENTLY from SFTP (Delete)"):T("Do kosza (Delete)","Recycle (Delete)"),"delete"));
            if(vm.Current.Split){
                left.Children.Add(new Border{Width=1,Height=18,Background=Line,Margin=new Thickness(4,0)});
                left.Children.Add(ActionIcon("copy-other",T("Kopiuj do drugiego panelu","Copy to other pane"),"other-copy"));
                left.Children.Add(ActionIcon("move-other",T("Przenieś do drugiego panelu","Move to other pane"),"other-move"));
            }
        }
        bar.Children.Add(left);Grid.SetColumn(left,0);
        var right=new StackPanel { Orientation=Orientation.Horizontal,Spacing=0,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center };
        if(IsExplorerTab){
            var searchContent=new Grid{ColumnDefinitions=new ColumnDefinitions("Auto,*,Auto"),VerticalAlignment=VerticalAlignment.Center};
            var searchGlyph=Glyph("search",14,Muted);searchGlyph.Margin=new Thickness(8,0,5,0);searchContent.Children.Add(searchGlyph);
            var box=new TextBox{Background=Brushes.Transparent,BorderThickness=new Thickness(0),Padding=new Thickness(0),MinHeight=24,FontSize=12,VerticalContentAlignment=VerticalAlignment.Center,Watermark=T("Szukaj w folderze…","Search folder…"),Text=ActivePanel.Filter};
            box.Resources["TextControlBackground"]=Brushes.Transparent;box.Resources["TextControlBackgroundPointerOver"]=Brushes.Transparent;box.Resources["TextControlBackgroundFocused"]=Brushes.Transparent;
            box.Resources["TextControlBorderBrush"]=Brushes.Transparent;box.Resources["TextControlBorderBrushPointerOver"]=Brushes.Transparent;box.Resources["TextControlBorderBrushFocused"]=Brushes.Transparent;
            box.FocusAdorner=null;
            Grid.SetColumn(box,1);searchContent.Children.Add(box);titleSearchBox=box;
            var clear=new Button{Content=Glyph("close",12,Muted),Width=24,Height=24,Padding=new Thickness(0),Background=Brushes.Transparent,BorderThickness=new Thickness(0),HorizontalContentAlignment=HorizontalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center};
            ToolTip.SetTip(clear,T("Wyczyść wyszukiwanie","Clear search"));AutomationProperties.SetName(clear,T("Wyczyść wyszukiwanie","Clear search"));clear.Click+=(_,_)=>CloseTitleSearch();Grid.SetColumn(clear,2);searchContent.Children.Add(clear);
            var searchFrame=new Border{Width=238,Height=28,CornerRadius=new CornerRadius(6),BorderBrush=Line,BorderThickness=new Thickness(1),Background=PageSurface,Margin=new Thickness(0,0,4,0),VerticalAlignment=VerticalAlignment.Center,Child=searchContent};titleSearchFrame=searchFrame;
            var searchButton=ChromeButton("search",T("Szukaj","Search"),ToggleTitleSearch,36,IconInk,17);titleSearchButton=searchButton;
            var showSearch=titleSearchOpen||ActivePanel.Filter.Length>0;searchFrame.IsVisible=showSearch;searchButton.IsVisible=!showSearch;
            box.GotFocus+=(_,_)=>searchFrame.BorderBrush=Accent;box.LostFocus+=(_,_)=>searchFrame.BorderBrush=Line;
            box.TextChanged+=(_,_)=>{if(!syncingTitleSearch)ApplyFilterText(box.Text??"");};
            box.KeyDown+=(_,e)=>{if(e.Key==Key.Escape){e.Handled=true;CloseTitleSearch();}};
            right.Children.Add(searchButton);right.Children.Add(searchFrame);
            var hidden=ChromeButton("eye",T("Ukryte pliki: ukryte","Hidden files: hidden"),ToggleHiddenFiles,36,IconInk,17);titleHiddenButton=hidden;right.Children.Add(hidden);
            right.Children.Add(new Border{Width=1,Height=18,Background=Line,Margin=new Thickness(4,0)});
        }
        right.Children.Add(ChromeButton("settings",T("Ustawienia","Settings"),()=>OpenPage("Settings"),40,IconInk,17));
        right.Children.Add(ChromeButton("minimize",T("Minimalizuj","Minimize"),()=>WindowState=WindowState.Minimized,44,Brush.Parse("#53A7FF")));
        right.Children.Add(ChromeButton(WindowState==WindowState.Maximized?"restore":"maximize",T("Maksymalizuj / przywróć","Maximize / restore"),()=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized,44,Brush.Parse("#45CD87")));
        right.Children.Add(ChromeButton("close",T("Zamknij","Close"),Close,44,Brush.Parse("#F36678")));
        bar.Children.Add(right);Grid.SetColumn(right,1);
        AttachMoveDrag(this,bar,true);
        SyncTitleBarState();
        return bar;
    }
    Control BuildTabStrip()
    {
        tabs=new StackPanel { Orientation=Orientation.Horizontal,Spacing=2,Margin=new Thickness(0,0,8,0),VerticalAlignment=VerticalAlignment.Stretch };
        foreach(var tab in vm.Tabs)
        {
            var active=tab==vm.Current;
            var row=new Grid { ColumnDefinitions=new ColumnDefinitions("*,36") };
            var caption=new Border { Background=Brushes.Transparent,Padding=new Thickness(12,0,6,0),Cursor=new Cursor(StandardCursorType.Hand) };
            var label=new StackPanel { Orientation=Orientation.Horizontal,Spacing=8,VerticalAlignment=VerticalAlignment.Center };
            label.Children.Add(Glyph(tab.IsStart?"home":tab.View=="Settings"?"settings":"folder",16,active?Accent:IconInk));
            var text=Text(tab.Title,13,active?Accent:Ink);text.MaxWidth=135;text.TextTrimming=TextTrimming.CharacterEllipsis;label.Children.Add(text);caption.Child=label;row.Children.Add(caption);
            var close=ChromeButton("close",T("Zamknij kartę","Close tab"),()=>{CloseTab(tab);},36,active?Muted:IconInk,13);Grid.SetColumn(close,1);row.Children.Add(close);
            var surface=new FlatTabSurface { IsActive=active,ZIndex=active?1:0,Tag=tab,Child=row,MinWidth=148,MaxWidth=220,Height=36, TabFill=PageSurface,HoverFill=SoftHover,Outline=active?Line:Brushes.Transparent,AccentBrush=Accent };
            bool middlePressed=false;
            surface.AddHandler(PointerPressedEvent,(_,e)=>{if(e.GetCurrentPoint(surface).Properties.IsMiddleButtonPressed){middlePressed=true;e.Pointer.Capture(surface);e.Handled=true;}},RoutingStrategies.Tunnel,true);
            surface.AddHandler(PointerReleasedEvent,(_,e)=>{if(!middlePressed||e.InitialPressMouseButton!=MouseButton.Middle)return;middlePressed=false;var inside=new Rect(surface.Bounds.Size).Contains(e.GetPosition(surface));e.Pointer.Capture(null);e.Handled=true;if(inside){CloseTab(tab);}},RoutingStrategies.Tunnel,true);
            surface.PointerCaptureLost+=(_,_)=>middlePressed=false;
            AutomationProperties.SetName(caption,tab.Title);EnableTabReordering(caption,surface,tab);tabs.Children.Add(surface);
        }
        var add=ChromeButton("plus",T("Nowa karta","New tab"),()=>{vm.Add();ConfigureNewTab();Render();},36,Accent,16);add.Margin=new Thickness(6,0,0,0);tabs.Children.Add(add);
        var scroll=new ScrollViewer { Content=tabs,HorizontalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden,VerticalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
        var strip=new Border{Background=StripSurface,BorderBrush=Line,BorderThickness=new Thickness(0,0,0,1),Child=scroll};
        AttachMoveDrag(this,strip,true);
        return strip;
    }
    void EnableTabReordering(Border caption,FlatTabSurface surface,TabState tab)
    {
        Point? start=null;bool dragging=false;
        void Reset(){start=null;dragging=false;surface.RenderTransform=null;surface.Opacity=1;surface.ZIndex=tab==vm.Current?1:0;}
        caption.PointerPressed+=(_,e)=>{var props=e.GetCurrentPoint(caption).Properties;if(e.Pointer.Type==PointerType.Mouse? !props.IsLeftButtonPressed : props.IsRightButtonPressed)return;start=e.GetPosition(tabs);e.Pointer.Capture(caption);e.Handled=true;};
        caption.PointerMoved+=(_,e)=>{
            if(start is not {} origin)return;var delta=e.GetPosition(tabs).X-origin.X;if(Math.Abs(delta)>6)dragging=true;
            if(dragging){surface.RenderTransform=new TranslateTransform(delta,0);surface.Opacity=.8;surface.ZIndex=10;}
        };
        caption.PointerReleased+=(_,e)=>{
            if(start is null)return;var moved=dragging;var x=e.GetPosition(tabs).X;
            var destination=tabs.Children.OfType<FlatTabSurface>().Select((b,i)=>(Index:i,Distance:Math.Abs(b.Bounds.Center.X-x))).OrderBy(v=>v.Distance).First().Index;
            Reset();e.Pointer.Capture(null);e.Handled=true;if(moved)vm.MoveTab(tab,destination);else vm.Select(tab);Render();
        };
        caption.PointerCaptureLost+=(_,_)=>Reset();
    }
}
