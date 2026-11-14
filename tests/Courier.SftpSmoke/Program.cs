using System.Security.Cryptography;
using Courier.Core;
using Courier.Infrastructure;
using Renci.SshNet.Common;
var fixture=Environment.GetEnvironmentVariable("COURIER_TEST_ROOT")??throw new Exception("Run only through the isolated loopback fixture.");
var port=int.Parse(Environment.GetEnvironmentVariable("COURIER_TEST_PORT")!);var secret=Environment.GetEnvironmentVariable("COURIER_TEST_SECRET")!;
var location=new SavedLocation{Name="Isolated fixture",Kind=LocationKind.Sftp,Host="127.0.0.1",Port=port,Username="courier-test"};
var known=new KnownHostsStore(Path.Combine(fixture,"known-hosts.json"));var confirmations=0;
Task<bool> Trust(HostKeyRequest key,CancellationToken ct){confirmations++;return Task.FromResult(key.Host=="127.0.0.1"&&key.Fingerprint.StartsWith("SHA256:"));}
void Check(bool value,string label){if(!value)throw new Exception(label);Console.WriteLine("PASS: "+label);}
using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(90));var ct=timeout.Token;
using var first=await SftpFileProvider.ConnectAsync(location,secret,known,Trust,ct);
Check(confirmations==1&&first.IsConnected,"password authentication with explicit first-host trust");
Check((await first.ListAsync("/",ct)).Any(e=>e.Name=="seed.txt"),"real remote listing");
try{await first.StatAsync("/virtual-link",ct);throw new Exception("Symlink accepted");}catch(IOException e) when(e.Message.Contains("Dowiązania")){Check(true,"remote symbolic link rejected before following it");}
await first.CreateDirectoryAsync("/","upload",ct);await first.CreateDirectoryAsync("/","relay",ct);
var local=new LocalFileProvider();var localDir=Path.Combine(fixture,"local");Directory.CreateDirectory(localDir);var payload=RandomNumberGenerator.GetBytes(300000);await File.WriteAllBytesAsync(Path.Combine(localDir,"payload.bin"),payload,ct);
await FileTransfer.TransferAsync(local,Path.Combine(localDir,"payload.bin"),first,"/upload",false,ConflictChoice.Cancel,ct);
var download=Path.Combine(fixture,"download");Directory.CreateDirectory(download);await FileTransfer.TransferAsync(first,"/upload/payload.bin",local,download,false,ConflictChoice.Cancel,ct);
var downloaded=await File.ReadAllBytesAsync(Path.Combine(download,"payload.bin"),ct);Check(payload.SequenceEqual(downloaded),"local -> SFTP -> local integrity");
var tree=Path.Combine(localDir,"tree");Directory.CreateDirectory(Path.Combine(tree,"nested"));await File.WriteAllTextAsync(Path.Combine(tree,"nested","item.txt"),"nested fixture",ct);await FileTransfer.TransferAsync(local,tree,first,"/upload",false,ConflictChoice.Cancel,ct);await FileTransfer.TransferAsync(first,"/upload/tree",local,download,false,ConflictChoice.Cancel,ct);Check(await File.ReadAllTextAsync(Path.Combine(download,"tree","nested","item.txt"),ct)=="nested fixture","nested folder upload and download");
try{await FileTransfer.TransferAsync(first,"/forbidden.txt",local,download,false,ConflictChoice.Cancel,ct);throw new Exception("Permission error ignored");}catch(SftpPermissionDeniedException){Check(!File.Exists(Path.Combine(download,"forbidden.txt")),"permission-denied read does not leave a destination file");}
using var second=await SftpFileProvider.ConnectAsync(location,secret,known,Trust,ct);
Check(confirmations==1,"known host reused without another trust prompt");
await FileTransfer.TransferAsync(first,"/upload/payload.bin",second,"/relay",false,ConflictChoice.Cancel,ct);
await using(var input=await second.OpenReadAsync("/relay/payload.bin",ct)){using var memory=new MemoryStream();await input.CopyToAsync(memory,ct);Check(payload.SequenceEqual(memory.ToArray()),"SFTP -> SFTP via independent client sessions");}
await FileTransfer.TransferAsync(first,"/upload/tree",second,"/relay",false,ConflictChoice.Cancel,ct);Check((await second.ListAsync("/relay/tree/nested",ct)).Any(e=>e.Name=="item.txt"),"nested SFTP-to-SFTP folder relay");
await second.RenameAsync("/relay/payload.bin","renamed.bin",ct);Check(await second.StatAsync("/relay/renamed.bin",ct)!=null,"remote rename");
await FileTransfer.TransferAsync(first,"/upload/payload.bin",second,"/relay",false,ConflictChoice.Cancel,ct);
await FileTransfer.TransferAsync(first,"/upload/payload.bin",second,"/relay",false,ConflictChoice.Overwrite,ct);Check(await second.StatAsync("/relay/payload.bin",ct)!=null,"atomic SFTP overwrite using POSIX rename");
await first.CreateFileAsync("/upload","move.txt",ct);await FileTransfer.TransferAsync(first,"/upload/move.txt",second,"/relay",true,ConflictChoice.Cancel,ct);Check(await first.StatAsync("/upload/move.txt",ct)==null&&await second.StatAsync("/relay/move.txt",ct)!=null,"remote move between independent sessions");
await second.DeletePermanentAsync("/relay/renamed.bin",ct);Check(await second.StatAsync("/relay/renamed.bin",ct)==null,"permanent deletion in isolated test root");
var keyLocation=location with{Authentication=AuthenticationKind.PrivateKey,PrivateKeyPath=Environment.GetEnvironmentVariable("COURIER_TEST_KEY")!};
using(var keyed=await SftpFileProvider.ConnectAsync(keyLocation,Environment.GetEnvironmentVariable("COURIER_TEST_PHRASE")!,known,Trust,ct)){Check(keyed.IsConnected,"encrypted private key authentication");}
try{using var wrong=await SftpFileProvider.ConnectAsync(location,Guid.NewGuid().ToString(),known,Trust,ct);throw new Exception("Wrong password accepted");}catch(SshAuthenticationException){Check(true,"incorrect password rejected");}
try{using var denied=await SftpFileProvider.ConnectAsync(location,secret,new KnownHostsStore(Path.Combine(fixture,"untrusted.json")),(_,_)=>Task.FromResult(false),ct);throw new Exception("Host rejection ignored");}catch(IOException){Check(!File.Exists(Path.Combine(fixture,"untrusted.json")),"rejected host is not persisted");}
using(var cancelled=new CancellationTokenSource()){cancelled.Cancel();try{await second.CreateFileAsync("/","cancelled.txt",cancelled.Token);throw new Exception("Cancellation ignored");}catch(OperationCanceledException){Check(true,"pre-cancelled remote operation");}}
await File.WriteAllTextAsync(Path.Combine(fixture,"slow"),"slow fixture writes",ct);await File.WriteAllBytesAsync(Path.Combine(localDir,"cancel.bin"),RandomNumberGenerator.GetBytes(4*1024*1024),ct);
using(var mid=new CancellationTokenSource(TimeSpan.FromMilliseconds(180))){try{await FileTransfer.TransferAsync(local,Path.Combine(localDir,"cancel.bin"),second,"/upload",false,ConflictChoice.Cancel,mid.Token);throw new Exception("Transfer ignored mid-flight cancellation");}catch(OperationCanceledException){Check(await second.StatAsync("/upload/cancel.bin",ct)==null&&!(await second.ListAsync("/upload",ct)).Any(e=>e.Name.EndsWith(".partial")),"mid-flight cancellation cleans staging and preserves the final target");}}
File.Delete(Path.Combine(fixture,"slow"));
await File.WriteAllTextAsync(Path.Combine(fixture,"no-posix"),"fixture without extension",ct);
using(var legacy=await SftpFileProvider.ConnectAsync(location,secret,known,Trust,ct)){try{await FileTransfer.TransferAsync(first,"/upload/payload.bin",legacy,"/relay",false,ConflictChoice.Overwrite,ct);throw new Exception("Unsupported POSIX overwrite accepted");}catch(NotSupportedException){await using var kept=await legacy.OpenReadAsync("/relay/payload.bin",ct);using var mem=new MemoryStream();await kept.CopyToAsync(mem,ct);Check(payload.SequenceEqual(mem.ToArray())&&!(await legacy.ListAsync("/relay",ct)).Any(e=>e.Name.EndsWith(".partial")),"unsupported atomic overwrite preserves the destination and removes staging");}}
File.Delete(Path.Combine(fixture,"no-posix"));
var listener=new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback,0);listener.Start();var hung=location with{Port=((System.Net.IPEndPoint)listener.LocalEndpoint).Port};using(var cancelConnect=new CancellationTokenSource(TimeSpan.FromMilliseconds(300))){try{using var blocked=await SftpFileProvider.ConnectAsync(hung,secret,known,Trust,cancelConnect.Token);throw new Exception("Hanging handshake ignored cancellation");}catch(OperationCanceledException){Check(true,"active connection handshake can be cancelled");}finally{listener.Stop();}}
if(OperatingSystem.IsWindows()){var vault=new CredentialVault();var target="Courier/SftpSmoke/"+Guid.NewGuid().ToString("N");var testSecret=Convert.ToBase64String(RandomNumberGenerator.GetBytes(24));try{vault.Save(target,"fixture",testSecret);Check(vault.Read(target)==testSecret,"Windows Credential Manager round-trip");}finally{vault.Delete(target);}Check(vault.Read(target)==null,"Windows Credential Manager test credential cleanup");}
using(var queue=new TransferQueue((c,token)=>Task.FromResult(ConflictChoice.Skip))){
 await File.WriteAllBytesAsync(Path.Combine(localDir,"queued.bin"),payload,ct);
 queue.Enqueue([new(local,Path.Combine(localDir,"queued.bin"),first,"/upload"),new(first,"/upload/queued.bin",second,"/relay"),new(second,"/relay/queued.bin",local,download),new(first,"/missing-queue-file",local,download),new(first,"/upload/queued.bin",local,download)]);
 await queue.WhenIdleAsync().WaitAsync(TimeSpan.FromSeconds(30),ct);var results=queue.Snapshot();
 Check(results.Take(3).All(r=>r.State==TransferState.Completed&&r.Bytes==payload.Length&&r.Total==payload.Length),"serial queue upload / SFTP relay / download reports exact bytes");
 Check(results[3].State==TransferState.Failed&&results[4].State==TransferState.Skipped,"queue continues after missing source and handles conflict skip");
 var queuedBytes=await File.ReadAllBytesAsync(Path.Combine(download,"queued.bin"),ct);Check(payload.SequenceEqual(queuedBytes),"queued relay preserves data integrity");
}
first.Dispose();try{await first.ListAsync("/",ct);throw new Exception("Disposed session accepted");}catch(OperationCanceledException){Check(second.IsConnected,"closing one panel does not close another session");}catch(IOException){Check(second.IsConnected,"closing one panel does not close another session");}
await File.WriteAllTextAsync(Path.Combine(fixture,"drop-all"),"disconnect test sessions",ct);for(var wait=0;wait<60&&second.IsConnected;wait++)await Task.Delay(50,ct);Check(!second.IsConnected,"server disconnect detected");File.Delete(Path.Combine(fixture,"drop-all"));using(var reconnected=await SftpFileProvider.ConnectAsync(location,secret,known,Trust,ct)){Check((await reconnected.ListAsync("/",ct)).Any(e=>e.Name=="seed.txt"),"fresh independent session reconnects after server disconnect");}
await File.WriteAllTextAsync(Path.Combine(fixture,"rotate"),"rotate test key",ct);
try{using var mismatch=await SftpFileProvider.ConnectAsync(location,secret,known,Trust,ct);throw new Exception("Changed host key accepted");}catch(HostKeyMismatchException){Check(confirmations==1,"changed host key blocked without acceptance fallback");}
Console.WriteLine("SFTP integration smoke completed against a disposable loopback fixture.");
