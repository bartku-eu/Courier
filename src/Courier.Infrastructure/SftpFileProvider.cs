using Courier.Core;
using Renci.SshNet;
using Renci.SshNet.Common;
using Renci.SshNet.Sftp;
namespace Courier.Infrastructure;
public sealed class SftpFileProvider:IFileEndpoint,IDisposable {
 readonly SftpClient client;readonly ConnectionInfo connection;readonly PrivateKeyFile? privateKey;
 readonly SemaphoreSlim gate=new(1,1);readonly CancellationTokenSource stopped=new();int disposed;
 public SavedLocation Location {get;}
 public bool IsConnected{get{try{return disposed==0&&client.IsConnected;}catch(ObjectDisposedException){return false;}}}
 public string ServerFingerprint {get;private set;}="";
 public bool IsRemote=>true;public string Identity=>$"sftp-key:{ServerFingerprint}/{Location.Username}";
 public string WorkingDirectory {get;private set;}="/";
 SftpFileProvider(SavedLocation location,SftpClient client,ConnectionInfo connection,PrivateKeyFile? key){Location=location;this.client=client;this.connection=connection;privateKey=key;}
 public static async Task<SftpFileProvider> ConnectAsync(SavedLocation location,string secret,KnownHostsStore knownHosts,Func<HostKeyRequest,CancellationToken,Task<bool>> confirm,CancellationToken ct){
  using var handshake=CancellationTokenSource.CreateLinkedTokenSource(ct);handshake.CancelAfter(TimeSpan.FromSeconds(90));ct=handshake.Token;
  location.Validate();if(location.Kind!=LocationKind.Sftp)throw new ArgumentException("Nie jest to profil SFTP.");
  PrivateKeyFile? key=null;ConnectionInfo? connection=null;SftpClient? client=null;Exception? trustError=null;string fingerprint="";byte[]? acceptedKey=null;string? acceptedAlgorithm=null;
  try{
   AuthenticationMethod auth;
   if(location.Authentication==AuthenticationKind.PrivateKey){key=await Task.Run(()=>string.IsNullOrEmpty(secret)?new PrivateKeyFile(location.PrivateKeyPath):new PrivateKeyFile(location.PrivateKeyPath,secret),ct);auth=new PrivateKeyAuthenticationMethod(location.Username,key);}
   else auth=new PasswordAuthenticationMethod(location.Username,secret);
   connection=new ConnectionInfo(location.Host,location.Port,location.Username,auth){Timeout=TimeSpan.FromSeconds(90)};
   client=new SftpClient(connection){OperationTimeout=TimeSpan.FromSeconds(30),KeepAliveInterval=TimeSpan.FromSeconds(20),BufferSize=65536};
   client.HostKeyReceived+=(_,e)=>{e.CanTrust=false;if(acceptedKey!=null){e.CanTrust=acceptedAlgorithm==e.HostKeyName&&System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(acceptedKey,e.HostKey);return;}try{knownHosts.VerifyAsync(location.Host,location.Port,e.HostKeyName,e.HostKey,confirm,ct).GetAwaiter().GetResult();e.CanTrust=true;fingerprint=KnownHostsStore.Fingerprint(e.HostKey);acceptedKey=e.HostKey.ToArray();acceptedAlgorithm=e.HostKeyName;}catch(Exception ex){trustError=ex;}};
   await Task.Run(async()=>await client.ConnectAsync(ct),ct);
   if(trustError!=null)throw trustError;
   return new(location,client,connection,key){WorkingDirectory=RemotePath.Normalize(client.WorkingDirectory),ServerFingerprint=fingerprint};
  }catch{client?.Dispose();if(connection!=null)foreach(var auth in connection.AuthenticationMethods.OfType<IDisposable>())auth.Dispose();key?.Dispose();if(trustError!=null)throw trustError;throw;}
 }
 async Task<T> Run<T>(Func<T> operation,CancellationToken ct){
  using var linked=CancellationTokenSource.CreateLinkedTokenSource(ct,stopped.Token);await gate.WaitAsync(linked.Token);
  try{if(!IsConnected)throw new IOException("SFTP rozłączone. Użyj przycisku Połącz ponownie.");using var cancel=linked.Token.Register(()=>{try{client.Dispose();}catch{}});return await Task.Run(()=>{linked.Token.ThrowIfCancellationRequested();var result=operation();linked.Token.ThrowIfCancellationRequested();return result;},linked.Token);}
  catch(Exception) when(linked.IsCancellationRequested){throw new OperationCanceledException(linked.Token);}finally{gate.Release();}
 }
 Task Run(Action operation,CancellationToken ct)=>Run(()=>{operation();return true;},ct);
 // Inspect directory entries rather than GetAttributes: canonicalization may follow a link before lstat.
 ISftpFile? Guard(string path,bool missing=false){
  path=RemotePath.Normalize(path);if(path=="/")return null;var current="/";ISftpFile? item=null;var parts=path.Trim('/').Split('/');
  for(var i=0;i<parts.Length;i++){
   item=client.ListDirectory(current).FirstOrDefault(f=>f.Name==parts[i]);
   if(item==null){if(missing&&i==parts.Length-1)return null;throw new SftpPathNotFoundException("Nie znaleziono ścieżki SFTP: "+path);}
   if(item.IsSymbolicLink||!item.IsDirectory&&!item.IsRegularFile)throw new IOException("Dowiązania i pliki specjalne SFTP są zablokowane: "+path);
   if(i<parts.Length-1&&!item.IsDirectory)throw new IOException("Element nie jest folderem.");current=RemotePath.Child(current,parts[i]);
  }return item;
 }
 FileEntry Entry(ISftpFile item,string path)=>new(item.Name,path,item.IsDirectory,item.IsDirectory?0:item.Length,item.LastWriteTime,item.Name.StartsWith('.'),item.IsSymbolicLink||!item.IsDirectory&&!item.IsRegularFile);
 public string NormalizePath(string path)=>RemotePath.Normalize(path);public string CombinePath(string parent,string name)=>RemotePath.Child(parent,name);public string? ParentPath(string path)=>RemotePath.Parent(path);public string NameOf(string path)=>RemotePath.Name(path);
 public Task<IReadOnlyList<FileEntry>> ListAsync(string path,CancellationToken cancellationToken=default)=>Run<IReadOnlyList<FileEntry>>(()=>{path=NormalizePath(path);var item=Guard(path);if(item!=null&&!item.IsDirectory)throw new IOException("To nie jest folder SFTP.");return client.ListDirectory(path).Where(f=>f.Name is not ("." or "..")).Select(f=>Entry(f,CombinePath(path,f.Name))).ToArray();},cancellationToken);
 public Task<FileEntry?> StatAsync(string path,CancellationToken ct=default)=>Run<FileEntry?>(()=>{path=NormalizePath(path);if(path=="/")return new("/","/",true,0,DateTime.MinValue,false,false);var entry=Guard(path,true);return entry==null?null:Entry(entry,path);},ct);
 public Task CreateDirectoryAsync(string parent,string name,CancellationToken cancellationToken=default)=>Run(()=>{var path=CombinePath(parent,name);if(Guard(path,true)!=null)throw new IOException("Nazwa już istnieje.");client.CreateDirectory(path);},cancellationToken);
 public async Task CreateFileAsync(string parent,string name,CancellationToken cancellationToken=default){await using var stream=await OpenWriteNewAsync(CombinePath(parent,name),cancellationToken);}
 public Task<Stream> OpenReadAsync(string path,CancellationToken ct=default)=>Run<Stream>(()=>{var entry=Guard(path);if(entry==null||entry.IsDirectory)throw new IOException("Nie jest to zwykły plik SFTP.");return client.Open(path,FileMode.Open,FileAccess.Read);},ct);
 public Task<Stream> OpenWriteNewAsync(string path,CancellationToken ct=default)=>Run<Stream>(()=>{if(Guard(path,true)!=null)throw new IOException("Nazwa już istnieje.");return client.Open(path,FileMode.CreateNew,FileAccess.Write);},ct);
 public Task RenameAsync(string source,string name,CancellationToken cancellationToken=default)=>CommitAsync(source,CombinePath(ParentPath(source)??throw new IOException("Katalog główny jest chroniony."),name),false,cancellationToken);
 public Task CommitAsync(string source,string target,bool overwrite,CancellationToken ct=default)=>Run(()=>{if(ParentPath(source)==null)throw new IOException("Katalog główny jest chroniony.");var from=Guard(source)??throw new IOException("Brak źródła.");var to=Guard(target,true);if(to!=null&&(!overwrite||from.IsDirectory||to.IsDirectory))throw new IOException("Cel już istnieje. Foldery nie są nadpisywane.");client.RenameFile(source,target,overwrite);},ct);
 void ValidateTree(string path){var entry=Guard(path);if(entry==null)throw new IOException("Katalog główny jest chroniony.");if(entry.IsDirectory)foreach(var child in client.ListDirectory(path).Where(f=>f.Name is not ("." or "..")))ValidateTree(CombinePath(path,child.Name));}
 void DeleteTree(string path){var entry=Guard(path)!;if(entry.IsDirectory){foreach(var child in client.ListDirectory(path).Where(f=>f.Name is not ("." or "..")))DeleteTree(CombinePath(path,child.Name));client.DeleteDirectory(path);}else client.DeleteFile(path);}
 public Task DeletePermanentAsync(string path,CancellationToken ct=default)=>Run(()=>{if(ParentPath(path)==null)throw new IOException("Katalog główny jest chroniony.");ValidateTree(path);DeleteTree(path);},ct);
 public Task RecycleAsync(string path,CancellationToken cancellationToken=default)=>throw new NotSupportedException("SFTP nie ma kosza. Trwałe usunięcie wymaga osobnego potwierdzenia.");
 public Task<bool> TransferAsync(string source,string destinationDirectory,bool move,ConflictChoice conflict,CancellationToken cancellationToken=default)=>FileTransfer.TransferAsync(this,source,this,destinationDirectory,move,conflict,cancellationToken);
 public void Dispose(){if(Interlocked.Exchange(ref disposed,1)!=0)return;stopped.Cancel();client.Dispose();foreach(var auth in connection.AuthenticationMethods.OfType<IDisposable>())auth.Dispose();privateKey?.Dispose();}
}
