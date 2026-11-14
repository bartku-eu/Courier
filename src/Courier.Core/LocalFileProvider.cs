using Microsoft.VisualBasic.FileIO;
namespace Courier.Core;
public record FileEntry(string Name,string FullPath,bool IsDirectory,long Size,DateTime Modified,bool IsHidden,bool IsLink);
public enum ConflictChoice { Cancel, Skip, Rename, Overwrite }
public interface IFileProvider {
 Task<IReadOnlyList<FileEntry>> ListAsync(string path,CancellationToken cancellationToken=default);
 Task CreateDirectoryAsync(string parent,string name,CancellationToken cancellationToken=default);
 Task CreateFileAsync(string parent,string name,CancellationToken cancellationToken=default);
 Task RenameAsync(string source,string name,CancellationToken cancellationToken=default);
 Task<bool> TransferAsync(string source,string destinationDirectory,bool move,ConflictChoice conflict,CancellationToken cancellationToken=default);
 Task RecycleAsync(string path,CancellationToken cancellationToken=default);
}
public sealed partial class LocalFileProvider:IFileProvider {
 public static StringComparison Comparison=>OperatingSystem.IsWindows()?StringComparison.OrdinalIgnoreCase:StringComparison.Ordinal;
 public static string Normalize(string path)=>Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
 public static bool Exists(string path)=>File.Exists(path)||Directory.Exists(path);
 public static void GuardPath(string path){
  var full=Normalize(path);
  if(full.StartsWith(@"\\.\",StringComparison.Ordinal)||full.StartsWith(@"\\?\",StringComparison.Ordinal))throw new IOException("Ścieżki urządzeń nie są obsługiwane.");
  for(var current=full;!string.IsNullOrEmpty(current);current=Path.GetDirectoryName(current)) {
   if(Exists(current)&&(File.GetAttributes(current)&FileAttributes.ReparsePoint)!=0)throw new IOException("Operacja na dowiązaniu lub przez dowiązanie nie jest obsługiwana: "+current);
  }
 }
 public static string ChildPath(string parent,string name){
  if(string.IsNullOrWhiteSpace(name)||name is "." or ".."||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0||name.Contains('/')||name.Contains('\\')||name.EndsWith('.')||name.EndsWith(' '))throw new IOException("Podaj poprawną nazwę bez separatorów ścieżki.");
  if(OperatingSystem.IsWindows()&&System.Text.RegularExpressions.Regex.IsMatch(name.Split('.')[0],@"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])$",System.Text.RegularExpressions.RegexOptions.IgnoreCase))throw new IOException("Nazwa jest zarezerwowana przez system.");
  return Path.Combine(Normalize(parent),name);
 }
 public Task<IReadOnlyList<FileEntry>> ListAsync(string path,CancellationToken cancellationToken=default)=>Task.Run<IReadOnlyList<FileEntry>>(()=>{
  GuardPath(path);var result=new List<FileEntry>();foreach(var item in new DirectoryInfo(Normalize(path)).EnumerateFileSystemInfos()){
   cancellationToken.ThrowIfCancellationRequested();var a=item.Attributes;var directory=(a&FileAttributes.Directory)!=0;var link=(a&FileAttributes.ReparsePoint)!=0;
   result.Add(new(item.Name,item.FullName,directory,directory||link?0:((FileInfo)item).Length,item.LastWriteTime,(a&FileAttributes.Hidden)!=0||item.Name.StartsWith('.'),link));
  }return result;
 },cancellationToken);
 public Task CreateDirectoryAsync(string parent,string name,CancellationToken cancellationToken=default)=>Task.Run(()=>{
  cancellationToken.ThrowIfCancellationRequested();GuardPath(parent);var target=ChildPath(parent,name);if(Exists(target))throw new IOException("Ta nazwa już istnieje.");Directory.CreateDirectory(target);
 },cancellationToken);
 public Task CreateFileAsync(string parent,string name,CancellationToken cancellationToken=default)=>Task.Run(()=>{
  cancellationToken.ThrowIfCancellationRequested();GuardPath(parent);var target=ChildPath(parent,name);GuardPath(target);
  using var stream=new FileStream(target,FileMode.CreateNew,FileAccess.Write,FileShare.None);
 },cancellationToken);
 public Task RenameAsync(string source,string name,CancellationToken cancellationToken=default)=>Task.Run(()=>{
  cancellationToken.ThrowIfCancellationRequested();GuardPath(source);var parent=Path.GetDirectoryName(Normalize(source))??throw new IOException("Nie można zmienić nazwy katalogu głównego.");var target=ChildPath(parent,name);GuardPath(target);
  if(string.Equals(Normalize(source),Normalize(target),StringComparison.Ordinal))return;
  if(string.Equals(Normalize(source),Normalize(target),Comparison)){var temporary=Path.Combine(parent,".courier-rename-"+Guid.NewGuid().ToString("N"));var directory=Directory.Exists(source);if(directory)Directory.Move(source,temporary);else File.Move(source,temporary);try{if(directory)Directory.Move(temporary,target);else File.Move(temporary,target);}catch{if(directory)Directory.Move(temporary,source);else File.Move(temporary,source);throw;}return;}
  if(Exists(target))throw new IOException("Ta nazwa już istnieje.");if(Directory.Exists(source))Directory.Move(source,target);else File.Move(source,target);
 },cancellationToken);
 static void CheckTree(string path,CancellationToken ct){GuardPath(path);ct.ThrowIfCancellationRequested();if(Directory.Exists(path))foreach(var child in Directory.EnumerateFileSystemEntries(path))CheckTree(child,ct);}
 public Task<bool> TransferAsync(string source,string destinationDirectory,bool move,ConflictChoice conflict,CancellationToken cancellationToken=default)=>TransferWithProgressAsync(source,destinationDirectory,move,conflict,cancellationToken,null);
 public Task<bool> TransferWithProgressAsync(string source,string destinationDirectory,bool move,ConflictChoice conflict,CancellationToken cancellationToken,IProgress<TransferProgress>? progress)=>Task.Run(async()=>{
  var ct=cancellationToken;progress?.Report(new(0,0,TransferPhase.Preparing));ct.ThrowIfCancellationRequested();source=Normalize(source);destinationDirectory=Normalize(destinationDirectory);GuardPath(source);GuardPath(destinationDirectory);
  if(!Exists(source))throw new FileNotFoundException("Źródło nie istnieje.",source);if(!Directory.Exists(destinationDirectory))throw new DirectoryNotFoundException(destinationDirectory);
  if(Path.GetDirectoryName(source) is null)throw new IOException("Nie można kopiować ani przenosić katalogu głównego.");
  var directory=Directory.Exists(source);var target=Path.Combine(destinationDirectory,Path.GetFileName(source));GuardPath(target);
  if(string.Equals(source,target,Comparison)&&conflict!=ConflictChoice.Rename||directory&&destinationDirectory.StartsWith(source+Path.DirectorySeparatorChar,Comparison)||directory&&string.Equals(source,destinationDirectory,Comparison))throw new IOException("Cel nie może być źródłem ani jego podfolderem.");
  CheckTree(source,ct);
  var overwrite=false;
  if(Exists(target)){
   if(conflict==ConflictChoice.Cancel)throw new OperationCanceledException();if(conflict==ConflictChoice.Skip)return false;
   if(conflict==ConflictChoice.Rename){var stem=directory?Path.GetFileName(target):Path.GetFileNameWithoutExtension(target);var ext=directory?"":Path.GetExtension(target);var n=2;do{target=ChildPath(destinationDirectory,stem+" ("+(n++)+ ")"+ext);}while(Exists(target));}
   else {if(directory||Directory.Exists(target))throw new IOException("Nie można nadpisać folderu. Wybierz pominięcie lub nową nazwę.");overwrite=true;}
  }
  var total=directory?Directory.EnumerateFiles(source,"*",System.IO.SearchOption.AllDirectories).Sum(p=>new FileInfo(p).Length):new FileInfo(source).Length;long completed=0;void Report(long bytes){completed+=bytes;progress?.Report(new(completed,total,TransferPhase.Copying));}
  GuardPath(target);ct.ThrowIfCancellationRequested();
  if(move&&string.Equals(Path.GetPathRoot(source),Path.GetPathRoot(target),Comparison)){
   progress?.Report(new(0,total,TransferPhase.Committing));if(directory)Directory.Move(source,target);else File.Move(source,target,overwrite);progress?.Report(new(total,total,TransferPhase.Committing));return true;
  }
  var sourceSnapshot=move?Snapshot(source,ct):null;
  // Stage under the destination: an error/cancellation leaves the original target untouched.
  var staging=Path.Combine(destinationDirectory,".courier-"+Guid.NewGuid().ToString("N")+".partial");
  try {
   progress?.Report(new(0,total,TransferPhase.Copying));if(directory)await CopyDirectory(source,staging,ct,Report);else await CopyFile(source,staging,ct,Report);
   ct.ThrowIfCancellationRequested();GuardPath(target);progress?.Report(new(completed,total,TransferPhase.Committing));
   if(directory)Directory.Move(staging,target);else File.Move(staging,target,overwrite);
   // Cross-volume move keeps the complete destination even if source recycling fails.
   if(move){if(!Snapshot(source,ct).SequenceEqual(sourceSnapshot!))throw new IOException("Źródło zmieniło się podczas kopiowania. Kopia jest w celu; źródło pozostawiono bez zmian.");progress?.Report(new(completed,total,TransferPhase.RemovingSource));await RecycleAsync(source,ct);}
   
   return true;
  }finally{if(File.Exists(staging))File.Delete(staging);else if(Directory.Exists(staging))Directory.Delete(staging,true);}
 },cancellationToken);
 static string[] Snapshot(string source,CancellationToken ct){
  CheckTree(source,ct);var entries=Directory.Exists(source)?Directory.EnumerateFileSystemEntries(source,"*",System.IO.SearchOption.AllDirectories).Prepend(source):new[]{source};
  return entries.Select(path=>{ct.ThrowIfCancellationRequested();var info=Directory.Exists(path)?(FileSystemInfo)new DirectoryInfo(path):new FileInfo(path);return path+"|"+info.LastWriteTimeUtc.Ticks+"|"+(info is FileInfo f?f.Length:0);}).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
 }
 static async Task CopyFile(string source,string target,CancellationToken ct,Action<long>? report=null){
  GuardPath(source);var modified=File.GetLastWriteTimeUtc(source);{await using var input=new FileStream(source,FileMode.Open,FileAccess.Read,FileShare.Read,131072,true);await using var output=new FileStream(target,FileMode.CreateNew,FileAccess.Write,FileShare.None,131072,true);var buffer=new byte[131072];int read;while((read=await input.ReadAsync(buffer,ct))>0){await output.WriteAsync(buffer.AsMemory(0,read),ct);report?.Invoke(read);}await output.FlushAsync(ct);}File.SetLastWriteTimeUtc(target,modified);
 }
 static async Task CopyDirectory(string source,string target,CancellationToken ct,Action<long>? report=null){
  GuardPath(source);ct.ThrowIfCancellationRequested();Directory.CreateDirectory(target);foreach(var child in Directory.EnumerateFileSystemEntries(source)){GuardPath(child);var dst=Path.Combine(target,Path.GetFileName(child));if(Directory.Exists(child))await CopyDirectory(child,dst,ct,report);else await CopyFile(child,dst,ct,report);}
 }
 public Task RecycleAsync(string path,CancellationToken cancellationToken=default)=>Task.Run(()=>{
  cancellationToken.ThrowIfCancellationRequested();if(!OperatingSystem.IsWindows())throw new PlatformNotSupportedException("Kosz jest obecnie obsługiwany tylko na Windows. Trwałe usuwanie jest zablokowane.");
  path=Normalize(path);if(Path.GetDirectoryName(path) is null)throw new IOException("Nie można usunąć katalogu głównego.");CheckTree(path,cancellationToken);
  // Windows owns the recycle operation and any additional system confirmation.
  if(Directory.Exists(path))FileSystem.DeleteDirectory(path,UIOption.AllDialogs,RecycleOption.SendToRecycleBin,UICancelOption.ThrowException);
  else FileSystem.DeleteFile(path,UIOption.AllDialogs,RecycleOption.SendToRecycleBin,UICancelOption.ThrowException);
 },cancellationToken);
}
