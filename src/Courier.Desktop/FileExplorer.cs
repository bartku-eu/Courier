using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Courier.Core;
namespace Courier;
public partial class MainWindow {
 readonly IFileProvider files;
 readonly CancellationTokenSource lifetime=new();
 CancellationTokenSource? operationCancellation;
 string operationStatus="";
 (IFileEndpoint Endpoint,string[] Paths,bool Move)? clipboard;
 readonly Dictionary<PanelState,Border> panelFrames=new();
 PanelState ActivePanel=>vm.Current.Active==1&&vm.Current.Split?vm.Current.Right:vm.Current.Left;
 async Task PickFolderAsync(PanelState? panel=null){
  if(operationCancellation!=null)return;
  try {var chosen=await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions{Title=T("Wybierz folder lokalny","Choose a local folder"),AllowMultiple=false});var path=chosen.FirstOrDefault()?.TryGetLocalPath();if(path!=null){if(panel==null){vm.Open(System.IO.Path.GetFileName(path));vm.Current.Split=splitDefault;ConfigureNewTab();panel=vm.Current.Left;}UseLocal(panel);await BrowseAsync(panel,path);}}
  catch(Exception ex){await MessageAsync(ex.Message);}
 }
 async Task OpenLocalAsync(string path){if(operationCancellation!=null)return;UseLocal(vm.Current.Left);vm.Open(System.IO.Path.GetFileName(path.TrimEnd(System.IO.Path.DirectorySeparatorChar)));vm.Current.Split=splitDefault;ConfigureNewTab();await BrowseAsync(vm.Current.Left,path);}
 Control Explorer(){
  panelFrames.Clear();
  var panels=new Grid{ColumnDefinitions=new ColumnDefinitions(vm.Current.Split?"*,12,*":"*")};panels.Children.Add(FilePanel(vm.Current.Left,0));
  if(vm.Current.Split){var splitter=new GridSplitter{Width=32,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Stretch,Background=Brushes.Transparent};ToolTip.SetTip(splitter,T("Zmień szerokość paneli","Resize panes"));Grid.SetColumn(splitter,1);panels.Children.Add(splitter);var divider=new Border{Width=2,HorizontalAlignment=HorizontalAlignment.Center,Background=Accent,IsHitTestVisible=false};Grid.SetColumn(divider,1);panels.Children.Add(divider);AttachTouchSplitter(panels,splitter);var right=FilePanel(vm.Current.Right,1);Grid.SetColumn(right,2);panels.Children.Add(right);}
  return panels;
 }
 Button PaneIcon(string icon,string label,Action action){var button=ChromeButton(icon,label,action,40);button.Height=36;return button;}
 async Task BrowseAsync(PanelState panel,string path,int history=0){
  if(operationCancellation!=null)return;var endpoint=Endpoint(panel);if(endpoint.IsRemote&&transfers.Uses(endpoint))return;var version=++panel.LoadVersion;
  try {
   var normalized=endpoint.NormalizePath(path);var entries=await endpoint.ListAsync(normalized,lifetime.Token);
   if(lifetime.IsCancellationRequested||version!=panel.LoadVersion)return;
   if(history<0)panel.GoBack();else if(history>0)panel.GoForward();else if(normalized!=panel.Path)panel.Navigate(normalized);
   var remember=panel.Path!=normalized||!panel.Loaded&&panel.Entries.Count==0;panel.Path=normalized;if(vm.Current.Left==panel&&!vm.Current.IsStart&&vm.Current.View=="Files")vm.Current.Title=panel.RemoteLocation?.Name??(endpoint.NameOf(normalized) is {Length:>0} folder?folder:normalized);panel.Entries=entries;panel.Error=null;panel.Loaded=true;if(remember&&stateInitialized&&!endpoint.IsRemote)await UpdateStateAsync(s=>s.Remember(normalized,DateTimeOffset.UtcNow),false);
  }catch(OperationCanceledException){return;}catch(Exception ex){if(version!=panel.LoadVersion)return;panel.Error=ex.Message;panel.Loaded=true;}
  if(!lifetime.IsCancellationRequested)Render();
 }
 void Activate(PanelState panel,int index){vm.Current.Active=index;}
 Control FilePanel(PanelState panel,int index){
  var wrap=new Grid{RowDefinitions=new RowDefinitions("Auto,Auto,Auto,Auto,*,Auto")};
  var nav=new Grid{ColumnDefinitions=new ColumnDefinitions("Auto,*,Auto,Auto"),Margin=new Thickness(0,0,0,8)};
  var arrows=new StackPanel{Orientation=Orientation.Horizontal,Spacing=2};
  var back=PaneIcon("back",T("Wstecz","Back"),()=>{if(panel.Back.TryPeek(out var p))_ = BrowseAsync(panel,p,-1);});back.IsEnabled=panel.Back.Count>0;arrows.Children.Add(back);
  var forward=PaneIcon("forward",T("Dalej","Forward"),()=>{if(panel.Forward.TryPeek(out var p))_ = BrowseAsync(panel,p,1);});forward.IsEnabled=panel.Forward.Count>0;arrows.Children.Add(forward);
  arrows.Children.Add(PaneIcon("up",T("W górę","Up"),()=>{var parent=Endpoint(panel).ParentPath(panel.Path);if(parent!=null)_ = BrowseAsync(panel,parent);}));arrows.Children.Add(PaneIcon("refresh",T("Odśwież","Refresh"),()=>_ = RefreshPanelAsync(panel)));nav.Children.Add(arrows);
  var path=new TextBox{CornerRadius=new CornerRadius(8),BorderBrush=Line,Background=Surface,Text=panel.Path,Margin=new Thickness(6,0),MinWidth=50};path.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){e.Handled=true;_ = BrowseAsync(panel,path.Text??panel.Path);}};Grid.SetColumn(path,1);nav.Children.Add(path);
  var pick=PaneIcon(panel.RemoteLocation==null?"folder":"server",T("Wybierz lokalizację","Choose location"),()=>{});AttachLocationMenu(pick,panel);Grid.SetColumn(pick,2);nav.Children.Add(pick);var split=PaneIcon(vm.Current.Split?"single":"split",vm.Current.Split?T("Jeden panel","Single pane"):T("Dwa panele","Split view"),ToggleSplitView);Grid.SetColumn(split,3);nav.Children.Add(split);wrap.Children.Add(nav);
  var filters=new Grid{ColumnDefinitions=new ColumnDefinitions("120,*,Auto"),Margin=new Thickness(0,0,0,8)};
  var driveNames=Endpoint(panel).IsRemote?new List<string>{"/"}:System.IO.DriveInfo.GetDrives().Select(d=>d.Name).ToList();
  var currentRoot=Endpoint(panel).IsRemote?"/":System.IO.Path.GetPathRoot(panel.Path);
  if(!string.IsNullOrEmpty(currentRoot)&&!driveNames.Any(d=>string.Equals(d,currentRoot,LocalFileProvider.Comparison)))driveNames.Add(currentRoot);
  var selectedDrive=driveNames.FirstOrDefault(d=>string.Equals(d,currentRoot,LocalFileProvider.Comparison));
  var drives=new ComboBox{CornerRadius=new CornerRadius(9),BorderBrush=Line,Background=Surface,MinHeight=32,VerticalContentAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Stretch,ItemsSource=driveNames,SelectedItem=selectedDrive};
  ToolTip.SetTip(drives,Endpoint(panel).IsRemote?T("SFTP — katalog główny","SFTP — root directory"):T("Dysk bieżącego folderu — wybierz, aby otworzyć katalog główny","Current folder drive — select to open its root"));
  drives.SelectionChanged+=(_,_)=>{if(drives.SelectedItem is string d&&!string.Equals(d,panel.Path,LocalFileProvider.Comparison))_ = BrowseAsync(panel,d);};filters.Children.Add(drives);
  var filter=new TextBox{CornerRadius=new CornerRadius(9),Background=Brush.Parse(dark?"#263344":"#FFFFFF"),BorderBrush=Brush.Parse(dark?"#3B4B60":"#D4E0EE"),Padding=new Thickness(10,5),MinHeight=32,FontSize=13,VerticalContentAlignment=VerticalAlignment.Center,MinWidth=0,Text=panel.Filter,Watermark=T("Szukaj w folderze…","Search folder…"),Margin=new Thickness(8,0)};Grid.SetColumn(filter,1);filters.Children.Add(filter);
  var hidden=new CheckBox{Margin=new Thickness(8,0,0,0),Content=T("Ukryte","Hidden"),IsChecked=panel.ShowHidden};Grid.SetColumn(hidden,2);filters.Children.Add(hidden);Grid.SetRow(filters,1);wrap.Children.Add(filters);
  var ops=new WrapPanel{Orientation=Orientation.Horizontal};
  void Add(string icon,string label,string cmd){var button=PaneIcon(icon,label,()=>_ = ExecuteAsync(cmd,panel));button.Width=48;button.Height=36;ops.Children.Add(button);}
  void Separator()=>ops.Children.Add(new Border{Width=1,Height=20,Background=Line,Margin=new Thickness(8,7),VerticalAlignment=VerticalAlignment.Center});
  var newButton=Btn("",()=>{});newButton.MinHeight=36;newButton.Height=36;newButton.Padding=new Thickness(8,0);newButton.BorderThickness=new Thickness(0);
  var newContent=new StackPanel{Orientation=Orientation.Horizontal,Spacing=7};newContent.Children.Add(Glyph("plus",16,Accent));newContent.Children.Add(Text(T("Nowy","New"),13));newContent.Children.Add(Glyph("chevron",12,Muted));newButton.Content=newContent;
  Avalonia.Automation.AutomationProperties.SetName(newButton,T("Nowy — folder lub plik","New — folder or file"));
  var newMenu=new MenuFlyout();foreach(var (label,icon,command) in new[]{(T("Nowy folder","New folder"),"folder","new"),(T("Nowy plik","New file"),"file","new-file")}){var item=new MenuItem{Header=label,Icon=Glyph(icon,18,Accent)};item.Click+=(_,_)=>_ = ExecuteAsync(command,panel);newMenu.Items.Add(item);}newButton.Flyout=newMenu;ops.Children.Add(newButton);Separator();
  Add("cut",T("Wytnij (Ctrl+X)","Cut (Ctrl+X)"),"cut");Add("copy",T("Kopiuj (Ctrl+C)","Copy (Ctrl+C)"),"copy");Add("paste",T("Wklej (Ctrl+V)","Paste (Ctrl+V)"),"paste");Add("rename",T("Zmień nazwę (F2)","Rename (F2)"),"rename");Add("delete",Endpoint(panel).IsRemote?T("Usuń TRWALE z SFTP (Delete)","Delete PERMANENTLY from SFTP (Delete)"):T("Do kosza (Delete)","Recycle (Delete)"),"delete");
  if(vm.Current.Split){Separator();Add("copy-other",T("Kopiuj do drugiego panelu","Copy to other pane"),"other-copy");Add("move-other",T("Przenieś do drugiego panelu","Move to other pane"),"other-move");}var commandBar=new Border{Child=ops,Padding=new Thickness(0,3,0,6),Margin=new Thickness(0,1,0,6),BorderBrush=Line,BorderThickness=new Thickness(0,0,0,1)};Grid.SetRow(commandBar,2);wrap.Children.Add(commandBar);
  var message=Text(panel.Error??"",12,Brushes.Orange);message.TextWrapping=TextWrapping.Wrap;message.Margin=new Thickness(0,4);message.IsVisible=panel.Error!=null;Grid.SetRow(message,3);wrap.Children.Add(message);
  const string columns="28,*,80,90,140";
  var header=new Grid{ColumnDefinitions=new ColumnDefinitions(columns),Height=36,Background=Brush.Parse(dark?"#172332":"#EDF3FA"),Margin=new Thickness(0,2,0,5)};
  var list=new ListBox{Background=Brushes.Transparent,SelectionMode=SelectionMode.Multiple};
  Avalonia.Automation.AutomationProperties.SetName(list,T("Pliki: ","Files: ")+panel.Path);
  var status=Text("",12,Muted);status.Margin=new Thickness(0,10,0,0);Grid.SetRow(status,5);wrap.Children.Add(status);
  bool filling=false;
  IEnumerable<FileEntry> Visible(){var q=panel.Entries.Where(f=>(panel.ShowHidden||!f.IsHidden)&&f.Name.Contains(panel.Filter,StringComparison.OrdinalIgnoreCase));Func<FileEntry,object> key=panel.Sort switch{"Size"=>e=>e.Size,"Modified"=>e=>e.Modified,"Type"=>e=>e.IsDirectory?"":System.IO.Path.GetExtension(e.Name),_=>e=>e.Name.ToUpperInvariant()};return q.OrderByDescending(e=>e.IsDirectory).ThenBy(e=>panel.Descending?null:key(e)).ThenByDescending(e=>panel.Descending?key(e):null);}
  void Fill(){filling=true;var visible=Visible().ToArray();panel.Selected.IntersectWith(visible.Select(e=>e.FullPath));list.Items.Clear();foreach(var entry in visible){
   var row=new Grid{ColumnDefinitions=new ColumnDefinitions(columns)};row.Children.Add(Glyph(entry.IsDirectory?"folder":"file",19,entry.IsLink?Muted:Accent));var name=Text(entry.Name+(entry.IsLink?" ↗":""),13);name.TextTrimming=TextTrimming.CharacterEllipsis;Grid.SetColumn(name,1);row.Children.Add(name);
   var size=Text(entry.IsDirectory?"—":SizeLabel(entry.Size),12,Muted);Grid.SetColumn(size,2);row.Children.Add(size);var type=Text(entry.IsLink?T("Dowiązanie","Link"):entry.IsDirectory?T("Folder","Folder"):System.IO.Path.GetExtension(entry.Name),12,Muted);Grid.SetColumn(type,3);row.Children.Add(type);
   var modified=Text(entry.Modified.ToString("dd.MM.yyyy HH:mm"),12,Muted);Grid.SetColumn(modified,4);row.Children.Add(modified);
   var item=new ListBoxItem{Content=row,Tag=entry,Height=40,Padding=new Thickness(4,0),HorizontalContentAlignment=HorizontalAlignment.Stretch,IsSelected=panel.Selected.Contains(entry.FullPath)};item.PointerPressed+=(_,e)=>{if(e.GetCurrentPoint(item).Properties.IsRightButtonPressed&&!item.IsSelected){list.SelectedItems?.Clear();item.IsSelected=true;}};list.Items.Add(item);
  }status.Text=$"{list.ItemCount} / {panel.Entries.Count} · "+T("Zaznaczono: ","Selected: ")+panel.Selected.Count+ConnectionLabel(panel);filling=false;}
  var h=0;foreach(var (label,key) in new[]{(T("Nazwa","Name"),"Name"),(T("Rozmiar","Size"),"Size"),(T("Typ","Type"),"Type"),(T("Zmodyfikowano","Modified"),"Modified")}){var button=Btn(label+(panel.Sort==key?(panel.Descending?" ↓":" ↑"):""),()=>{panel.Descending=panel.Sort==key&&!panel.Descending;panel.Sort=key;Render();});button.Padding=new Thickness(2);button.BorderThickness=new Thickness(0);Grid.SetColumn(button,++h);header.Children.Add(button);}
  filter.TextChanged+=(_,_)=>{panel.Filter=filter.Text??"";Fill();};hidden.IsCheckedChanged+=(_,_)=>{panel.ShowHidden=hidden.IsChecked==true;Fill();};
  list.SelectionChanged+=(_,_)=>{if(filling)return;panel.Selected.Clear();foreach(var i in list.SelectedItems?.OfType<ListBoxItem>()??Enumerable.Empty<ListBoxItem>())if(i.Tag is FileEntry entry)panel.Selected.Add(entry.FullPath);status.Text=$"{list.ItemCount} / {panel.Entries.Count} · "+T("Zaznaczono: ","Selected: ")+panel.Selected.Count;};
  list.DoubleTapped+=(_,_)=>{if(list.SelectedItem is ListBoxItem{Tag:FileEntry e}&&e.IsDirectory)_ = BrowseAsync(panel,e.FullPath);};
  list.KeyDown+=(_,e)=>{if(e.Key==Key.F5){e.Handled=true;_ = RefreshPanelAsync(panel);return;}if(e.KeyModifiers.HasFlag(KeyModifiers.Control)&&e.Key==Key.A){list.SelectAll();e.Handled=true;return;}string? cmd=null;if(e.KeyModifiers.HasFlag(KeyModifiers.Control))cmd=e.Key switch{Key.C=>"copy",Key.X=>"cut",Key.V=>"paste",_=>null};else cmd=e.Key switch{Key.F2=>"rename",Key.Delete=>"delete",Key.Enter=>"open",_=>null};if(cmd!=null){e.Handled=true;_ = ExecuteAsync(cmd,panel);}};
  var context=new ContextMenu();var contextCommands=new List<(string Label,string Command)>{(T("Kopiuj","Copy"),"copy"),(T("Wytnij","Cut"),"cut"),(T("Wklej","Paste"),"paste"),(T("Zmień nazwę","Rename"),"rename"),(Endpoint(panel).IsRemote?T("Usuń TRWALE z SFTP…","Delete PERMANENTLY from SFTP…"):T("Do kosza…","Recycle…"),"delete"),(T("Nowy folder…","New folder…"),"new"),(T("Nowy plik…","New file…"),"new-file")};if(!Endpoint(panel).IsRemote){contextCommands.Add((T("Kopiuj ścieżkę","Copy path"),"copy-path"));contextCommands.Add((T("Pokaż w Eksploratorze","Show in Explorer"),"reveal"));}if(vm.Current.Split){contextCommands.Add((T("Kopiuj do drugiego panelu","Copy to other pane"),"other-copy"));contextCommands.Add((T("Przenieś do drugiego panelu","Move to other pane"),"other-move"));}foreach(var (label,cmd) in contextCommands){var item=new MenuItem{Header=label};item.Click+=(_,_)=>_ = ExecuteAsync(cmd,panel);context.Items.Add(item);}list.ContextMenu=context;AttachLongPressMenu(list,context);
  var table=new Grid{RowDefinitions=new RowDefinitions("Auto,*"),MinWidth=580};table.Children.Add(header);Grid.SetRow(list,1);table.Children.Add(list);var tableScroll=new ScrollViewer{Content=table,HorizontalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,VerticalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled};Grid.SetRow(tableScroll,4);wrap.Children.Add(tableScroll);
  Fill();var frame=new Border{Background=Brushes.Transparent,BorderThickness=new Thickness(0),Padding=new Thickness(0),Child=wrap};panelFrames[panel]=frame;AttachFileDragDrop(list,frame,panel);frame.AddHandler(PointerPressedEvent,(_,_)=>Activate(panel,index),RoutingStrategies.Tunnel,true);frame.GotFocus+=(_,_)=>Activate(panel,index);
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
  var sourceTab=vm.Current;var other=ReferenceEquals(sourceTab.Left,panel)?sourceTab.Right:sourceTab.Left;
  if(command is "delete" or "rename" or "other-copy" or "other-move" && selected.Length==0)return;
  if(command is "paste" or "other-copy" or "other-move"){await QueueCommandAsync(command,panel,other);return;}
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
  finally{operationCancellation=null;foreach(var tab in vm.Tabs){tab.Left.Loaded=false;tab.Right.Loaded=false;}if(!lifetime.IsCancellationRequested)Render();}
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
