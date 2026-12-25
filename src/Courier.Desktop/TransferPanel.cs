using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Courier.Core;
using Avalonia.Platform.Storage;
using System.Text;
namespace Courier;
public partial class MainWindow {
 TransferQueue transfers=null!;
 readonly DispatcherTimer transferTimer=new(){Interval=TimeSpan.FromMilliseconds(200)};
 readonly HashSet<IFileEndpoint> retainedSessions=new();
 ContentControl transferHost=new();
 bool transferExpanded=true,wasTransferring,closeAfterTransfers;
 string terminalSignature="";
 readonly Dictionary<Guid,(TextBlock State,ProgressBar Progress,TextBlock Detail,Button Retry,Button Cancel)> transferRows=new();
 ConflictChoice? conflictBatchChoice;
 void InitializeTransfers(){
  transfers=new TransferQueue((conflict,ct)=>Dispatcher.UIThread.InvokeAsync(()=>ResolveTransferConflictAsync(conflict,ct)));
  transferTimer.Tick+=(_,_)=>UpdateTransfers();transferTimer.Start();
 }
 async Task<ConflictChoice> ResolveTransferConflictAsync(TransferConflict conflict,CancellationToken ct){
  while(operationCancellation!=null){await Task.Delay(100,ct);}
  ct.ThrowIfCancellationRequested();
  if(conflictBatchChoice is {} remembered)return remembered;
  return appState.Preferences.NameConflicts switch{
   ConflictPolicy.Skip=>ConflictChoice.Skip,ConflictPolicy.Rename=>ConflictChoice.Rename,
   ConflictPolicy.Overwrite when !conflict.IsDirectory=>ConflictChoice.Overwrite,
   _=>await ChooseConflictAsync(conflict.Target,conflict.IsDirectory,ct,true)
  };
 }
 void ReleaseSession(IFileEndpoint? endpoint){
  if(endpoint is not IDisposable disposable)return;
  if(transfers.Uses(endpoint)||ReferenceEquals(dragEndpoint,endpoint)){retainedSessions.Add(endpoint);return;}
  disposable.Dispose();
 }
 void SweepSessions(){
  foreach(var endpoint in retainedSessions.ToArray())if(!transfers.Uses(endpoint)&&!ReferenceEquals(dragEndpoint,endpoint)){
   ((IDisposable)endpoint).Dispose();retainedSessions.Remove(endpoint);
  }
 }
 void UpdateTransfers(){
  if(lifetime.IsCancellationRequested)return;
  SweepSessions();var snapshots=transfers.Snapshot();var busy=transfers.IsBusy;
  if(wasTransferring&&!busy&&!draggingFiles&&operationCancellation==null){
   conflictBatchChoice=null;
   foreach(var tab in vm.Tabs){tab.Left.Loaded=false;tab.Right.Loaded=false;}
   wasTransferring=false;Render();
   if(closeAfterTransfers){closeAfterTransfers=false;if(!snapshots.Any(s=>s.State==TransferState.Failed)){Close();return;}}
  }
  wasTransferring|=busy;
  var signature=string.Join(';',snapshots.Select(s=>$"{s.Id}:{s.State}"))+$":{transferExpanded}:{operationCancellation!=null}";
  if(signature!=terminalSignature){terminalSignature=signature;BuildTransferHost(snapshots);}
  foreach(var s in snapshots)if(transferRows.TryGetValue(s.Id,out var row)){
   row.State.Text=TransferStatus(s);row.Progress.IsIndeterminate=s.State==TransferState.Running&&s.Total==0;
   row.Progress.Maximum=Math.Max(1,s.Total);row.Progress.Value=s.State==TransferState.Completed?Math.Max(1,s.Total):s.Bytes;
   row.Progress.Foreground=s.State==TransferState.Failed?Brushes.OrangeRed:s.State==TransferState.Completed?Brushes.MediumSeaGreen:Accent;
   row.Detail.Text=s.Error??(SizeLabel(s.Bytes)+" / "+SizeLabel(s.Total)+(s.State==TransferState.Running?" · "+SizeLabel((long)s.BytesPerSecond)+"/s":""));
   row.Retry.IsVisible=s.State==TransferState.Failed;
   row.Cancel.IsVisible=s.State is TransferState.Queued or TransferState.Running or TransferState.AwaitingConflict;
  }
 }
 string TransferStatus(TransferSnapshot s)=>s.State switch{
  TransferState.Queued=>T("Oczekuje","Queued"),TransferState.AwaitingConflict=>T("Konflikt nazwy","Name conflict"),
  TransferState.Completed=>T("Ukończono","Completed"),TransferState.Skipped=>T("Pominięto","Skipped"),
  TransferState.Cancelled=>T("Anulowano — ukończone kopie pozostają w celu","Cancelled — completed copies remain at destination"),
  TransferState.Failed=>T("Błąd","Failed"),
  _=>s.Phase switch{TransferPhase.Preparing=>T("Sprawdzanie plików…","Checking files…"),TransferPhase.Committing=>T("Zatwierdzanie…","Committing…"),TransferPhase.RemovingSource=>T("Usuwanie źródła…","Removing source…"),_=>T("Kopiowanie…","Copying…")}
 };
 void MountTransferHost(){transferHost=new ContentControl();Grid.SetRow(transferHost,2);layout.Children.Add(transferHost);terminalSignature="";UpdateTransfers();}
 void BuildTransferHost(IReadOnlyList<TransferSnapshot> snapshots){
  transferRows.Clear();var outer=new StackPanel{Spacing=4};
  if(operationCancellation!=null)outer.Children.Add(OperationPanel());
  if(snapshots.Count>0){
   var header=new Grid{ColumnDefinitions=new ColumnDefinitions("*,Auto,Auto,Auto,Auto"),Margin=new Thickness(20,2)};
   header.Children.Add(Btn((transferExpanded?"⌄ ":"⌃ ")+T("Transfery","Transfers")+$" ({snapshots.Count(s=>s.State is TransferState.Queued or TransferState.Running or TransferState.AwaitingConflict)} / {snapshots.Count})",()=>{transferExpanded=!transferExpanded;terminalSignature="";UpdateTransfers();}));
   var cancel=Btn(T("Anuluj wszystkie","Cancel all"),transfers.CancelAll);cancel.IsEnabled=transfers.IsBusy;Grid.SetColumn(cancel,1);header.Children.Add(cancel);
   var retryAll=Btn(T("Ponów nieudane","Retry failed"),()=>transfers.RetryFailed());retryAll.IsEnabled=snapshots.Any(s=>s.State==TransferState.Failed);Grid.SetColumn(retryAll,2);header.Children.Add(retryAll);
   var export=Btn(T("Eksportuj CSV","Export CSV"),()=>_=ExportTransfersAsync());Grid.SetColumn(export,3);header.Children.Add(export);
   var clear=Btn(T("Wyczyść zakończone","Clear finished"),transfers.ClearFinished);Grid.SetColumn(clear,4);header.Children.Add(clear);outer.Children.Add(header);
   if(transferExpanded){
    var rows=new StackPanel{Spacing=6,Margin=new Thickness(20,2,20,8)};
    // Keep the visual tree bounded even for thousands of queued items.
    var visible=snapshots.Where(s=>s.State is TransferState.Running or TransferState.AwaitingConflict)
     .Concat(snapshots.Where(s=>s.State==TransferState.Queued).Take(30))
     .Concat(snapshots.Where(s=>s.State is TransferState.Completed or TransferState.Skipped or TransferState.Cancelled or TransferState.Failed).TakeLast(30));
    foreach(var s in visible){
     var content=new Grid{ColumnDefinitions=new ColumnDefinitions("*,Auto")};
     var name=Text(s.Request.Source.NameOf(s.Request.Path),13);name.TextTrimming=TextTrimming.CharacterEllipsis;
     var route=Text(EndpointDescription(s.Request.Source)+": "+s.Request.Path+" → "+EndpointDescription(s.Request.Destination)+": "+s.Request.Folder,11,Muted);route.TextTrimming=TextTrimming.CharacterEllipsis;ToolTip.SetTip(route,route.Text);
     var status=Text("",12);var detail=Text("",11,Muted);detail.TextWrapping=TextWrapping.Wrap;
     var progress=new ProgressBar{Height=5,Minimum=0,Maximum=1,Margin=new Thickness(0,3)};
     Avalonia.Automation.AutomationProperties.SetName(progress,T("Postęp: ","Progress: ")+s.Request.Source.NameOf(s.Request.Path));
     var stack=new StackPanel{Spacing=2};foreach(var c in new Control[]{name,route,status,progress,detail})stack.Children.Add(c);
     content.Children.Add(stack);
     var actions=new StackPanel{Orientation=Orientation.Horizontal,Spacing=6,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(10,0,0,0)};
     var retryItem=Btn(T("Ponów","Retry"),()=>transfers.Retry(s.Id));retryItem.IsVisible=false;actions.Children.Add(retryItem);
     var cancelItem=Btn(T("Anuluj","Cancel"),()=>transfers.Cancel(s.Id));actions.Children.Add(cancelItem);
     Grid.SetColumn(actions,1);content.Children.Add(actions);
     rows.Children.Add(Card(content,new Thickness(12,8)));transferRows[s.Id]=(status,progress,detail,retryItem,cancelItem);
    }
    if(snapshots.Count>61)rows.Children.Add(Text(T("Widoczny bieżący transfer, 30 oczekujących i 30 ostatnich zakończonych.","Showing the current transfer, 30 queued and 30 most recent finished items."),11,Muted));
    outer.Children.Add(new ScrollViewer{Content=rows,MaxHeight=Math.Max(80,Math.Min(235,Bounds.Height*.3))});
   }
  }
  transferHost.Content=new Border{Background=Brush.Parse(dark?"#101824":"#F5F9FF"),BorderBrush=Line,BorderThickness=new Thickness(0,snapshots.Count>0?1:0,0,0),Child=outer};
 }
 async Task ExportTransfersAsync(){
  try{
   var file=await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions{Title=T("Eksport historii transferów","Export transfer history"),SuggestedFileName="courier-transfers.csv",FileTypeChoices=new[]{new FilePickerFileType("CSV"){Patterns=new[]{"*.csv"}}}});
   if(file==null)return;await using var stream=await file.OpenWriteAsync();await using var writer=new StreamWriter(stream,new UTF8Encoding(true));
   await writer.WriteLineAsync("id;state;phase;source;path;destination;folder;move;bytes;total;error");
   static string Q(string? value)=>"\""+(value??"").Replace("\"","\"\"")+"\"";
   foreach(var t in transfers.Snapshot())await writer.WriteLineAsync(string.Join(';',t.Id,t.State,t.Phase,Q(EndpointDescription(t.Request.Source)),Q(t.Request.Path),Q(EndpointDescription(t.Request.Destination)),Q(t.Request.Folder),t.Request.Move,t.Bytes,t.Total,Q(t.Error)));
  }catch(Exception ex){await MessageAsync(ex.Message);}
 }
 async Task QueueCommandAsync(string command,PanelState panel,PanelState other){
  var source=Endpoint(panel);var paths=panel.Selected.ToArray();var target=Endpoint(other);var folder=other.Path;var move=command=="other-move";
  if(command=="paste"){if(clipboard is not {} clip)return;source=clip.Endpoint;paths=clip.Paths;move=clip.Move;target=Endpoint(panel);folder=panel.Path;}
  else if(!vm.Current.Split)return;
  if(paths.Length==0)return;
  if(move&&!await ConfirmAsync(T("Przenieść elementy?","Move items?"),(source.IsRemote?T("SFTP nie ma kosza. Przeniesienia nie można cofnąć.\n","SFTP has no Recycle Bin. This move cannot be undone.\n"):"")+string.Join(Environment.NewLine,paths)+"\n→ "+EndpointDescription(target)+": "+folder,T("Przenieś","Move")))return;
  try{transfers.Enqueue(paths.Select(path=>new TransferRequest(source,path,target,folder,move)));if(command=="paste"&&move)clipboard=null;wasTransferring=true;transferExpanded=true;UpdateTransfers();}
  catch(Exception ex){await MessageAsync(ex.Message);}
 }
}
