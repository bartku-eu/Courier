using System.Security.Cryptography;
using System.Text.Json;
namespace Courier.Infrastructure;
public sealed record HostKeyRequest(string Host,int Port,string Algorithm,string Fingerprint);
public sealed class HostKeyMismatchException:IOException {public HostKeyMismatchException(string host,string expected,string actual):base($"ZMIANA KLUCZA HOSTA {host}. Połączenie zablokowane. Zapamiętany: {expected}; otrzymany: {actual}. Nie wyłączaj weryfikacji."){} }
public sealed record HostPin(string Host,int Port,string Algorithm,string Key);
public sealed record HostPins(int Version,List<HostPin> Hosts);
public sealed class KnownHostsStore {
 readonly string path;readonly SemaphoreSlim gate=new(1,1);
 public KnownHostsStore(string path)=>this.path=Path.GetFullPath(path);
 public static string Fingerprint(byte[] key)=>"SHA256:"+Convert.ToBase64String(SHA256.HashData(key)).TrimEnd('=');
 async Task<HostPins> Read(CancellationToken ct){if(!File.Exists(path))return new(1,new());var pins=JsonSerializer.Deserialize<HostPins>(await File.ReadAllTextAsync(path,ct))??throw new IOException("Nieprawidłowy plik zaufanych hostów.");if(pins.Version!=1||pins.Hosts==null||pins.Hosts.Any(p=>p==null||string.IsNullOrWhiteSpace(p.Host)||p.Port<1||p.Port>65535||string.IsNullOrWhiteSpace(p.Algorithm)||Convert.FromBase64String(p.Key).Length==0)||pins.Hosts.GroupBy(p=>(p.Host.ToLowerInvariant(),p.Port)).Any(g=>g.Count()!=1))throw new IOException("Nieprawidłowy plik zaufanych hostów. Połączenie zablokowane.");return pins;}
 static bool Check(HostPins pins,HostKeyRequest request,byte[] key){var pin=pins.Hosts.SingleOrDefault(p=>p.Host.Equals(request.Host,StringComparison.OrdinalIgnoreCase)&&p.Port==request.Port);if(pin==null)return false;var saved=Convert.FromBase64String(pin.Key);if(pin.Algorithm!=request.Algorithm||!CryptographicOperations.FixedTimeEquals(saved,key))throw new HostKeyMismatchException(request.Host,Fingerprint(saved),request.Fingerprint);return true;}
 public async Task VerifyAsync(string host,int port,string algorithm,byte[] key,Func<HostKeyRequest,CancellationToken,Task<bool>> confirm,CancellationToken ct){
  if(string.IsNullOrWhiteSpace(host)||port<1||port>65535||string.IsNullOrWhiteSpace(algorithm)||key.Length==0)throw new ArgumentException("Nieprawidłowe dane klucza hosta.");
  var request=new HostKeyRequest(host.ToLowerInvariant(),port,algorithm,Fingerprint(key));await gate.WaitAsync(ct);
  try{
   var pins=await Read(ct);if(Check(pins,request,key))return;
   if(!await confirm(request,ct))throw new IOException("Klucz hosta nie został zaakceptowany. Połączenie przerwane.");
   ct.ThrowIfCancellationRequested();Directory.CreateDirectory(Path.GetDirectoryName(path)!);
   using var mutex=new FileStream(path+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
   pins=await Read(ct);if(Check(pins,request,key))return;pins.Hosts.Add(new(request.Host,port,algorithm,Convert.ToBase64String(key)));
   var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";try{await File.WriteAllTextAsync(temp,JsonSerializer.Serialize(pins,new JsonSerializerOptions{WriteIndented=true}),ct);ct.ThrowIfCancellationRequested();if(File.Exists(path))File.Replace(temp,path,path+".bak");else File.Move(temp,path);}finally{if(File.Exists(temp))File.Delete(temp);}
  }finally{gate.Release();}
 }
}
