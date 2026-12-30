using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Courier.Core;
using Courier.Infrastructure;
namespace Courier;
public partial class MainWindow {
 readonly CredentialVault vault=new();
 KnownHostsStore? hostStore;
 IFileEndpoint Endpoint(PanelState panel)=>panel.Endpoint??(IFileEndpoint)files;
 string ConnectionLabel(PanelState panel)=>panel.RemoteLocation==null?"":$" · {panel.RemoteLocation.Name} · SFTP · "+(panel.Endpoint is SftpFileProvider{IsConnected:true}?T("połączono","connected"):T("rozłączono — odśwież, aby połączyć","disconnected — refresh to reconnect"));
 void DisposePanel(PanelState panel){if(clipboard?.Endpoint==panel.Endpoint)clipboard=null;ReleaseSession(panel.Endpoint);panel.Endpoint=null;}
 void CloseTab(TabState tab){
  if(operationCancellation!=null){operationCancellation.Cancel();return;}
  var group=vm.GroupOf(tab);if(group==null)return;
  var singleTab=!vm.Split&&ReferenceEquals(group,vm.Left)&&vm.Left.Tabs.Count==1;
  if(singleTab&&tab.IsStart){Close();return;}
  var wasOnlyLocation=singleTab&&!tab.IsStart;
  DisposePanel(tab.Panel);vm.Close(tab);
  if(wasOnlyLocation)ConfigureNewTab(vm.Current);
  Render();
 }
 void UseLocal(PanelState panel){if(panel.RemoteLocation==null)return;DisposePanel(panel);panel.RemoteLocation=null;panel.Location=T("Lokalny","Local");panel.Path=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);panel.Back.Clear();panel.Forward.Clear();panel.Entries=Array.Empty<FileEntry>();panel.Selected.Clear();panel.Loaded=false;panel.Error=null;panel.LoadVersion++;}
 async Task OpenSavedInPanelAsync(SavedLocation location,PanelState panel){if(location.Kind==LocationKind.Sftp)await OpenSftpAsync(location,panel);else{UseLocal(panel);await BrowseAsync(panel,location.LocalPath);}}
 void AttachLocationMenu(Button button,PanelState panel){
  var menu=new MenuFlyout();
  if(panel.RemoteLocation is {} remote){
   var reconnect=new MenuItem{Header=T("Połącz ponownie","Reconnect"),Icon=Glyph("refresh",18,Accent)};reconnect.Click+=(_,_)=>_ = OpenSftpAsync(remote,panel);menu.Items.Add(reconnect);
   var disconnect=new MenuItem{Header=T("Rozłącz SFTP","Disconnect SFTP"),Icon=Glyph("close",18,Accent)};disconnect.Click+=(_,_)=>{if(operationCancellation!=null||transfers.Uses(Endpoint(panel)))return;if(clipboard?.Endpoint==panel.Endpoint)clipboard=null;if(panel.Endpoint is IDisposable session)session.Dispose();panel.Error=T("SFTP rozłączono. Odśwież lub wybierz Połącz ponownie.","SFTP disconnected. Refresh or choose Reconnect.");Render();};menu.Items.Add(disconnect);
   menu.Items.Add(new Separator());
  }
  var local=new MenuItem{Header=T("Otwórz folder lokalny…","Open local folder…"),Icon=Glyph("folder",18,Accent)};local.Click+=(_,_)=>_ = PickFolderAsync(panel);menu.Items.Add(local);
  foreach(var location in appState.Locations){
   var current=location.Kind==LocationKind.Sftp?panel.RemoteLocation?.Id==location.Id:panel.RemoteLocation==null&&string.Equals(LocalFileProvider.Normalize(location.LocalPath),panel.Path,LocalFileProvider.Comparison);
   var item=new MenuItem{Header=location.Name+(location.Kind==LocationKind.Sftp?" · SFTP":"")+(current?"  ✓":""),Icon=Glyph(location.Kind==LocationKind.Sftp?"server":"folder",18,Accent)};item.Click+=(_,_)=>_ = OpenSavedInPanelAsync(location,panel);menu.Items.Add(item);
  }
  menu.Items.Add(new Separator());
  var add=new MenuItem{Header=T("Dodaj nową lokalizację…","Add new location…"),Icon=Glyph("plus",18,Accent)};add.Click+=(_,_)=>_ = EditLocationAsync();menu.Items.Add(add);
  var manage=new MenuItem{Header=T("Zarządzaj lokalizacjami…","Manage locations…"),Icon=Glyph("settings",18,Accent)};manage.Click+=(_,_)=>OpenPage("Locations");menu.Items.Add(manage);
  button.Flyout=menu;
 }
 async Task RefreshPanelAsync(PanelState panel){if(panel.Endpoint is SftpFileProvider{IsConnected:false}&&panel.RemoteLocation!=null)await OpenSftpAsync(panel.RemoteLocation,panel);else await BrowseAsync(panel,panel.Path);}
 Task<bool> ConfirmHostAsync(HostKeyRequest key,CancellationToken ct)=>Dispatcher.UIThread.InvokeAsync(()=>ShowHostDecisionAsync(key,ct)).WaitAsync(ct);
 async Task<bool> ShowHostDecisionAsync(HostKeyRequest key,CancellationToken ct){
  ct.ThrowIfCancellationRequested();var text=Text($"{key.Host}:{key.Port}\n{key.Algorithm}\n{key.Fingerprint}\n\n"+T("Porównaj fingerprint z administratorem serwera. Zaufanie zostanie zapisane dla tego hosta i portu.","Compare this fingerprint with your server administrator. Trust will be saved for this host and port."),13);text.TextWrapping=TextWrapping.Wrap;
  var content=Stack(Text(T("Pierwsze połączenie — klucz hosta","First connection — host key"),20),text);var dialog=Dialog(T("Weryfikacja klucza hosta","Verify host key"),content);dialog.Height=450;
  content.Children.Add(Btn(T("Anuluj połączenie","Cancel connection"),()=>dialog.Close(false)));content.Children.Add(Btn(T("Zaufaj temu kluczowi","Trust this key"),()=>dialog.Close(true),true));
  using var registration=ct.Register(()=>Dispatcher.UIThread.Post(()=>dialog.Close(false)));return await dialog.ShowDialog<bool>(this);
 }
 async Task<(string Secret,bool Remember)?> GetSecretAsync(SavedLocation location){
  string? saved=null;string? warning=null;
  if(vault.IsAvailable)try{saved=await Task.Run(()=>vault.Read(CredentialVault.Target(location)));}catch{warning=T("Magazyn systemowy jest niedostępny. Podaj sekret na to połączenie.","System vault unavailable. Enter the secret for this connection.");}
  if(saved!=null)return(saved,false);
  var field=new TextBox{PasswordChar='●',Watermark=location.Authentication==AuthenticationKind.Password?T("Hasło","Password"):T("Passphrase klucza (opcjonalnie)","Key passphrase (optional)"),CornerRadius=new CornerRadius(8)};
  var note=Text(warning??(vault.IsAvailable?T("Sekret domyślnie jest używany tylko na czas sesji.","By default the secret is used only for this session."):T("Bezpieczny magazyn jest niedostępny. Sekret nie zostanie zapisany.","Secure storage is unavailable. The secret will not be saved.")),12,Muted);note.TextWrapping=TextWrapping.Wrap;
  var remember=new CheckBox{Content=T("Zapamiętaj w magazynie poświadczeń Windows","Remember in Windows Credential Manager"),IsVisible=vault.IsAvailable,IsEnabled=warning==null,IsChecked=false};
  var content=Stack(Text(location.Name,20),Text($"{location.Username}@{location.Host}:{location.Port}",13,Muted),field,remember,note);
  var w=Dialog(T("Logowanie SFTP","SFTP authentication"),content);w.Height=470;
  content.Children.Add(Btn(T("Połącz","Connect"),()=>w.Close((field.Text??"",remember.IsChecked==true)),true));content.Children.Add(Btn(T("Anuluj","Cancel"),()=>w.Close(null)));
  w.Opened+=(_,_)=>field.Focus();try{return await w.ShowDialog<(string Secret,bool Remember)?>(this);}finally{field.Text="";}
 }
 async Task OpenSftpAsync(SavedLocation location,PanelState? panel=null){
  if(operationCancellation!=null)return;
  var targetGroup=panel!=null?vm.GroupOf(panel):vm.ActiveGroup;var targetTab=panel!=null?vm.TabOf(panel):targetGroup?.Current;
  if(targetGroup==null||targetTab==null)return;
  var destination=panel??targetTab.Panel;if(transfers.Uses(Endpoint(destination)))return;
  // Capture the target tab before awaiting any dialogs; never attach a session to a different tab.
  using var cancellation=CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);operationCancellation=cancellation;operationStatus=T("Łączenie SFTP…","Connecting SFTP…");SftpFileProvider? session=null;
  try{
   var credentials=await GetSecretAsync(location);if(credentials==null)return;cancellation.Token.ThrowIfCancellationRequested();Render();
   hostStore??=new KnownHostsStore(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(stateStore.FilePath)!,"known-hosts.json"));
   session=await SftpFileProvider.ConnectAsync(location,credentials.Value.Secret,hostStore,ConfirmHostAsync,cancellation.Token);
   var initial=string.IsNullOrWhiteSpace(location.RemotePath)?session.WorkingDirectory:location.RemotePath;
   var entries=await session.ListAsync(initial,cancellation.Token);
   if(!vm.AllTabs.Contains(targetTab)||lifetime.IsCancellationRequested)return;
   DisposePanel(destination);destination.Endpoint=session;destination.RemoteLocation=location;destination.Location=location.Name;destination.Path=RemotePath.Normalize(initial);destination.Back.Clear();destination.Forward.Clear();destination.Entries=entries;destination.Selected.Clear();destination.Filter="";destination.Error=null;destination.Loaded=true;destination.LoadVersion++;session=null;
   if(panel==null){targetTab.View="Files";targetTab.IsStart=false;EnsureDefaultSplitFor(targetTab);ConfigureNewTab(targetTab);}
   targetTab.Title=location.Name;
   if(credentials.Value.Remember)try{await Task.Run(()=>vault.Save(CredentialVault.Target(location),location.Username,credentials.Value.Secret));}catch{await MessageAsync(T("Połączono, ale magazyn systemowy odmówił zapisu sekretu. Sekret nie został zapisany w pliku.","Connected, but the system vault refused to save the secret. No file fallback was used."));}
  }catch(OperationCanceledException){if(!lifetime.IsCancellationRequested)await MessageAsync(T("Połączenie anulowane.","Connection cancelled."));}
  catch(Exception ex){cancellation.Cancel();if(!lifetime.IsCancellationRequested)await MessageAsync(T("Nie udało się połączyć SFTP: ","SFTP connection failed: ")+ex.Message);}
  finally{session?.Dispose();operationCancellation=null;if(!lifetime.IsCancellationRequested)Render();}
 }
 async Task ForgetSecretAsync(SavedLocation location){try{if(vault.IsAvailable)await Task.Run(()=>vault.Delete(CredentialVault.Target(location)));await MessageAsync(T("Zapamiętany sekret usunięto. Przy następnym połączeniu podaj go ponownie.","Remembered secret removed. Enter it again at the next connection."));}catch{await MessageAsync(T("Nie można zmienić systemowego magazynu poświadczeń.","Cannot update the system credential vault."));}}
}
