using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using Courier.Core;
namespace Courier;
public partial class MainWindow {
 static readonly DataFormat<string> CourierDragFormat=DataFormat.CreateStringApplicationFormat("courier-files-v1");
 sealed record DragPayload(IFileEndpoint Endpoint,string[] Paths);
 readonly Dictionary<string,DragPayload> dragPayloads=new();
 IFileEndpoint? dragEndpoint;
 bool draggingFiles;
 void AttachFileDragDrop(ListBox list,Border frame,PanelState panel){
  Point? origin=null;ListBoxItem? pressed=null;string[] captured=[];
  list.AddHandler(PointerPressedEvent,(_,e)=>{
   if(e.Pointer.Type!=PointerType.Mouse||!e.GetCurrentPoint(list).Properties.IsLeftButtonPressed)return;
   pressed=(e.Source as Visual)?.GetSelfAndVisualAncestors().OfType<ListBoxItem>().FirstOrDefault();
   if(pressed?.Tag is not FileEntry entry||entry.IsLink){origin=null;return;}
   origin=e.GetPosition(list);captured=pressed.IsSelected?panel.Selected.ToArray():[entry.FullPath];
  },RoutingStrategies.Tunnel,true);
  list.PointerReleased+=(_,_)=>{origin=null;pressed=null;};
  list.PointerMoved+=async(_,e)=>{
   if(draggingFiles||origin is not {} start||pressed==null||e.Pointer.Type!=PointerType.Mouse||!e.GetCurrentPoint(list).Properties.IsLeftButtonPressed)return;
   var position=e.GetPosition(list);if(Math.Abs(position.X-start.X)<8&&Math.Abs(position.Y-start.Y)<8)return;
   origin=null;if(operationCancellation!=null||captured.Length==0)return;
   var source=Endpoint(panel);var paths=captured;var token=Guid.NewGuid().ToString("N");draggingFiles=true;dragEndpoint=source;
   dragPayloads[token]=new(source,paths);
   try{
    var data=new DataTransfer();data.Add(DataTransferItem.Create(CourierDragFormat,token));
    // Only existing local filesystem items are exposed to Explorer. No remote URLs or secrets.
    if(!source.IsRemote)foreach(var path in paths){
     LocalFileProvider.GuardPath(path);
     IStorageItem? item=System.IO.Directory.Exists(path)?await StorageProvider.TryGetFolderFromPathAsync(path):await StorageProvider.TryGetFileFromPathAsync(path);
     if(item!=null)data.Add(DataTransferItem.CreateFile(item));
    }
    await DragDrop.DoDragDropAsync(e,data,DragDropEffects.Copy);
   }catch(Exception ex){await MessageAsync(ex.Message);}
   finally{dragPayloads.Remove(token);draggingFiles=false;dragEndpoint=null;SweepSessions();foreach(var (state,border) in panelFrames){border.BorderBrush=vm.Current.Active==(ReferenceEquals(state,vm.Current.Left)?0:1)?Accent:Line;border.Background=Surface;}}
  };
  DragDrop.SetAllowDrop(frame,true);
  DragPayload? Payload(DragEventArgs e){
   var token=e.DataTransfer.TryGetValue(CourierDragFormat);
   if(token!=null)return dragPayloads.GetValueOrDefault(token);
   var paths=e.DataTransfer.TryGetFiles()?.Select(f=>f.TryGetLocalPath()).ToArray();
   return paths is {Length:>0}&&paths.All(p=>p!=null)?new((IFileEndpoint)files,paths.Select(p=>p!).ToArray()):null;
  }
  void Reset(){frame.BorderBrush=vm.Current.Active==(ReferenceEquals(panel,vm.Current.Left)?0:1)?Accent:Line;frame.Background=Surface;}
  frame.AddHandler(DragDrop.DragOverEvent,(_,e)=>{
   var payload=Payload(e);var target=Endpoint(panel);
   var allowed=operationCancellation==null&&payload!=null&&TransferDropRules.CanCopy(payload.Endpoint,payload.Paths,target,panel.Path)&&e.DragEffects.HasFlag(DragDropEffects.Copy);
   e.DragEffects=allowed?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;
   if(allowed){frame.BorderBrush=Accent;frame.Background=Brush.Parse(dark?"#18314B":"#E2F0FF");}else Reset();
  });
  frame.AddHandler(DragDrop.DragLeaveEvent,(_,_)=>Reset());
  frame.AddHandler(DragDrop.DropEvent,async(_,e)=>{
   Reset();var payload=Payload(e);var target=Endpoint(panel);var folder=panel.Path;e.DragEffects=DragDropEffects.None;e.Handled=true;
   if(operationCancellation!=null||payload==null||!TransferDropRules.CanCopy(payload.Endpoint,payload.Paths,target,folder))return;
   try{transfers.Enqueue(payload.Paths.Select(path=>new TransferRequest(payload.Endpoint,path,target,folder)));e.DragEffects=DragDropEffects.Copy;wasTransferring=true;transferExpanded=true;UpdateTransfers();}
   catch(Exception ex){await MessageAsync(ex.Message);}
  });
 }
}
