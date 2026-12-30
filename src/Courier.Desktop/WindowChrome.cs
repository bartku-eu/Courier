using Avalonia;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Avalonia.Automation;
namespace Courier;
public partial class MainWindow
{
    TextBox? titleSearchBox; Border? titleSearchFrame; Button? titleSearchButton; bool titleSearchOpen, syncingTitleSearch;
    bool IsExplorerTab => !vm.Current.IsStart && vm.Current.View=="Files";
    Grid workspaceRoot=null!; Border? splitDropHint;
    const double SplitterColumnWidth=12;
    double splitRatio=0.5;
    readonly List<Action> focusVisualUpdaters=new();
    readonly Dictionary<PaneGroup,StackPanel> tabPanels=new();
    readonly Dictionary<PaneGroup,ScrollViewer> tabScrolls=new();
    void UpdateInsets() { if(lifetime.IsCancellationRequested)return; layout.Margin=WindowState==WindowState.Maximized?OffScreenMargin:new Thickness(0); }
    void ActivateGroup(PaneGroup group){
        if(ReferenceEquals(vm.ActiveGroup,group))return;
        var wasExplorer=IsExplorerTab;var wasRight=vm.ActiveRight;
        vm.SelectGroup(ReferenceEquals(group,vm.Right));
        UpdatePaneFocusVisuals();
        if(wasExplorer!=IsExplorerTab||wasRight!=vm.ActiveRight)RefreshTitleBar();
    }
    void UpdatePaneFocusVisuals(){ foreach(var update in focusVisualUpdaters)update(); foreach(var (state,box) in pathBoxes)box.BorderBrush=PanelPathBorder(state); SyncTitleBarState(); }
    void RefreshTitleBar(){
        var old=layout.Children.OfType<Grid>().FirstOrDefault(g=>g.Name=="TitleBar");
        var fresh=BuildTitleBar();Grid.SetRow(fresh,0);
        if(old!=null){var index=layout.Children.IndexOf(old);layout.Children.RemoveAt(index);layout.Children.Insert(index,fresh);}
        else layout.Children.Insert(0,fresh);
    }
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
            "copy-other-left"=>"M21,5 L13,5 L13,19 L21,19 Z M16,12 L3,12 M8,7 L3,12 L8,17",
            "move-other"=>"M3,7 L10,7 M3,12 L21,12 M3,17 L10,17 M16,7 L21,12 L16,17",
            "move-other-left"=>"M21,7 L14,7 M21,12 L3,12 M21,17 L14,17 M8,7 L3,12 L8,17",
            "chevron"=>"M7,9 L12,14 L17,9",
            "chevron-left"=>"M14,6 L8,12 L14,18",
            "chevron-right"=>"M10,6 L16,12 L10,18",
            "sliders"=>"M4,7 L20,7 M4,12 L20,12 M4,17 L20,17 M8,5 L8,9 M15,10 L15,14 M10,15 L10,19",
            "sun"=>"M12,8 A4,4 0 1 1 12,16 A4,4 0 1 1 12,8 Z M12,2.5 L12,5 M12,19 L12,21.5 M2.5,12 L5,12 M19,12 L21.5,12 M5.3,5.3 L7.1,7.1 M16.9,16.9 L18.7,18.7 M18.7,5.3 L16.9,7.1 M7.1,16.9 L5.3,18.7",
            "transfer"=>"M8,20 L8,4 M4,8 L8,4 L12,8 M16,4 L16,20 M12,16 L16,20 L20,16",
            "keyboard"=>"M3,6 L21,6 L21,18 L3,18 Z M7,10 L8,10 M11,10 L12,10 M15,10 L16,10 M7,14 L17,14",
            "info"=>"M12,3 A9,9 0 1 1 12,21 A9,9 0 1 1 12,3 Z M12,11 L12,16 M12,7.7 L12,8",
            "check"=>"M5,12 L10,17 L19,7",
            "external"=>"M14,4 L20,4 L20,10 M20,4 L10,14 M9,6 L5,6 L5,19 L18,19 L18,15",
            "globe"=>"M12,3 A9,9 0 1 1 12,21 A9,9 0 1 1 12,3 Z M3.2,12 L20.8,12 M12,3 C14.4,5.5 15.6,8.5 15.6,12 C15.6,15.5 14.4,18.5 12,21 C9.6,18.5 8.4,15.5 8.4,12 C8.4,8.5 9.6,5.5 12,3 Z",
            "shield"=>"M12,3 L20,6 L20,12 C20,17 16.5,20 12,21.5 C7.5,20 4,17 4,12 L4,6 Z M8.5,12 L11,14.5 L15.5,9.5",
            "more"=>"M6,12 L6.01,12 M12,12 L12.01,12 M18,12 L18.01,12",
            "search"=>"M10.5,4 A6.5,6.5 0 1 1 10.5,17 A6.5,6.5 0 1 1 10.5,4 Z M15.5,15.5 L20.5,20.5",
            "eye"=>"M4,12 C6.4,8.5 9.1,6.2 12,6.2 C14.9,6.2 17.6,8.5 20,12 C17.6,15.5 14.9,17.8 12,17.8 C9.1,17.8 6.4,15.5 4,12 Z M14.3,12 A2.3,2.3 0 1 1 9.7,12 A2.3,2.3 0 1 1 14.3,12",
            "eye-rays"=>"M4,12 C6.4,8.5 9.1,6.2 12,6.2 C14.9,6.2 17.6,8.5 20,12 C17.6,15.5 14.9,17.8 12,17.8 C9.1,17.8 6.4,15.5 4,12 Z M14.3,12 A2.3,2.3 0 1 1 9.7,12 A2.3,2.3 0 1 1 14.3,12 M12,1.4 L12,4.2 M12,19.8 L12,22.6 M1.2,12 L2.8,12 M21.2,12 L22.8,12 M4.6,3.5 L5.9,4.8 M19.4,3.5 L18.1,4.8 M4.6,20.5 L5.9,19.2 M19.4,20.5 L18.1,19.2",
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
    Control FilledGlyph(string name,double size,IBrush? ink=null)
    {
        var data=name switch {
            "github"=>"M12 .5a12 12 0 0 0-3.8 23.4c.6.1.8-.3.8-.6v-2.2c-3.3.7-4-1.6-4-1.6-.6-1.4-1.4-1.8-1.4-1.8-1.1-.7.1-.7.1-.7 1.2.1 1.8 1.2 1.8 1.2 1.1 1.8 2.8 1.3 3.5 1 .1-.8.4-1.3.8-1.6-2.7-.3-5.5-1.3-5.5-5.9 0-1.3.5-2.4 1.2-3.2-.1-.3-.5-1.5.1-3.2 0 0 1-.3 3.3 1.2a11.5 11.5 0 0 1 6 0c2.3-1.5 3.3-1.2 3.3-1.2.6 1.7.2 2.9.1 3.2.8.8 1.2 1.9 1.2 3.2 0 4.6-2.8 5.6-5.5 5.9.4.4.8 1.1.8 2.2v3.2c0 .3.2.7.8.6A12 12 0 0 0 12 .5Z",
            "facebook"=>"M24 12a12 12 0 1 0-13.9 11.9v-8.4H7.1V12h3V9.4c0-3 1.8-4.7 4.5-4.7 1.3 0 2.7.2 2.7.2v3h-1.5c-1.5 0-2 .9-2 1.9V12h3.4l-.5 3.5h-2.9v8.4A12 12 0 0 0 24 12Z",
            "x"=>"M18.9 1.2h3.7l-8.1 9.2L24 22.9h-7.4l-5.8-7.6-6.6 7.6H.4l8.6-9.8L0 1.2h7.6l5.2 6.9 6.1-6.9Zm-1.3 19.5h2L6.5 3.2H4.3l13.3 17.5Z",
            _=>""
        };
        return new Viewbox { Width=size,Height=size,VerticalAlignment=VerticalAlignment.Center,Child=new Canvas { Width=24,Height=24,Children={new Avalonia.Controls.Shapes.Path { Data=Geometry.Parse(data),Fill=ink??IconInk }} } };
    }
    Button ChromeButton(string icon,string label,Action action,double width=40,IBrush? ink=null,double glyphSize=18)
    {
        var button=new Button { Content=Glyph(icon,glyphSize,ink),Width=width,Height=36,Padding=new Thickness(0),Background=Brushes.Transparent,BorderThickness=new Thickness(0),HorizontalContentAlignment=HorizontalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center,VerticalAlignment=VerticalAlignment.Center };
        button.Template=new FuncControlTemplate<Button>((owner,_)=>{
            var highlight=new Border { CornerRadius=new CornerRadius(6),Margin=new Thickness(2),Child=new ContentPresenter { Content=owner.Content,HorizontalContentAlignment=HorizontalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center } };
            void Update(){
                var hover=owner.IsPointerOver;
                highlight.Opacity=owner.IsEnabled?1:.35;
                highlight.Background=!hover?Brushes.Transparent:icon=="close"?(dark?Brush.Parse("#33F36678"):Brush.Parse("#22D6455B")):SoftHover;
            }
            owner.PropertyChanged+=(_,e)=>{if(e.Property==IsPointerOverProperty||e.Property==IsEnabledProperty)Update();};Update();return highlight;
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
    void SyncTitleBarState()
    {
        if(titleSearchBox!=null){
            syncingTitleSearch=true;titleSearchBox.Text=ActivePanel.Filter;syncingTitleSearch=false;
            var show=titleSearchOpen||ActivePanel.Filter.Length>0;
            if(titleSearchFrame!=null)titleSearchFrame.IsVisible=show;
            if(titleSearchButton!=null)titleSearchButton.IsVisible=!show;
        }
    }
    Control BuildTitleBar()
    {
        titleSearchBox=null;titleSearchFrame=null;titleSearchButton=null;
        var bar=new Grid { Name="TitleBar",ColumnDefinitions=new ColumnDefinitions("*,Auto"),Background=TitleSurface };
        var left=new StackPanel { Orientation=Orientation.Horizontal,Spacing=2,Margin=new Thickness(10,0,0,0),VerticalAlignment=VerticalAlignment.Center };
        left.Children.Add(new Border{Width=34,Height=34,Child=Logo(24),VerticalAlignment=VerticalAlignment.Center});
        if(!IsExplorerTab){
            var appName=Text("Courier",14,Ink,FontWeight.SemiBold);
            appName.Name="TitleBarAppName";appName.Margin=new Thickness(2,0,0,0);
            left.Children.Add(appName);
        }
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
            if(OtherPanel(ActivePanel)!=null){
                var toLeft=vm.ActiveRight;
                left.Children.Add(new Border{Width=1,Height=18,Background=Line,Margin=new Thickness(4,0)});
                left.Children.Add(ActionIcon(toLeft?"copy-other-left":"copy-other",toLeft?T("Kopiuj do lewego panelu","Copy to left pane"):T("Kopiuj do prawego panelu","Copy to right pane"),"other-copy"));
                left.Children.Add(ActionIcon(toLeft?"move-other-left":"move-other",toLeft?T("Przenieś do lewego panelu","Move to left pane"):T("Przenieś do prawego panelu","Move to right pane"),"other-move"));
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
            right.Children.Add(new Border{Width=1,Height=18,Background=Line,Margin=new Thickness(4,0)});
        }
        right.Children.Add(ChromeButton("settings",T("Ustawienia","Settings"),()=>OpenPage("Settings"),40,IconInk,17));
        right.Children.Add(ChromeButton("minimize",T("Minimalizuj","Minimize"),()=>WindowState=WindowState.Minimized,44,Brush.Parse("#53A7FF")));
        right.Children.Add(ChromeButton(WindowState==WindowState.Maximized?"restore":"maximize",T("Maksymalizuj / przywróć","Maximize / restore"),()=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized,44,Brush.Parse("#45CD87")));
        right.Children.Add(ChromeButton("close",T("Zamknij","Close"),Close,44,Brush.Parse("#F36678")));
        bar.Children.Add(right);Grid.SetColumn(right,1);
        var titleDivider=new Border{Name="TitleBarDivider",Height=1,VerticalAlignment=VerticalAlignment.Bottom,Background=Line,Opacity=0.45,IsHitTestVisible=false};Grid.SetColumnSpan(titleDivider,2);bar.Children.Add(titleDivider);
        AttachMoveDrag(this,bar,true);
        SyncTitleBarState();
        return bar;
    }
    Control BuildWorkspace()
    {
        focusVisualUpdaters.Clear(); tabPanels.Clear(); tabScrolls.Clear();
        panelFrames.Clear(); listUpdaters.Clear(); pathBoxes.Clear(); pathEditActions.Clear();
        splitDropHint=null;
        var root=new Grid{Name="Workspace",Background=PageSurface}; workspaceRoot=root;
        var split=vm.Split;
        if(!split)splitRatio=0.5;
        var leftWeight=Math.Clamp(splitRatio,0.1,0.9);var rightWeight=1-leftWeight;
        root.ColumnDefinitions=new ColumnDefinitions(split
            ?$"{leftWeight.ToString("0.####",CultureInfo.InvariantCulture)}*,{SplitterColumnWidth.ToString(CultureInfo.InvariantCulture)},{rightWeight.ToString("0.####",CultureInfo.InvariantCulture)}*"
            :"*");
        root.RowDefinitions=new RowDefinitions($"{UiTokens.TabStripHeight},*");
        var backdrop=new Border{Background=StripSurface,BorderBrush=Line,BorderThickness=new Thickness(0,0,0,1)};
        Grid.SetColumnSpan(backdrop,split?3:1); root.Children.Add(backdrop);
        if(split)root.LayoutUpdated+=(_,_)=>{
            if(root.ColumnDefinitions.Count<3)return;
            var l=root.ColumnDefinitions[0].ActualWidth;var r=root.ColumnDefinitions[2].ActualWidth;
            if(l>0&&r>0){var ratio=l/(l+r);if(ratio>0.08&&ratio<0.92)splitRatio=ratio;}
        };
        if(!split){
            var strip=BuildTabStrip(vm.Left,false); root.Children.Add(strip);
            var hintRow=new StackPanel{Orientation=Orientation.Horizontal,Spacing=6,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
            hintRow.Children.Add(Glyph("split",15,Accent));
            hintRow.Children.Add(Text(T("Upuść, aby podzielić w prawo","Drop to split right"),12,Ink));
            splitDropHint=new Border{Name="TabSplitHint",IsVisible=false,IsHitTestVisible=false,Background=SoftHover,BorderBrush=Accent,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(UiTokens.HairlineRadius),HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Stretch,Width=220,Margin=new Thickness(0,0,4,0),Padding=new Thickness(10,0),ZIndex=5,Child=hintRow};
            root.Children.Add(splitDropHint);
            var content=BuildGroupContent(vm.Left,false,false); Grid.SetRow(content,1); root.Children.Add(content);
        }else{
            var leftStrip=BuildTabStrip(vm.Left,false); root.Children.Add(leftStrip);
            var rightStrip=BuildTabStrip(vm.Right!,true); Grid.SetColumn(rightStrip,1); Grid.SetColumnSpan(rightStrip,2); rightStrip.Margin=new Thickness(SplitterColumnWidth/2,0,0,0); root.Children.Add(rightStrip);
            var divider=new Border{Width=1,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Stretch,Background=Line,IsHitTestVisible=false};
            Grid.SetColumn(divider,1); Grid.SetRowSpan(divider,2); root.Children.Add(divider);
            var splitter=new GridSplitter{Width=32,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Stretch,Background=Brushes.Transparent};
            ToolTip.SetTip(splitter,T("Zmień szerokość paneli","Resize panes"));
            Grid.SetColumn(splitter,1); Grid.SetRow(splitter,1); root.Children.Add(splitter); AttachTouchSplitter(root,splitter);
            var leftContent=BuildGroupContent(vm.Left,true,false); Grid.SetRow(leftContent,1); root.Children.Add(leftContent);
            var rightContent=BuildGroupContent(vm.Right!,true,true); Grid.SetRow(rightContent,1); Grid.SetColumn(rightContent,2); root.Children.Add(rightContent);
        }
        return root;
    }
    Control BuildGroupContent(PaneGroup group,bool split,bool rightSide)
    {
        var tab=group.Current;
        Control view=tab.View=="Settings"?Settings():tab.View=="Locations"?LocationsPage():tab.IsStart?Dashboard():Explorer(group);
        var margin=(!tab.IsStart&&tab.View=="Files")
            ?(split?(rightSide?new Thickness(0,4,15,15):new Thickness(15,4,0,15)):new Thickness(15,4,15,15))
            :new Thickness(15);
        var host=new ContentControl{Name=rightSide?"PaneContentRight":"PaneContentLeft",Content=view,Margin=margin};
        var wrapper=new Border{Name=rightSide?"PaneHostRight":"PaneHostLeft",Background=Brushes.Transparent,Child=host};
        wrapper.AddHandler(PointerPressedEvent,(_,_)=>ActivateGroup(group),RoutingStrategies.Tunnel,true);
        wrapper.GotFocus+=(_,_)=>ActivateGroup(group);
        return wrapper;
    }
    Control BuildTabStrip(PaneGroup group,bool rightSide)
    {
        var prefix=rightSide?"Right":"Left";
        var tabsPanel=new StackPanel{Orientation=Orientation.Horizontal,Spacing=2,Margin=new Thickness(0,0,8,0),VerticalAlignment=VerticalAlignment.Stretch};
        tabPanels[group]=tabsPanel;
        foreach(var tab in group.Tabs)tabsPanel.Children.Add(BuildTabSurface(tab,group,tabsPanel));
        var add=ChromeButton("plus",T("Nowa karta","New tab"),()=>{
            var tab=group.Add();
            if(!ReferenceEquals(vm.ActiveGroup,group))vm.SelectGroup(ReferenceEquals(group,vm.Right));
            ConfigureNewTab(tab);Render();
        },36,Accent,16);
        add.Margin=new Thickness(6,0,0,0); tabsPanel.Children.Add(add);
        var scroll=new ScrollViewer{Name=prefix+"TabScroll",Content=tabsPanel,HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled};
        tabScrolls[group]=scroll;
        var left=ChromeButton("chevron-left",T("Przewiń karty w lewo","Scroll tabs left"),()=>{ },32,IconInk,16);
        var right=ChromeButton("chevron-right",T("Przewiń karty w prawo","Scroll tabs right"),()=>{ },32,IconInk,16);
        left.Name=prefix+"TabScrollLeft";right.Name=prefix+"TabScrollRight";
        var arrows=new StackPanel{Orientation=Orientation.Horizontal,Spacing=0,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(2,0,4,0),IsVisible=false};
        arrows.Name=prefix+"TabScrollArrows";arrows.Children.Add(left);arrows.Children.Add(right);
        var stripGrid=new Grid{ColumnDefinitions=new ColumnDefinitions("*,Auto")};
        stripGrid.Children.Add(scroll);Grid.SetColumn(arrows,1);stripGrid.Children.Add(arrows);
        left.Click+=(_,_)=>ScrollTabs(-UiTokens.TabWidth);
        right.Click+=(_,_)=>ScrollTabs(UiTokens.TabWidth);
        var ensureActiveOnLayout=true;
        void UpdateButtons(){
            var extent=scroll.Extent.Width;var viewport=scroll.Viewport.Width;
            var overflow=extent>viewport+0.5&&viewport>0;
            var was=arrows.IsVisible;arrows.IsVisible=overflow;
            if(!overflow){left.IsEnabled=false;right.IsEnabled=false;return;}
            if(!was)ensureActiveOnLayout=true;
            var max=Math.Max(0,extent-viewport);
            left.IsEnabled=scroll.Offset.X>0.5;
            right.IsEnabled=scroll.Offset.X<max-0.5;
        }
        void EnsureActiveVisible(){
            var target=tabsPanel.Children.OfType<FlatTabSurface>().FirstOrDefault(s=>ReferenceEquals(s.Tag,group.Current));
            if(target==null)return;
            var viewport=scroll.Viewport.Width;if(viewport<=0)return;
            var max=Math.Max(0,scroll.Extent.Width-viewport);
            var l=target.Bounds.X;var r=l+target.Bounds.Width;var offset=scroll.Offset.X;
            if(l<offset)offset=l;else if(r>offset+viewport)offset=r-viewport;
            offset=Math.Clamp(offset,0,max);
            if(Math.Abs(offset-scroll.Offset.X)>0.1)scroll.Offset=new Vector(offset,0);
            group.ScrollOffset=offset;
        }
        void ScrollTabs(double delta){
            var max=Math.Max(0,scroll.Extent.Width-scroll.Viewport.Width);
            var target=Math.Clamp(scroll.Offset.X+delta,0,max);
            if(Math.Abs(target-scroll.Offset.X)>0.01)scroll.Offset=new Vector(target,0);
            group.ScrollOffset=target;UpdateButtons();
        }
        scroll.AddHandler(PointerWheelChangedEvent,(_,e)=>{
            var delta=Math.Abs(e.Delta.X)>Math.Abs(e.Delta.Y)?e.Delta.X:e.Delta.Y;
            if(Math.Abs(delta)<0.01)return;
            var max=Math.Max(0,scroll.Extent.Width-scroll.Viewport.Width);
            if(max<=0)return;
            ScrollTabs(-delta*UiTokens.TabWidth);e.Handled=true;
        },RoutingStrategies.Tunnel,true);
        scroll.ScrollChanged+=(_,_)=>{group.ScrollOffset=scroll.Offset.X;UpdateButtons();};
        scroll.SizeChanged+=(_,_)=>{ensureActiveOnLayout=true;};
        bool restored=false;
        scroll.LayoutUpdated+=(_,_)=>{
            UpdateButtons();
            if(scroll.Viewport.Width<=0)return;
            if(!restored){
                restored=true;
                if(group.ScrollOffset>0){var max=Math.Max(0,scroll.Extent.Width-scroll.Viewport.Width);scroll.Offset=new Vector(Math.Clamp(group.ScrollOffset,0,max),0);}
                EnsureActiveVisible();UpdateButtons();return;
            }
            if(ensureActiveOnLayout){
                ensureActiveOnLayout=false;
                if(group.ScrollOffset>0&&Math.Abs(scroll.Offset.X-group.ScrollOffset)>0.1){var max=Math.Max(0,scroll.Extent.Width-scroll.Viewport.Width);scroll.Offset=new Vector(Math.Clamp(group.ScrollOffset,0,max),0);}
                EnsureActiveVisible();UpdateButtons();
            }
        };
        var strip=new Border{Name=prefix+"TabStrip",Background=Brushes.Transparent,Child=stripGrid};
        AttachMoveDrag(this,strip,true);
        return strip;
    }
    static void TintGlyph(Control? glyph,IBrush color)
    {
        if(glyph is Viewbox{Child:Canvas{Children:var children}})
            foreach(var child in children)
                if(child is Avalonia.Controls.Shapes.Path path)path.Stroke=color;
    }
    Control BuildTabSurface(TabState tab,PaneGroup group,StackPanel ownerPanel)
    {
        var row=new Grid{ColumnDefinitions=new ColumnDefinitions("*,36")};
        var caption=new Border{Background=Brushes.Transparent,Padding=new Thickness(12,0,6,0),Cursor=new Cursor(StandardCursorType.Hand)};
        var label=new StackPanel{Orientation=Orientation.Horizontal,Spacing=8,VerticalAlignment=VerticalAlignment.Center};
        var icon=Glyph(tab.IsStart?"home":tab.View=="Settings"?"settings":"folder",16,IconInk);
        label.Children.Add(icon);
        var text=Text(tab.Title,13,Ink);text.MaxWidth=102;text.TextTrimming=TextTrimming.CharacterEllipsis;label.Children.Add(text);caption.Child=label;row.Children.Add(caption);
        ToolTip.SetTip(caption,tab.Title);AutomationProperties.SetName(caption,tab.Title);
        var close=ChromeButton("close",T("Zamknij kartę","Close tab"),()=>CloseTab(tab),36,IconInk,13);Grid.SetColumn(close,1);row.Children.Add(close);
        var surface=new FlatTabSurface{Tag=tab,Child=row,Width=UiTokens.TabWidth,MinWidth=UiTokens.TabWidth,MaxWidth=UiTokens.TabWidth,Height=UiTokens.TabStripHeight};
        void ApplyVisual(){
            var active=ReferenceEquals(group.Current,tab);
            var focused=ReferenceEquals(vm.ActiveGroup,group);
            var accent=active&&(focused||!vm.Split);
            surface.IsActive=active;surface.TabFill=PageSurface;surface.HoverFill=SoftHover;
            surface.Outline=active?Line:Brushes.Transparent;surface.AccentBrush=accent?Accent:null;
            surface.ZIndex=active&&focused?1:0;
            TintGlyph(icon,accent?Accent:active?Ink:IconInk);
            text.Foreground=accent?Accent:Ink;
            TintGlyph(close.Content as Control,active?Muted:IconInk);
            surface.InvalidateVisual();
        }
        focusVisualUpdaters.Add(ApplyVisual);ApplyVisual();
        bool middlePressed=false;
        surface.AddHandler(PointerPressedEvent,(_,e)=>{if(e.GetCurrentPoint(surface).Properties.IsMiddleButtonPressed){middlePressed=true;e.Pointer.Capture(surface);e.Handled=true;}},RoutingStrategies.Tunnel,true);
        surface.AddHandler(PointerReleasedEvent,(_,e)=>{if(!middlePressed||e.InitialPressMouseButton!=MouseButton.Middle)return;middlePressed=false;var inside=new Rect(surface.Bounds.Size).Contains(e.GetPosition(surface));e.Pointer.Capture(null);e.Handled=true;if(inside)CloseTab(tab);},RoutingStrategies.Tunnel,true);
        surface.PointerCaptureLost+=(_,_)=>middlePressed=false;
        var menu=new ContextMenu();
        void AddItem(string header,Action action){var item=new MenuItem{Header=header};item.Click+=(_,_)=>action();menu.Items.Add(item);}
        var leftGroup=ReferenceEquals(group,vm.Left);
        if(leftGroup&&vm.Right==null)AddItem(T("Podziel w prawo","Split to the right"),()=>{vm.SplitTabToRight(tab);Render();});
        if(vm.Split){
            if(leftGroup)AddItem(T("Przenieś do prawego panelu","Move to right pane"),()=>{vm.MoveTab(tab,vm.Right!,vm.Right!.Tabs.Count);Render();});
            else AddItem(T("Przenieś do lewego panelu","Move to left pane"),()=>{vm.MoveTab(tab,vm.Left,vm.Left.Tabs.Count);Render();});
        }
        AddItem(T("Zamknij kartę","Close tab"),()=>CloseTab(tab));
        surface.ContextMenu=menu;
        EnableTabReordering(caption,surface,tab,group,ownerPanel);
        return surface;
    }
    int DropIndex(StackPanel panel,TabState dragged,double x)
    {
        var index=0;
        foreach(var surface in panel.Children.OfType<FlatTabSurface>())
        {
            if(ReferenceEquals(surface.Tag,dragged))continue;
            if(x>surface.Bounds.Center.X)index++;
        }
        return index;
    }
    void EnableTabReordering(Border caption,FlatTabSurface surface,TabState tab,PaneGroup sourceGroup,StackPanel sourcePanel)
    {
        Point? start=null;bool dragging=false;bool overRightHalf=false;
        void Reset(){
            start=null;dragging=false;overRightHalf=false;
            surface.RenderTransform=null;surface.Opacity=1;surface.ZIndex=ReferenceEquals(tab,sourceGroup.Current)?1:0;
            if(splitDropHint!=null)splitDropHint.IsVisible=false;
        }
        caption.PointerPressed+=(_,e)=>{
            var props=e.GetCurrentPoint(caption).Properties;
            if(e.Pointer.Type==PointerType.Mouse?!props.IsLeftButtonPressed:props.IsRightButtonPressed)return;
            start=e.GetPosition(this);e.Pointer.Capture(caption);e.Handled=true;
        };
        caption.PointerMoved+=(_,e)=>{
            if(start is not{} origin)return;
            var delta=e.GetPosition(this).X-origin.X;
            if(Math.Abs(delta)>6)dragging=true;
            if(!dragging)return;
            surface.RenderTransform=new TranslateTransform(delta,0);surface.Opacity=.8;surface.ZIndex=10;
            if(!vm.Split&&workspaceRoot!=null&&splitDropHint!=null){
                overRightHalf=e.GetPosition(workspaceRoot).X>workspaceRoot.Bounds.Width/2;
                splitDropHint.IsVisible=overRightHalf;
            }
        };
        caption.PointerReleased+=(_,e)=>{
            if(start is null)return;
            var moved=dragging;var dropRight=overRightHalf;
            if(!moved){
                Reset();e.Pointer.Capture(null);e.Handled=true;vm.Select(tab);Render();return;
            }
            if(vm.Split&&workspaceRoot!=null){
                var pos=e.GetPosition(workspaceRoot);
                var leftWidth=workspaceRoot.ColumnDefinitions.Count>=3?workspaceRoot.ColumnDefinitions[0].ActualWidth:workspaceRoot.Bounds.Width;
                var middleWidth=workspaceRoot.ColumnDefinitions.Count>=3?workspaceRoot.ColumnDefinitions[1].ActualWidth:0;
                var target=pos.X<leftWidth+middleWidth/2?vm.Left:vm.Right!;
                var targetPanel=tabPanels.TryGetValue(target,out var panel)?panel:sourcePanel;
                var localX=e.GetPosition(targetPanel).X;
                var destination=DropIndex(targetPanel,tab,localX);
                Reset();e.Pointer.Capture(null);e.Handled=true;
                vm.MoveTab(tab,target,destination);Render();return;
            }
            if(dropRight){
                Reset();e.Pointer.Capture(null);e.Handled=true;
                vm.SplitTabToRight(tab);Render();return;
            }
            var sourceX=e.GetPosition(sourcePanel).X;
            var sourceDestination=DropIndex(sourcePanel,tab,sourceX);
            Reset();e.Pointer.Capture(null);e.Handled=true;
            vm.MoveTab(tab,sourceGroup,sourceDestination);Render();
        };
        caption.PointerCaptureLost+=(_,_)=>Reset();
    }
}
