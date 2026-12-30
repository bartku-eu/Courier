using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Input;
using Avalonia.VisualTree;
using Avalonia.Styling;
using Courier.Core;
namespace Courier;
public partial class MainWindow {
 readonly StateStore stateStore;
 ApplicationState appState=new();
 readonly SemaphoreSlim stateUpdates=new(1,1);
 bool stateInitialized;
 bool storageWritable;
 string? storageWarning;
 string locationsQuery="";
 async Task InitializeStateAsync(){
  try{var result=await Task.Run(()=>stateStore.LoadAsync(lifetime.Token));appState=result.State;storageWarning=result.Warning;storageWritable=true;}
  catch(Exception ex){if(lifetime.IsCancellationRequested)return;storageWarning=ex.Message;storageWritable=false;}
  stateInitialized=true;ApplyPreferences();ConfigureNewTab();Render();
  if(storageWarning!=null)await MessageAsync(storageWarning);
 }
 async Task<bool> UpdateStateAsync(Func<ApplicationState,ApplicationState> update,bool render=true){
  await stateUpdates.WaitAsync();
  try{
   if(!storageWritable)throw new IOException(T("Zapis danych jest zablokowany po błędzie odczytu. Pliki zachowano.","Saving is blocked after a read error. Existing files are preserved."));
   var next=update(appState);await Task.Run(()=>stateStore.SaveAsync(next));appState=next;
   // A recovered-backup warning remains available until a successful write.
   storageWarning=null;return true;
  }catch(Exception ex){storageWarning=ex.Message;return false;}
  finally{stateUpdates.Release();if(render&&!lifetime.IsCancellationRequested)Render();}
 }
 void ApplyPreferences(){
  english=appState.Preferences.Language=="en";splitDefault=appState.Preferences.DefaultSplit;
  Application.Current!.RequestedThemeVariant=appState.Preferences.Theme switch{ThemeChoice.Light=>ThemeVariant.Light,ThemeChoice.Dark=>ThemeVariant.Dark,_=>ThemeVariant.Default};
  dark=Application.Current.ActualThemeVariant!=ThemeVariant.Light;
  foreach(var tab in vm.AllTabs)if(tab.View=="Settings")tab.Title=T("Ustawienia","Settings");else if(tab.View=="Locations")tab.Title=T("Lokalizacje","Locations");
 }
 void ConfigureNewTab(TabState tab){tab.Panel.ShowHidden=appState.Preferences.ShowHidden;}
 void ConfigureNewTab(){foreach(var tab in vm.AllTabs)ConfigureNewTab(tab);}
 void OpenPage(string view){
  var tab=vm.AllTabs.FirstOrDefault(t=>t.View==view);
  if(tab==null){tab=vm.Add();tab.IsStart=false;tab.View=view;}else vm.Select(tab);
  tab.Title=view=="Settings"?T("Ustawienia","Settings"):T("Lokalizacje","Locations");Render();
 }
 async Task OpenSavedAsync(SavedLocation location){
  if(location.Kind==LocationKind.Sftp){await OpenSftpAsync(location);return;}
  await OpenLocalAsync(location.LocalPath);
 }
 async Task ToggleFavoriteAsync(SavedLocation location)=>await UpdateStateAsync(s=>s.Upsert(location with{Favorite=!location.Favorite}));
 async Task DuplicateLocationAsync(SavedLocation location)=>await UpdateStateAsync(s=>s.Upsert(location with{Id=Guid.NewGuid(),Name=(location.Name.Length>90?location.Name[..90]:location.Name)+T(" — kopia"," — copy")}));
 async Task DeleteLocationAsync(SavedLocation location){
  if(await ConfirmAsync(T("Usunąć zapisaną lokalizację?","Delete saved location?"),location.Name+Environment.NewLine+T("Pliki i foldery pozostają bez zmian. Zapamiętany sekret tej lokalizacji zostanie usunięty z magazynu Windows.","Files and folders are preserved. Any saved secret for this location will be removed from Windows Credential Manager."),T("Usuń wpis","Delete entry"))&&await UpdateStateAsync(s=>s.Remove(location.Id))&&location.Kind==LocationKind.Sftp&&vault.IsAvailable){try{await Task.Run(()=>vault.Delete(Courier.Infrastructure.CredentialVault.Target(location)));}catch{await MessageAsync(T("Wpis usunięto, ale systemowy magazyn odmówił usunięcia sekretu. Sprawdź Menedżer poświadczeń Windows.","The entry was removed, but the system vault refused to remove its secret. Check Windows Credential Manager."));}}
 }
 string LocationDetail(SavedLocation l)=>l.Kind==LocationKind.Local?l.LocalPath:$"{l.Username}@{l.Host}:{l.Port}{l.RemotePath} · SFTP "+T("(zapisany profil)","(saved profile)");
 Control LocationRow(SavedLocation location){
  var row=new Grid{ColumnDefinitions=new ColumnDefinitions("32,*,Auto"),ColumnSpacing=10};row.Children.Add(Glyph(location.Kind==LocationKind.Local?"folder":"server",23,Accent));
  var name=Text(location.Name,15);name.FontWeight=FontWeight.SemiBold;var detail=Text(LocationDetail(location),12,Muted);detail.TextTrimming=TextTrimming.CharacterEllipsis;
  var labels=new StackPanel{Spacing=4,Children={name,detail}};Grid.SetColumn(labels,1);row.Children.Add(labels);
  var actions=new StackPanel{Orientation=Orientation.Horizontal,Spacing=5};
  var favorite=Btn(location.Favorite?"★":"☆",()=>_ = ToggleFavoriteAsync(location));favorite.Foreground=location.Favorite?Brush.Parse("#F7C364"):Muted;ToolTip.SetTip(favorite,T("Ulubione","Favorite"));actions.Children.Add(favorite);
  actions.Children.Add(Btn(T("Otwórz","Open"),()=>_ = OpenSavedAsync(location)));
  var more=Btn("⋯",()=>{});var menu=new MenuFlyout();foreach(var (label,action) in new (string,Action)[]{(T("Edytuj","Edit"),()=>_ = EditLocationAsync(location)),(T("Duplikuj","Duplicate"),()=>_ = DuplicateLocationAsync(location)),(T("Usuń wpis…","Delete entry…"),()=>_ = DeleteLocationAsync(location))}){var item=new MenuItem{Header=label};item.Click+=(_,_)=>action();menu.Items.Add(item);}if(location.Kind==LocationKind.Sftp){var forget=new MenuItem{Header=T("Zapomnij zapamiętany sekret","Forget saved secret")};forget.Click+=(_,_)=>_ = ForgetSecretAsync(location);menu.Items.Add(forget);}more.Flyout=menu;actions.Children.Add(more);Grid.SetColumn(actions,2);row.Children.Add(actions);return Card(row,new Thickness(12));
 }
 Control Dashboard(){
  var content=new StackPanel{Spacing=16,Margin=new Thickness(24,16,24,20),MaxWidth=1060};
  var toolbar=new Grid{ColumnDefinitions=new ColumnDefinitions("Auto,*,Auto"),ColumnSpacing=8};
  var quick=new StackPanel{Orientation=Orientation.Horizontal,Spacing=4};
  Button Ghost(string icon,string label,Action action){
   var row=new StackPanel{Orientation=Orientation.Horizontal,Spacing=6,VerticalAlignment=VerticalAlignment.Center};
   row.Children.Add(Glyph(icon,15,IconInk));row.Children.Add(Text(label,12,Muted));
   var b=SubtleButton(row,action);b.Padding=new Thickness(8,0);b.Height=36;b.MinHeight=36;b.VerticalAlignment=VerticalAlignment.Center;return b;
  }
  quick.Children.Add(Ghost("folder",T("Folder lokalny","Local folder"),()=>_ = PickFolderAsync()));
  quick.Children.Add(Ghost("folder",T("Wszystkie lokalizacje","All locations"),()=>OpenPage("Locations")));
  quick.Children.Add(Ghost("home",T("Folder użytkownika","Home folder"),()=>_ = OpenLocalAsync(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile))));
  toolbar.Children.Add(quick);
  var search=new TextBox{Watermark=T("Szukaj zapisanych lokalizacji…","Search saved locations…"),CornerRadius=new CornerRadius(8),Background=Surface,BorderBrush=Line,MinHeight=36,VerticalContentAlignment=VerticalAlignment.Center,Margin=new Thickness(8,0)};
  Grid.SetColumn(search,1);toolbar.Children.Add(search);
  var addContent=new StackPanel{Orientation=Orientation.Horizontal,Spacing=6,VerticalAlignment=VerticalAlignment.Center};
  addContent.Children.Add(Glyph("plus",16,Accent));
  var addLabel=Text(T("Nowa lokalizacja","New location"),12,Accent);addContent.Children.Add(addLabel);
  var add=SubtleButton(addContent,()=>_ = EditLocationAsync());
  add.Padding=new Thickness(10,0);add.Height=36;add.MinHeight=36;add.VerticalAlignment=VerticalAlignment.Center;
  Avalonia.Automation.AutomationProperties.SetName(add,T("Nowa lokalizacja","New location"));ToolTip.SetTip(add,T("Nowa lokalizacja","New location"));
  Grid.SetColumn(add,2);toolbar.Children.Add(add);
  toolbar.SizeChanged+=(_,_)=>addLabel.IsVisible=toolbar.Bounds.Width>=700;
  content.Children.Add(toolbar);
  var favGrid=new ResponsiveGrid{MinColumnWidth=270,MaxColumnWidth=340,ColumnSpacing=20,RowSpacing=8,MaxColumns=3};
  var recentList=new StackPanel{Spacing=0};
  var favTitle=Text(T("★ Ulubione","★ Favorites"),15);favTitle.FontWeight=FontWeight.SemiBold;favTitle.Margin=new Thickness(2,2,0,0);
  var recentTitle=Text(T("◷ Ostatnio otwierane","◷ Recently opened"),15);recentTitle.FontWeight=FontWeight.SemiBold;recentTitle.Margin=new Thickness(2,2,0,0);
  content.Children.Add(new StackPanel{Spacing=6,Children={favTitle,favGrid}});
  content.Children.Add(new StackPanel{Spacing=6,Children={recentTitle,recentList}});
  void Fill(){
   favGrid.Children.Clear();recentList.Children.Clear();
   var q=search.Text??"";
   var favorites=appState.Locations.Where(l=>(q.Length>0||l.Favorite)&&(l.Name+" "+LocationDetail(l)).Contains(q,StringComparison.OrdinalIgnoreCase)).ToList();
   foreach(var location in favorites)favGrid.Children.Add(FavoriteTile(location));
   if(favorites.Count==0){var empty=Text(T("Brak lokalizacji. Dodaj pierwszą przyciskiem +.","No locations. Add your first with +."),13,Muted);empty.Margin=new Thickness(2,4,0,6);favGrid.Children.Add(empty);}
   var recent=appState.Recent.Where(r=>r.Path.Contains(q,StringComparison.OrdinalIgnoreCase)).Take(8).ToList();
   foreach(var entry in recent)recentList.Children.Add(RecentRow(entry));
   if(recent.Count==0){var empty=Text(T("Otwierane foldery pojawią się tutaj.","Opened folders will appear here."),13,Muted);empty.Margin=new Thickness(2,4,0,6);recentList.Children.Add(empty);}
  }
  search.TextChanged+=(_,_)=>Fill();Fill();
  return new ScrollViewer{Content=content};
 }
 Control FavoriteTile(SavedLocation location){
  var badge=new Border{Width=38,Height=38,CornerRadius=new CornerRadius(10),Background=TileBadge,VerticalAlignment=VerticalAlignment.Top,Child=Glyph(location.Kind==LocationKind.Sftp?"server":"folder",20,Accent)};
  var name=Text(location.Name,14);name.FontWeight=FontWeight.SemiBold;name.TextTrimming=TextTrimming.CharacterEllipsis;
  var sub=Text(LocationDetail(location),11,Muted);sub.TextWrapping=TextWrapping.Wrap;sub.MaxLines=2;sub.TextTrimming=TextTrimming.CharacterEllipsis;
  var textStack=new StackPanel{Spacing=3,Children={name,sub}};
  var main=new Grid{ColumnDefinitions=new ColumnDefinitions("Auto,*,26"),ColumnSpacing=10};
  main.Children.Add(badge);Grid.SetColumn(textStack,1);main.Children.Add(textStack);
  var menu=new MenuFlyout();
  foreach(var (label,action) in new (string Label,Action Action)[]{(T("Edytuj","Edit"),()=>_ = EditLocationAsync(location)),(T("Duplikuj","Duplicate"),()=>_ = DuplicateLocationAsync(location)),(T("Usuń wpis…","Delete entry…"),()=>_ = DeleteLocationAsync(location))}){
   var item=new MenuItem{Header=label};item.Click+=(_,_)=>action();menu.Items.Add(item);
  }
  var more=ChromeButton("more",T("Opcje","Options"),()=>{},26,Muted,15);more.Flyout=menu;more.IsVisible=false;more.HorizontalAlignment=HorizontalAlignment.Right;more.VerticalAlignment=VerticalAlignment.Top;Grid.SetColumn(more,2);main.Children.Add(more);
  var tile=new Border{Background=Brushes.Transparent,CornerRadius=new CornerRadius(8),Padding=new Thickness(8,10,4,12),BorderBrush=Line,BorderThickness=new Thickness(0,0,0,1),Child=main,Cursor=new Cursor(StandardCursorType.Hand)};
  tile.PointerEntered+=(_,_)=>{tile.Background=SoftHover;more.IsVisible=true;};
  tile.PointerExited+=(_,_)=>{tile.Background=Brushes.Transparent;more.IsVisible=false;};
  tile.PointerReleased+=(_,e)=>{if(e.InitialPressMouseButton!=MouseButton.Left)return;if(e.Source is Visual v&&v.GetSelfAndVisualAncestors().OfType<Button>().Any())return;_ = OpenSavedAsync(location);};
  return tile;
 }
 Control RecentRow(RecentLocation entry){
  var grid=new Grid{ColumnDefinitions=new ColumnDefinitions("Auto,*,Auto"),ColumnSpacing=10};
  grid.Children.Add(Glyph("folder",16,IconInk));
  var path=Text(entry.Path,13);path.TextTrimming=TextTrimming.CharacterEllipsis;Grid.SetColumn(path,1);grid.Children.Add(path);
  var time=Text(entry.OpenedUtc.ToLocalTime().ToString("dd.MM HH:mm"),12,Muted);Grid.SetColumn(time,2);grid.Children.Add(time);
  var row=new Border{Background=Brushes.Transparent,CornerRadius=new CornerRadius(6),Padding=new Thickness(8,0),Height=42,Child=grid,Cursor=new Cursor(StandardCursorType.Hand),BorderBrush=Line,BorderThickness=new Thickness(0,0,0,1)};
  row.PointerEntered+=(_,_)=>row.Background=SoftHover;
  row.PointerExited+=(_,_)=>row.Background=Brushes.Transparent;
  row.PointerReleased+=(_,e)=>{if(e.InitialPressMouseButton==MouseButton.Left)_ = OpenLocalAsync(entry.Path);};
  return row;
 }
 Control LocationsPage(){
  var page=new Grid{RowDefinitions=new RowDefinitions("Auto,Auto,*")};var heading=new Grid{ColumnDefinitions=new ColumnDefinitions("*,Auto"),Margin=new Thickness(0,0,0,15)};heading.Children.Add(Text(T("Zapisane lokalizacje","Saved locations"),26));var add=Btn(T("+ Nowa lokalizacja","+ New location"),()=>_ = EditLocationAsync(),true);Grid.SetColumn(add,1);heading.Children.Add(add);page.Children.Add(heading);
  var search=new TextBox{Text=locationsQuery,Watermark=T("Szukaj po nazwie, ścieżce lub hoście…","Search name, path or host…"),CornerRadius=new CornerRadius(9),Background=Surface,Margin=new Thickness(0,0,0,12)};Grid.SetRow(search,1);page.Children.Add(search);var rows=new StackPanel{Spacing=9};void Fill(){rows.Children.Clear();foreach(var l in appState.Locations.Where(l=>(l.Name+" "+LocationDetail(l)).Contains(locationsQuery,StringComparison.OrdinalIgnoreCase)).OrderByDescending(l=>l.Favorite).ThenBy(l=>l.Name))rows.Children.Add(LocationRow(l));if(rows.Children.Count==0)rows.Children.Add(Text(T("Brak pasujących lokalizacji.","No matching locations."),14,Muted));}search.TextChanged+=(_,_)=>{locationsQuery=search.Text??"";Fill();};Fill();var scroll=new ScrollViewer{Content=rows};Grid.SetRow(scroll,2);page.Children.Add(scroll);return page;
 }
 async Task EditLocationAsync(SavedLocation? original=null){
  var title=original==null?T("Nowa lokalizacja","New location"):T("Edytuj lokalizację","Edit location");
  var form=new StackPanel{Spacing=10,Margin=new Thickness(22)};var w=new Window{Title=title,Width=540,Height=730,MinWidth=400,MinHeight=440,Background=Surface,Foreground=Ink,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  TextBox Field(string value,string watermark)=>new(){Text=value,Watermark=watermark,CornerRadius=new CornerRadius(8),MinHeight=34};
  form.Children.Add(Text(title,24));var kind=new ComboBox{CornerRadius=new CornerRadius(8),ItemsSource=new[]{T("Folder lokalny","Local folder"),"Serwer SFTP"},SelectedIndex=original?.Kind==LocationKind.Sftp?1:0,HorizontalAlignment=HorizontalAlignment.Stretch};form.Children.Add(kind);
  form.Children.Add(Text(T("Nazwa","Name"),12,Muted));var name=Field(original?.Name??"",T("np. Projekty","e.g. Projects"));form.Children.Add(name);
  var local=Field(original?.LocalPath??"",T("Pełna ścieżka folderu","Absolute folder path"));var localGroup=Stack(Text(T("Folder lokalny","Local folder"),12,Muted),local);
  var pick=Btn(T("Wybierz folder…","Choose folder…"),async()=>{try{var picked=await w.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions{AllowMultiple=false,Title=T("Wybierz folder","Choose folder")});var path=picked.FirstOrDefault()?.TryGetLocalPath();if(path!=null)local.Text=path;}catch(Exception ex){await MessageAsync(ex.Message);}});localGroup.Children.Add(pick);form.Children.Add(localGroup);
  var host=Field(original?.Host??"",T("Host / adres IP","Host / IP address"));var port=Field((original?.Port??22).ToString(),"22");var user=Field(original?.Username??"",T("Użytkownik","Username"));var remote=Field(original?.RemotePath??"",T("Folder początkowy: /home/user (opcjonalnie)","Starting folder: /home/user (optional)"));
  var auth=new ComboBox{CornerRadius=new CornerRadius(8),ItemsSource=new[]{T("Hasło przy połączeniu","Password at connection time"),T("Klucz prywatny","Private key")},SelectedIndex=original?.Authentication==AuthenticationKind.PrivateKey?1:0,HorizontalAlignment=HorizontalAlignment.Stretch};
  var key=Field(original?.PrivateKeyPath??"",T("Pełna ścieżka klucza prywatnego","Absolute private key path"));key.IsVisible=auth.SelectedIndex==1;auth.SelectionChanged+=(_,_)=>key.IsVisible=auth.SelectedIndex==1;
  var server=Stack(Text("Host / IP",12,Muted),host,Text("Port",12,Muted),port,Text(T("Użytkownik","Username"),12,Muted),user,auth,key,remote);var note=Text(T("Sekret podasz przy połączeniu. Opcjonalny zapis tylko w magazynie systemowym; nigdy w tym profilu.","Enter the secret at connection time. Optional storage uses the system vault, never this profile."),12,Muted);note.TextWrapping=TextWrapping.Wrap;server.Children.Add(note);form.Children.Add(server);
  void Toggle(){localGroup.IsVisible=kind.SelectedIndex==0;server.IsVisible=kind.SelectedIndex==1;}Toggle();kind.SelectionChanged+=(_,_)=>Toggle();
  var favorite=new CheckBox{Content=T("Dodaj do ulubionych","Add to favorites"),IsChecked=original?.Favorite??true};form.Children.Add(favorite);var error=Text("",12,Brushes.Orange);error.TextWrapping=TextWrapping.Wrap;form.Children.Add(error);
  var save=Btn(T("Zapisz","Save"),()=>{},true);save.Click+=async(_,_)=>{
   save.IsEnabled=false;
   try{
    var number=22;if(kind.SelectedIndex==1&&!int.TryParse(port.Text,out number))throw new InvalidDataException(T("Port musi być liczbą 1–65535.","Port must be a number between 1 and 65535."));
    var l=new SavedLocation{Id=original?.Id??Guid.NewGuid(),Name=name.Text?.Trim()??"",Kind=kind.SelectedIndex==0?LocationKind.Local:LocationKind.Sftp,Favorite=favorite.IsChecked==true,LocalPath=kind.SelectedIndex==0?local.Text?.Trim()??"":"",Host=kind.SelectedIndex==1?host.Text?.Trim()??"":"",Port=number,Username=kind.SelectedIndex==1?user.Text?.Trim()??"":"",Authentication=auth.SelectedIndex==1?AuthenticationKind.PrivateKey:AuthenticationKind.Password,PrivateKeyPath=kind.SelectedIndex==1&&auth.SelectedIndex==1?key.Text?.Trim()??"":"",RemotePath=kind.SelectedIndex==1?remote.Text?.Trim()??"":""};
    l.Validate();if(l.Kind==LocationKind.Local){await files.ListAsync(l.LocalPath,lifetime.Token);l=l with{LocalPath=LocalFileProvider.Normalize(l.LocalPath)};}
    if(await UpdateStateAsync(s=>s.Upsert(l))){w.Close();}else error.Text=storageWarning;
   }catch(Exception ex){error.Text=ex.Message;}finally{save.IsEnabled=true;}
  };
  var actions=new StackPanel{Orientation=Orientation.Horizontal,Spacing=10,HorizontalAlignment=HorizontalAlignment.Right};actions.Children.Add(Btn(T("Anuluj","Cancel"),w.Close));actions.Children.Add(save);form.Children.Add(actions);ApplyDialogChrome(w,new ScrollViewer{Content=form});await w.ShowDialog(this);
 }
}
