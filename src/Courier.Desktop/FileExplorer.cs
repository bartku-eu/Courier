using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Controls.Templates;
using Avalonia.Controls.Presenters;
using Courier.Core;
namespace Courier;
public partial class MainWindow {
 readonly IFileProvider files;
 readonly CancellationTokenSource lifetime=new();
 CancellationTokenSource? operationCancellation;
 string operationStatus="";
 (IFileEndpoint Endpoint,string[] Paths,bool Move)? clipboard;
 readonly Dictionary<PanelState,Border> panelFrames=new();
 readonly Dictionary<PanelState,Action> listUpdaters=new();
 readonly Dictionary<PanelState,Border> pathBoxes=new();
 readonly Dictionary<PanelState,Action> pathEditActions=new();
 PanelState ActivePanel=>vm.ActiveGroup.Current.Panel;
 PanelState? OtherPanel(PanelState panel){
  var group=vm.GroupOf(panel);if(group==null||vm.Right==null)return null;
  var other=ReferenceEquals(group,vm.Left)?vm.Right:vm.Left;
  return other.Current.IsStart||other.Current.View!="Files"?null:other.Current.Panel;
 }
 string LocalTitle(string path){var name=System.IO.Path.GetFileName(path.TrimEnd(System.IO.Path.DirectorySeparatorChar,System.IO.Path.AltDirectorySeparatorChar));return string.IsNullOrEmpty(name)?path:name;}
 TabState CreateHomeTab(){
  var home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
  var tab=new TabState{View="Files",IsStart=false,Title=LocalTitle(home)};
  tab.Panel.Path=home;tab.Panel.Loaded=false;tab.Panel.ShowHidden=appState.Preferences.ShowHidden;
  return tab;
 }
 void EnsureDefaultSplitFor(TabState tab){
  if(!splitDefault||vm.Right!=null||!ReferenceEquals(vm.GroupOf(tab),vm.Left))return;
  var right=new PaneGroup(false);var home=CreateHomeTab();right.Tabs.Add(home);right.Select(home);vm.AttachRight(right,false);
 }
 void SplitWithHomePane(){
  if(vm.Split)return;
  var right=new PaneGroup(false);var home=CreateHomeTab();right.Tabs.Add(home);right.Select(home);
  vm.AttachRight(right,false);vm.SelectGroup(false);Render();
 }
 void ClosePaneGroup(PaneGroup? group){
  if(group==null||!vm.Split)return;
  if(operationCancellation!=null){operationCancellation.Cancel();return;}
  if(ReferenceEquals(group,vm.Right)){
   foreach(var tab in vm.Right.Tabs.ToArray())DisposePanel(tab.Panel);
   vm.CloseRightGroup();
  }else if(ReferenceEquals(group,vm.Left)){
   foreach(var tab in vm.Left.Tabs.ToArray())DisposePanel(tab.Panel);
   vm.PromoteRightGroup();
  }
  Render();
 }
 async Task PickFolderAsync(PanelState? panel=null){
  if(operationCancellation!=null)return;
  try{
   var chosen=await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions{Title=T("Wybierz folder lokalny","Choose a local folder"),AllowMultiple=false});
   var path=chosen.FirstOrDefault()?.TryGetLocalPath();if(path==null)return;
   if(panel==null){
    var tab=vm.ActiveGroup.Current;panel=tab.Panel;UseLocal(panel);
    tab.View="Files";tab.IsStart=false;tab.Title=LocalTitle(path);panel.Location=T("Lokalny","Local");
    EnsureDefaultSplitFor(tab);ConfigureNewTab(tab);
   }
   UseLocal(panel);await BrowseAsync(panel,path);
  }catch(Exception ex){await MessageAsync(ex.Message);}
 }
 async Task OpenLocalAsync(string path){
  if(operationCancellation!=null)return;
  var tab=vm.ActiveGroup.Current;var panel=tab.Panel;UseLocal(panel);
  tab.View="Files";tab.IsStart=false;tab.Title=LocalTitle(path);panel.Location=T("Lokalny","Local");
  EnsureDefaultSplitFor(tab);ConfigureNewTab(tab);await BrowseAsync(panel,path);
 }
 Control Explorer(PaneGroup group){
  var panels=new Grid{ColumnDefinitions=new ColumnDefinitions("*")};
  panels.Children.Add(FilePanel(group.Current.Panel));
  return panels;
 }
 Button PaneIcon(string icon,string label,Action action,IBrush? ink=null){var button=ChromeButton(icon,label,action,40,ink);button.Height=36;return button;}
 async Task BrowseAsync(PanelState panel,string path,int history=0){
  if(operationCancellation!=null)return;var endpoint=Endpoint(panel);if(endpoint.IsRemote&&transfers.Uses(endpoint))return;var version=++panel.LoadVersion;
  try {
   var normalized=endpoint.NormalizePath(path);var entries=await endpoint.ListAsync(normalized,lifetime.Token);
   if(lifetime.IsCancellationRequested||version!=panel.LoadVersion)return;
   if(history<0)panel.GoBack();else if(history>0)panel.GoForward();else if(normalized!=panel.Path)panel.Navigate(normalized);
   var remember=panel.Path!=normalized||!panel.Loaded&&panel.Entries.Count==0;panel.Path=normalized;var ownerTab=vm.TabOf(panel);if(ownerTab!=null&&!ownerTab.IsStart&&ownerTab.View=="Files"&&ReferenceEquals(ownerTab.Panel,panel))ownerTab.Title=panel.RemoteLocation?.Name??(endpoint.NameOf(normalized) is {Length:>0} folder?folder:normalized);panel.Entries=entries;panel.Error=null;panel.Loaded=true;if(remember&&stateInitialized&&!endpoint.IsRemote)await UpdateStateAsync(s=>s.Remember(normalized,DateTimeOffset.UtcNow),false);
  }catch(OperationCanceledException){return;}catch(Exception ex){if(version!=panel.LoadVersion)return;panel.Error=ex.Message;panel.Loaded=true;}
  if(!lifetime.IsCancellationRequested)Render();
 }
 IBrush PanelPathBorder(PanelState state){var group=vm.GroupOf(state);return vm.Split&&group!=null&&ReferenceEquals(group,vm.ActiveGroup)?Brush.Parse(dark?"#446C99":"#9DBBE0"):Line;}
 void Activate(PanelState panel){var group=vm.GroupOf(panel);if(group!=null)ActivateGroup(group);}
 Border AddressBar(PanelState panel){
  var ep=Endpoint(panel);
  var pathRoot=ep.IsRemote?"/":(System.IO.Path.GetPathRoot(panel.Path)??"");
  var driveNames=ep.IsRemote?new List<string>{"/"}:System.IO.DriveInfo.GetDrives().Select(d=>d.Name).ToList();
  if(!string.IsNullOrEmpty(pathRoot)&&!driveNames.Any(d=>string.Equals(d,pathRoot,LocalFileProvider.Comparison)))driveNames.Add(pathRoot);
  var driveItems=driveNames.Select(d=>(Label:d=="/"?"/":d.TrimEnd('\\','/'),Target:d)).ToList();
  var selected=driveItems.FirstOrDefault(x=>string.Equals(x.Target,pathRoot,LocalFileProvider.Comparison));
  var selectedLabel=string.IsNullOrEmpty(selected.Label)?(pathRoot=="/"?"/":pathRoot.TrimEnd('\\','/')):selected.Label;
  var driveContent=new StackPanel{Orientation=Orientation.Horizontal,Spacing=4,VerticalAlignment=VerticalAlignment.Center};
  driveContent.Children.Add(Text(selectedLabel,12));driveContent.Children.Add(Glyph("chevron",12,IconInk));
  var driveButton=SubtleButton(driveContent,()=>{});
  driveButton.Padding=new Thickness(8,0);driveButton.MinHeight=32;driveButton.Height=32;driveButton.VerticalAlignment=VerticalAlignment.Center;
  var driveMenu=new MenuFlyout();
  foreach(var item in driveItems){var mi=new MenuItem{Header=item.Label};var target=item.Target;mi.Click+=(_,_)=>_ = BrowseAsync(panel,target);driveMenu.Items.Add(mi);}
  driveButton.Flyout=driveMenu;
  ToolTip.SetTip(driveButton,ep.IsRemote?T("SFTP — katalog główny","SFTP — root directory"):T("Dysk bieżącego folderu — wybierz, aby otworzyć katalog główny","Current folder drive — select to open its root"));
  Avalonia.Automation.AutomationProperties.SetName(driveButton,T("Dysk","Drive")+" "+selectedLabel);
  var crumbs=new StackPanel{Orientation=Orientation.Horizontal,Spacing=0,VerticalAlignment=VerticalAlignment.Center};
  var scroll=new ScrollViewer{Content=crumbs,HorizontalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,VerticalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,VerticalAlignment=VerticalAlignment.Center};
  var editable=new TextBox{Text=panel.Path,CornerRadius=new CornerRadius(5),BorderThickness=new Thickness(0),Padding=new Thickness(10,0),MinHeight=32,VerticalContentAlignment=VerticalAlignment.Center,Background=Brushes.Transparent,FontSize=13,IsVisible=false};
  editable.Resources["TextControlBackground"]=Brushes.Transparent;editable.Resources["TextControlBackgroundPointerOver"]=Brushes.Transparent;editable.Resources["TextControlBackgroundFocused"]=Brushes.Transparent;
  editable.Resources["TextControlBorderBrush"]=Brushes.Transparent;editable.Resources["TextControlBorderBrushPointerOver"]=Brushes.Transparent;editable.Resources["TextControlBorderBrushFocused"]=Brushes.Transparent;
  editable.FocusAdorner=null;editable.VerticalAlignment=VerticalAlignment.Center;
  Border bar=null!;
  void Add(string label,string target){
   if(crumbs.Children.Count>0){var sep=Text("›",12,Muted);sep.Margin=new Thickness(1,0);crumbs.Children.Add(sep);}
   var content=Text(label,13);content.VerticalAlignment=VerticalAlignment.Center;
   var button=SubtleButton(content,()=>_ = BrowseAsync(panel,target));
   button.Padding=new Thickness(6,0);button.MinHeight=30;button.Height=30;button.VerticalAlignment=VerticalAlignment.Center;
   crumbs.Children.Add(button);
  }
  void ShowCrumbs(){
   crumbs.Children.Clear();
   var path=panel.Path;var rest=pathRoot.Length>0&&path.Length>=pathRoot.Length?path[pathRoot.Length..]:path;
   var current=pathRoot;var added=false;
   foreach(var part in rest.Split(new[]{'\\','/'},StringSplitOptions.RemoveEmptyEntries)){
    current=ep.IsRemote?RemotePath.Child(current,part):System.IO.Path.Combine(current,part);
    Add(part,current);added=true;
   }
   if(!added){var rootText=Text(T("Folder główny","Root folder"),12,Muted);rootText.Margin=new Thickness(8,0);crumbs.Children.Add(rootText);}
   editable.IsVisible=false;scroll.IsVisible=true;
  }
  void EditPath(){editable.Text=panel.Path;scroll.IsVisible=false;editable.IsVisible=true;editable.Focus();editable.SelectAll();}
  var separator=new Border{Width=1,Background=Line,VerticalAlignment=VerticalAlignment.Stretch,Margin=new Thickness(0,6)};
  var inner=new Grid{ColumnDefinitions=new ColumnDefinitions("Auto,Auto,*")};
  Grid.SetColumn(driveButton,0);inner.Children.Add(driveButton);
  Grid.SetColumn(separator,1);inner.Children.Add(separator);
  var contentArea=new Grid{Children={scroll,editable}};Grid.SetColumn(contentArea,2);inner.Children.Add(contentArea);
  bar=new Border{CornerRadius=new CornerRadius(6),BorderBrush=PanelPathBorder(panel),BorderThickness=new Thickness(1),Background=Surface,MinHeight=34,Margin=new Thickness(4,0),VerticalAlignment=VerticalAlignment.Center,ClipToBounds=true,Child=inner};
  ToolTip.SetTip(bar,T("Kliknij element ścieżki, aby przejść; dwuklik lub Ctrl+L edytuje ścieżkę","Click a path segment to navigate; double-click or Ctrl+L edits the path"));
  bar.DoubleTapped+=(_,e)=>{if(e.Source is Visual v&&v.GetSelfAndVisualAncestors().OfType<Button>().Any())return;EditPath();};
  editable.GotFocus+=(_,_)=>bar.BorderBrush=Accent;editable.LostFocus+=(_,_)=>bar.BorderBrush=PanelPathBorder(panel);
  editable.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){e.Handled=true;_ = BrowseAsync(panel,editable.Text??panel.Path);}else if(e.Key==Key.Escape){e.Handled=true;ShowCrumbs();}};
  pathEditActions[panel]=EditPath;
  ShowCrumbs();
  return bar;
 }
 Control FilePanel(PanelState panel){
  var wrap=new Grid{RowDefinitions=new RowDefinitions("Auto,Auto,*,Auto")};
  var nav=new Grid{ColumnDefinitions=new ColumnDefinitions("Auto,*,Auto,Auto,Auto"),Margin=new Thickness(0,0,0,4)};
  var arrows=new StackPanel{Orientation=Orientation.Horizontal,Spacing=2};
  var back=PaneIcon("back",T("Wstecz","Back"),()=>{if(panel.Back.TryPeek(out var p))_ = BrowseAsync(panel,p,-1);});back.IsEnabled=panel.Back.Count>0;arrows.Children.Add(back);
  var forward=PaneIcon("forward",T("Dalej","Forward"),()=>{if(panel.Forward.TryPeek(out var p))_ = BrowseAsync(panel,p,1);});forward.IsEnabled=panel.Forward.Count>0;arrows.Children.Add(forward);
  arrows.Children.Add(PaneIcon("up",T("W górę","Up"),()=>{var parent=Endpoint(panel).ParentPath(panel.Path);if(parent!=null)_ = BrowseAsync(panel,parent);}));arrows.Children.Add(PaneIcon("refresh",T("Odśwież","Refresh"),()=>_ = RefreshPanelAsync(panel)));nav.Children.Add(arrows);
  var addressBar=AddressBar(panel);Grid.SetColumn(addressBar,1);nav.Children.Add(addressBar);pathBoxes[panel]=addressBar;
  var hidden=PaneIcon(panel.ShowHidden?"eye-rays":"eye",panel.ShowHidden?T("Ukryte pliki: widoczne","Hidden files: shown"):T("Ukryte pliki: ukryte","Hidden files: hidden"),()=>{panel.ShowHidden=!panel.ShowHidden;Render();},panel.ShowHidden?Accent:IconInk);Grid.SetColumn(hidden,2);nav.Children.Add(hidden);
  var pick=PaneIcon(panel.RemoteLocation==null?"folder":"server",T("Wybierz lokalizację","Choose location"),()=>{});AttachLocationMenu(pick,panel);Grid.SetColumn(pick,3);nav.Children.Add(pick);
  if(vm.Split){
   var group=vm.GroupOf(panel);
   var close=PaneIcon("close",T("Zamknij ten panel","Close this pane"),()=>ClosePaneGroup(group),IconInk);
   close.Name="ClosePaneButton";Grid.SetColumn(close,4);nav.Children.Add(close);
  }else{
   var split=PaneIcon("split",T("Podziel na dwa panele","Split into two panes"),SplitWithHomePane,IconInk);
   split.Name="SplitPaneButton";Grid.SetColumn(split,4);nav.Children.Add(split);
  }
  wrap.Children.Add(nav);
  var message=Text(panel.Error??"",12,Brushes.Orange);message.TextWrapping=TextWrapping.Wrap;message.Margin=new Thickness(0,4);message.IsVisible=panel.Error!=null;Grid.SetRow(message,1);wrap.Children.Add(message);
  const string columns="28,*,80,90,140";
  var header=new Grid{ColumnDefinitions=new ColumnDefinitions(columns),Height=32,Background=Brush.Parse(dark?"#172332":"#EDF3FA"),Margin=new Thickness(0,0,0,4)};
  var list=new ListBox{Background=Brushes.Transparent,SelectionMode=SelectionMode.Multiple};
  Avalonia.Automation.AutomationProperties.SetName(list,T("Pliki: ","Files: ")+panel.Path);
  var status=Text("",12,Muted);status.Margin=new Thickness(0,6,0,0);Grid.SetRow(status,3);wrap.Children.Add(status);
  bool filling=false;
  IEnumerable<FileEntry> Visible(){var q=panel.Entries.Where(f=>(panel.ShowHidden||!f.IsHidden)&&f.Name.Contains(panel.Filter,StringComparison.OrdinalIgnoreCase));Func<FileEntry,object> key=panel.Sort switch{"Size"=>e=>e.Size,"Modified"=>e=>e.Modified,"Type"=>e=>e.IsDirectory?"":System.IO.Path.GetExtension(e.Name),_=>e=>e.Name.ToUpperInvariant()};return q.OrderByDescending(e=>e.IsDirectory).ThenBy(e=>panel.Descending?null:key(e)).ThenByDescending(e=>panel.Descending?key(e):null);}
  void Fill(){filling=true;var visible=Visible().ToArray();panel.Selected.IntersectWith(visible.Select(e=>e.FullPath));list.Items.Clear();foreach(var entry in visible){
   var row=new Grid{ColumnDefinitions=new ColumnDefinitions(columns)};row.Children.Add(Glyph(entry.IsDirectory?"folder":"file",19,entry.IsLink?Muted:Accent));var name=Text(entry.Name+(entry.IsLink?" ↗":""),13);name.TextTrimming=TextTrimming.CharacterEllipsis;Grid.SetColumn(name,1);row.Children.Add(name);
   var size=Text(entry.IsDirectory?"—":SizeLabel(entry.Size),12,Muted);Grid.SetColumn(size,2);row.Children.Add(size);var type=Text(entry.IsLink?T("Dowiązanie","Link"):entry.IsDirectory?T("Folder","Folder"):System.IO.Path.GetExtension(entry.Name),12,Muted);Grid.SetColumn(type,3);row.Children.Add(type);
   var modified=Text(entry.Modified.ToString("dd.MM.yyyy HH:mm"),12,Muted);Grid.SetColumn(modified,4);row.Children.Add(modified);
   var item=new ListBoxItem{Content=row,Tag=entry,Height=40,Padding=new Thickness(4,0),HorizontalContentAlignment=HorizontalAlignment.Stretch,IsSelected=panel.Selected.Contains(entry.FullPath)};item.PointerPressed+=(_,e)=>{if(e.GetCurrentPoint(item).Properties.IsRightButtonPressed&&!item.IsSelected){list.SelectedItems?.Clear();item.IsSelected=true;}};list.Items.Add(item);
  }status.Text=$"{list.ItemCount} / {panel.Entries.Count} · "+T("Zaznaczono: ","Selected: ")+panel.Selected.Count+ConnectionLabel(panel);filling=false;}
  listUpdaters[panel]=Fill;
  var h=0;foreach(var (label,key) in new[]{(T("Nazwa","Name"),"Name"),(T("Rozmiar","Size"),"Size"),(T("Typ","Type"),"Type"),(T("Zmodyfikowano","Modified"),"Modified")}){var button=Btn(label+(panel.Sort==key?(panel.Descending?" ↓":" ↑"):""),()=>{panel.Descending=panel.Sort==key&&!panel.Descending;panel.Sort=key;Render();});button.Padding=new Thickness(2,0);button.MinHeight=0;button.Height=32;button.FontSize=12;button.BorderThickness=new Thickness(0);button.Background=Brushes.Transparent;button.CornerRadius=new CornerRadius(0);button.VerticalContentAlignment=VerticalAlignment.Center;Grid.SetColumn(button,++h);header.Children.Add(button);}
  list.SelectionChanged+=(_,_)=>{if(filling)return;panel.Selected.Clear();foreach(var i in list.SelectedItems?.OfType<ListBoxItem>()??Enumerable.Empty<ListBoxItem>())if(i.Tag is FileEntry entry)panel.Selected.Add(entry.FullPath);status.Text=$"{list.ItemCount} / {panel.Entries.Count} · "+T("Zaznaczono: ","Selected: ")+panel.Selected.Count;};
  list.DoubleTapped+=(_,_)=>{if(list.SelectedItem is ListBoxItem{Tag:FileEntry e}&&e.IsDirectory)_ = BrowseAsync(panel,e.FullPath);};
  list.KeyDown+=(_,e)=>{if(e.Key==Key.F5){e.Handled=true;_ = RefreshPanelAsync(panel);return;}if(e.KeyModifiers.HasFlag(KeyModifiers.Control)&&e.Key==Key.A){list.SelectAll();e.Handled=true;return;}string? cmd=null;if(e.KeyModifiers.HasFlag(KeyModifiers.Control))cmd=e.Key switch{Key.C=>"copy",Key.X=>"cut",Key.V=>"paste",Key.F=>"focus-search",_=>null};else cmd=e.Key switch{Key.F2=>"rename",Key.Delete=>"delete",Key.Enter=>"open",_=>null};if(cmd=="focus-search"){e.Handled=true;ToggleTitleSearch();return;}if(cmd!=null){e.Handled=true;_ = ExecuteAsync(cmd,panel);}};
  var context=new ContextMenu();var contextCommands=new List<(string Label,string Command)>{(T("Kopiuj","Copy"),"copy"),(T("Wytnij","Cut"),"cut"),(T("Wklej","Paste"),"paste"),(T("Zmień nazwę","Rename"),"rename"),(Endpoint(panel).IsRemote?T("Usuń TRWALE z SFTP…","Delete PERMANENTLY from SFTP…"):T("Do kosza…","Recycle…"),"delete"),(T("Nowy folder…","New folder…"),"new"),(T("Nowy plik…","New file…"),"new-file")};if(!Endpoint(panel).IsRemote){contextCommands.Add((T("Kopiuj ścieżkę","Copy path"),"copy-path"));contextCommands.Add((T("Pokaż w Eksploratorze","Show in Explorer"),"reveal"));}if(OtherPanel(panel)!=null){var otherLeft=ReferenceEquals(vm.GroupOf(panel),vm.Right);contextCommands.Add((otherLeft?T("Kopiuj do lewego panelu","Copy to left pane"):T("Kopiuj do prawego panelu","Copy to right pane"),"other-copy"));contextCommands.Add((otherLeft?T("Przenieś do lewego panelu","Move to left pane"):T("Przenieś do prawego panelu","Move to right pane"),"other-move"));}foreach(var (label,cmd) in contextCommands){var item=new MenuItem{Header=label};item.Click+=(_,_)=>_ = ExecuteAsync(cmd,panel);context.Items.Add(item);}list.ContextMenu=context;AttachLongPressMenu(list,context);
  var table=new Grid{RowDefinitions=new RowDefinitions("Auto,*"),MinWidth=580};table.Children.Add(header);Grid.SetRow(list,1);table.Children.Add(list);var tableScroll=new ScrollViewer{Content=table,HorizontalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,VerticalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled};Grid.SetRow(tableScroll,2);wrap.Children.Add(tableScroll);
  Fill();var frame=new Border{Background=Brushes.Transparent,BorderThickness=new Thickness(0),Padding=new Thickness(0),Child=wrap};panelFrames[panel]=frame;AttachFileDragDrop(list,frame,panel);frame.AddHandler(PointerPressedEvent,(_,_)=>Activate(panel),RoutingStrategies.Tunnel,true);frame.GotFocus+=(_,_)=>Activate(panel);
  if(!panel.Loaded)Dispatcher.UIThread.Post(()=>_ = BrowseAsync(panel,panel.Path));return frame;
 }

 static string SizeLabel(long bytes)=>bytes<1024?bytes+" B":bytes<1048576?(bytes/1024d).ToString("0.#")+" KB":bytes<1073741824?(bytes/1048576d).ToString("0.#")+" MB":(bytes/1073741824d).ToString("0.#")+" GB";
 string EndpointDescription(IFileEndpoint endpoint)=>endpoint is Courier.Infrastructure.SftpFileProvider remote?$"{remote.Location.Username}@{remote.Location.Host}:{remote.Location.Port}":T("Lokalny","Local");
 Control OperationPanel(){var row=new Grid{ColumnDefinitions=new ColumnDefinitions("*,Auto"),Margin=new Thickness(20,8)};var status=Text(operationStatus,13);status.TextTrimming=TextTrimming.CharacterEllipsis;ToolTip.SetTip(status,operationStatus);row.Children.Add(status);var cancel=Btn(T("Anuluj","Cancel"),()=>operationCancellation?.Cancel());Grid.SetColumn(cancel,1);row.Children.Add(cancel);return new Border{Background=Surface,Child=row};}
 async Task ExecuteAsync(string command,PanelState panel){
  if(operationCancellation!=null){await MessageAsync(T("Poczekaj na zakończenie bieżącej operacji.","Wait for the current operation."));return;}
  var selected=panel.Selected.ToArray();var source=Endpoint(panel);
  if(command=="copy-path"){if(selected.Length==0)return;var clipboard=TopLevel.GetTopLevel(this)?.Clipboard;if(clipboard==null)return;await clipboard.SetTextAsync(string.Join(Environment.NewLine,selected));return;}
  if(command=="reveal"){var path=selected.Length>0?selected[0]:panel.Path;if(source.IsRemote){await MessageAsync(T("Pokaż w Eksploratorze jest dostępne tylko dla plików lokalnych.","Show in Explorer is available for local files only."));return;}if(!OperatingSystem.IsWindows()){await MessageAsync(T("Pokaż w Eksploratorze jest dostępne tylko na Windows.","Show in Explorer is available on Windows only."));return;}try{if(Directory.Exists(path))System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe","\""+path+"\""){UseShellExecute=true});else if(File.Exists(path))System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe","/select,\""+path+"\""){UseShellExecute=true});}catch(Exception ex){await MessageAsync(ex.Message);}return;}
  if(command is "copy" or "cut"){if(selected.Length>0)clipboard=(source,selected,command=="cut");return;}
  if(command=="open"){if(selected.Length==1&&panel.Entries.Any(e=>e.FullPath==selected[0]&&e.IsDirectory))await BrowseAsync(panel,selected[0]);return;}
  var other=OtherPanel(panel);
  if(command is "delete" or "rename" or "other-copy" or "other-move" && selected.Length==0)return;
  if(command is "paste" or "other-copy" or "other-move"){if(command!="paste"&&other==null)return;await QueueCommandAsync(command,panel,other);return;}
  if(transfers.Uses(source)){await MessageAsync(T("Poczekaj na transfery korzystające z tej lokalizacji.","Wait for transfers using this location."));return;}
  using var cancellation=CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);operationCancellation=cancellation;operationStatus=T("Operacja na plikach…","File operation…");
  try{
   if(command=="new"){var name=await PromptAsync(T("Nowy folder","New folder"),"");if(name!=null)await source.CreateDirectoryAsync(panel.Path,name,cancellation.Token);}
   else if(command=="new-file"){var name=await PromptAsync(T("Nowy plik — nazwa i rozszerzenie","New file — name and extension"),"Nowy plik.txt");if(name!=null)await source.CreateFileAsync(panel.Path,name,cancellation.Token);}
   else if(command=="rename"){if(selected.Length!=1)throw new IOException("Zaznacz dokładnie jeden element.");var name=await PromptAsync(T("Zmień nazwę","Rename"),source.NameOf(selected[0]));if(name!=null)await source.RenameAsync(selected[0],name,cancellation.Token);}
   else if(command=="delete"){
    var remote=source.IsRemote;
    if((!remote&&!appState.Preferences.ConfirmDelete)||await ConfirmAsync(remote?T("TRWAŁE usunięcie z SFTP","PERMANENT SFTP deletion"):T("Przenieść do kosza?","Move to Recycle Bin?"),(remote?T("SFTP nie ma kosza. Tej operacji nie można cofnąć.\n","SFTP has no Recycle Bin. This cannot be undone.\n")+panel.RemoteLocation?.Host+"\n":"")+string.Join(Environment.NewLine,selected),remote?T("Usuń trwale","Delete permanently"):T("Do kosza","Recycle")))foreach(var path in selected){if(remote)await source.DeletePermanentAsync(path,cancellation.Token);else await source.RecycleAsync(path,cancellation.Token);}
   }
  }catch(OperationCanceledException){if(!lifetime.IsCancellationRequested)await MessageAsync(T("Operacja anulowana. Ukończone elementy pozostają w celu.","Operation cancelled. Completed items remain at the destination."));}
   catch(Exception ex){if(!lifetime.IsCancellationRequested)await MessageAsync(ex.Message);}
  finally{operationCancellation=null;foreach(var tab in vm.AllTabs)tab.Panel.Loaded=false;if(!lifetime.IsCancellationRequested)Render();}
 }
 Window Dialog(string title,Control content){var w=new Window{Title=title,Width=500,Height=410,MinWidth=360,MinHeight=230,WindowStartupLocation=WindowStartupLocation.CenterOwner,Foreground=Ink};ApplyDialogChrome(w,new ScrollViewer{Content=new Border{Padding=new Thickness(22),Child=content}});return w;}
 async Task MessageAsync(string message){var text=Text(message);text.TextWrapping=TextWrapping.Wrap;var content=Stack(text);var w=Dialog(T("Courier — informacja","Courier — message"),content);content.Children.Add(Btn("OK",w.Close,true));await w.ShowDialog(this);}
 async Task<string?> PromptAsync(string title,string value){var input=new TextBox{Text=value};var content=Stack(Text(title,20),input);var w=Dialog(title,content);content.Children.Add(Btn(T("Zapisz","Save"),()=>w.Close(input.Text),true));content.Children.Add(Btn(T("Anuluj","Cancel"),()=>w.Close(null)));w.Opened+=(_,_)=>{input.Focus();input.SelectAll();};return await w.ShowDialog<string?>(this);}
 async Task<bool> ConfirmAsync(string title,string message,string confirm){var text=Text(message,13);text.TextWrapping=TextWrapping.Wrap;var content=Stack(Text(title,20),new ScrollViewer{Content=text,MaxHeight=140});var w=Dialog(title,content);content.Children.Add(Btn(T("Anuluj","Cancel"),()=>w.Close(false)));content.Children.Add(Btn(confirm,()=>w.Close(true),true));return await w.ShowDialog<bool>(this);}
 async Task<ConflictChoice> ChooseConflictAsync(string path,bool directory,CancellationToken ct=default,bool offerBatch=false){
  var text=Text(T("Nazwa już istnieje: ","Name already exists: ")+path,13);text.TextWrapping=TextWrapping.Wrap;var content=Stack(text);var applyAll=new CheckBox{Content=T("Zastosuj do wszystkich w tej partii","Apply to all in this batch"),IsVisible=offerBatch,IsChecked=false};if(offerBatch)content.Children.Add(applyAll);var w=Dialog(T("Konflikt nazw","Name conflict"),content);
  foreach(var (label,choice) in new[]{(T("Pomiń","Skip"),ConflictChoice.Skip),(T("Zmień nazwę automatycznie","Rename automatically"),ConflictChoice.Rename),(T("Nadpisz plik","Overwrite file"),ConflictChoice.Overwrite),(T("Anuluj","Cancel"),ConflictChoice.Cancel)}){if(directory&&choice==ConflictChoice.Overwrite)continue;content.Children.Add(Btn(label,()=>w.Close(choice)));}
  ct.ThrowIfCancellationRequested();using var registration=ct.Register(()=>Dispatcher.UIThread.Post(()=>w.Close(ConflictChoice.Cancel)));var result=await w.ShowDialog<ConflictChoice>(this);
  if(offerBatch&&applyAll.IsChecked==true&&result!=ConflictChoice.Cancel)conflictBatchChoice=result;
  return result;
 }
}
