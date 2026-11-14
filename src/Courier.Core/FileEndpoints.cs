namespace Courier.Core;
public interface IFileEndpoint:IFileProvider {
 bool IsRemote {get;}
 string Identity {get;}
 string NormalizePath(string path);
 string CombinePath(string parent,string name);
 string? ParentPath(string path);
 string NameOf(string path);
 Task<FileEntry?> StatAsync(string path,CancellationToken ct=default);
 Task<Stream> OpenReadAsync(string path,CancellationToken ct=default);
 Task<Stream> OpenWriteNewAsync(string path,CancellationToken ct=default);
 Task CommitAsync(string source,string target,bool overwrite,CancellationToken ct=default);
 Task DeletePermanentAsync(string path,CancellationToken ct=default);
}
public static class RemotePath {
 public static string Normalize(string path){
  if(string.IsNullOrWhiteSpace(path)||!path.StartsWith('/')||path.Contains('\0'))throw new IOException("Ścieżka SFTP musi zaczynać się od /.");
  var parts=new List<string>();foreach(var part in path.Split('/')){if(part is "" or ".")continue;if(part==".."){if(parts.Count>0)parts.RemoveAt(parts.Count-1);}else parts.Add(part);}return "/"+string.Join('/',parts);
 }
 public static string Child(string parent,string name){if(string.IsNullOrWhiteSpace(name)||name is "." or ".."||name.Contains('/')||name.Contains('\0'))throw new IOException("Nieprawidłowa nazwa SFTP.");return Normalize(parent).TrimEnd('/')+"/"+name;}
 public static string? Parent(string path){path=Normalize(path);return path=="/"?null:path[..Math.Max(1,path.LastIndexOf('/'))];}
 public static string Name(string path){path=Normalize(path);return path=="/"?"/":path[(path.LastIndexOf('/')+1)..];}
}
public sealed partial class LocalFileProvider:IFileEndpoint {
 public bool IsRemote=>false;public string Identity=>"local";
 public string NormalizePath(string path)=>Normalize(path);public string CombinePath(string parent,string name)=>ChildPath(parent,name);public string? ParentPath(string path)=>Path.GetDirectoryName(Normalize(path));public string NameOf(string path)=>Path.GetFileName(Normalize(path));
 public Task<FileEntry?> StatAsync(string path,CancellationToken ct=default)=>Task.Run<FileEntry?>(()=>{ct.ThrowIfCancellationRequested();GuardPath(path);if(!Exists(path))return null;FileSystemInfo info=Directory.Exists(path)?new DirectoryInfo(path):new FileInfo(path);return new(info.Name,Normalize(path),info is DirectoryInfo,info is FileInfo file?file.Length:0,info.LastWriteTime,(info.Attributes&FileAttributes.Hidden)!=0||info.Name.StartsWith('.'),false);},ct);
 public Task<Stream> OpenReadAsync(string path,CancellationToken ct=default)=>Task.Run<Stream>(()=>{ct.ThrowIfCancellationRequested();GuardPath(path);return new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,131072,true);},ct);
 public Task<Stream> OpenWriteNewAsync(string path,CancellationToken ct=default)=>Task.Run<Stream>(()=>{ct.ThrowIfCancellationRequested();GuardPath(path);return new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None,131072,true);},ct);
 public Task CommitAsync(string source,string target,bool overwrite,CancellationToken ct=default)=>Task.Run(()=>{ct.ThrowIfCancellationRequested();GuardPath(source);GuardPath(target);if(Directory.Exists(source)){if(Exists(target))throw new IOException("Nie można nadpisać folderu.");Directory.Move(source,target);}else File.Move(source,target,overwrite);},ct);
 public Task DeletePermanentAsync(string path,CancellationToken ct=default)=>Task.Run(()=>{ct.ThrowIfCancellationRequested();CheckTree(path,ct);if(Path.GetDirectoryName(Normalize(path))==null)throw new IOException("Nie można usunąć katalogu głównego.");if(Directory.Exists(path))Directory.Delete(path,true);else File.Delete(path);},ct);
}
public static class FileTransfer {
 public static async Task<bool> TransferAsync(IFileEndpoint source,string path,IFileEndpoint destination,string folder,bool move,ConflictChoice conflict,CancellationToken ct=default,IProgress<TransferProgress>? progress=null){
  if(source is LocalFileProvider local&&destination is LocalFileProvider)return await local.TransferWithProgressAsync(path,folder,move,conflict,ct,progress);
  progress?.Report(new(0,0,TransferPhase.Preparing));path=source.NormalizePath(path);folder=destination.NormalizePath(folder);var info=await source.StatAsync(path,ct)??throw new FileNotFoundException("Źródło nie istnieje.");
  if(source.ParentPath(path)==null)throw new IOException("Operacje na katalogu głównym są zablokowane.");
  if(info.IsLink)throw new IOException("Dowiązania nie są obsługiwane.");
  var target=destination.CombinePath(folder,source.NameOf(path));var comparison=source.IsRemote?StringComparison.Ordinal:LocalFileProvider.Comparison;
  if(source.Identity==destination.Identity&&(string.Equals(path,target,comparison)&&conflict!=ConflictChoice.Rename||info.IsDirectory&&(string.Equals(path,folder,comparison)||folder.StartsWith(path.TrimEnd('/')+"/",comparison))))throw new IOException("Cel jest źródłem lub jego podfolderem.");
  var exists=await destination.StatAsync(target,ct);var overwrite=false;
  if(exists!=null){
   if(conflict==ConflictChoice.Skip)return false;if(conflict==ConflictChoice.Cancel)throw new OperationCanceledException();
   if(conflict==ConflictChoice.Rename){var original=source.NameOf(path);var i=2;do{target=destination.CombinePath(folder,original+" ("+(i++)+")");}while(await destination.StatAsync(target,ct)!=null);}
   else {if(info.IsDirectory||exists.IsDirectory)throw new IOException("Nie można nadpisać folderu.");overwrite=true;}
  }
  var before=await Snapshot(source,path,ct);
  var total=before.Nodes.Values.Where(e=>!e.IsDirectory).Sum(e=>e.Size);long completed=0;void Report(long bytes){completed+=bytes;progress?.Report(new(completed,total,TransferPhase.Copying));}
  if(move&&ReferenceEquals(source,destination)){progress?.Report(new(0,total,TransferPhase.Committing));await source.CommitAsync(path,target,overwrite,ct);progress?.Report(new(total,total,TransferPhase.Committing));return true;}
  var staging=destination.CombinePath(folder,".courier-"+Guid.NewGuid().ToString("N")+".partial");var committed=false;
  try{
   progress?.Report(new(0,total,TransferPhase.Copying));await Copy(source,path,destination,staging,before.Nodes,Report,ct);
   ct.ThrowIfCancellationRequested();progress?.Report(new(completed,total,TransferPhase.Committing));await destination.CommitAsync(staging,target,overwrite,ct);committed=true;
   if(move){progress?.Report(new(completed,total,TransferPhase.RemovingSource));var after=await Snapshot(source,path,ct);if(!before.Stamps.SequenceEqual(after.Stamps))throw new IOException("Źródło zmieniło się podczas kopiowania. Zachowano źródło i ukończoną kopię.");if(source.IsRemote)await source.DeletePermanentAsync(path,ct);else await source.RecycleAsync(path,ct);}
   return true;
  }finally{
   if(!committed){try{if(await destination.StatAsync(staging,CancellationToken.None)!=null)await destination.DeletePermanentAsync(staging,CancellationToken.None);}catch(Exception e){throw new IOException("Nie udało się posprzątać częściowego transferu: "+staging+". Sprawdź po ponownym połączeniu.",e);}}
  }
 }
 static async Task Copy(IFileEndpoint source,string path,IFileEndpoint target,string destination,IReadOnlyDictionary<string,FileEntry> nodes,Action<long> report,CancellationToken ct){
  var entry=nodes[path];if(entry.IsLink)throw new IOException("Dowiązania nie są obsługiwane.");
  if(entry.IsDirectory){await target.CreateDirectoryAsync(target.ParentPath(destination)!,target.NameOf(destination),ct);foreach(var child in nodes.Values.Where(e=>source.ParentPath(e.FullPath)==path))await Copy(source,child.FullPath,target,target.CombinePath(destination,child.Name),nodes,report,ct);}
  else {await using var input=await source.OpenReadAsync(path,ct);await using var output=await target.OpenWriteNewAsync(destination,ct);var buffer=new byte[131072];int read;while((read=await input.ReadAsync(buffer,ct))>0){await output.WriteAsync(buffer.AsMemory(0,read),ct);report(read);}await output.FlushAsync(ct);}
 }
 static async Task<(string[] Stamps,Dictionary<string,FileEntry> Nodes)> Snapshot(IFileEndpoint source,string path,CancellationToken ct){
  var nodes=new Dictionary<string,FileEntry>();async Task Visit(string p){var e=await source.StatAsync(p,ct)??throw new IOException("Źródło zniknęło.");if(e.IsLink)throw new IOException("Dowiązania nie są obsługiwane.");nodes.Add(p,e);if(e.IsDirectory)foreach(var child in await source.ListAsync(p,ct))await Visit(child.FullPath);}await Visit(path);
  return(nodes.Values.Select(e=>e.FullPath+"|"+e.Size+"|"+e.Modified.Ticks).OrderBy(p=>p,StringComparer.Ordinal).ToArray(),nodes);
 }
}
