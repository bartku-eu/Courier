using Courier.Core;
using Courier.Infrastructure;
using Xunit;
namespace Courier.Tests;
public sealed class SftpSecurityTests:IDisposable {
 readonly string root=Path.Combine(Path.GetTempPath(),"Courier-sftp-security-"+Guid.NewGuid().ToString("N"));string Hosts=>Path.Combine(root,"hosts.json");
 public SftpSecurityTests()=>Directory.CreateDirectory(root);
 [Theory][InlineData("/a/../b//./c","/b/c")][InlineData("/../../","/")][InlineData("/home/user","/home/user")][InlineData("/file\\name","/file\\name")]public void RemotePathsArePosixAndIndependentOfWindows(string input,string expected)=>Assert.Equal(expected,RemotePath.Normalize(input));
 [Fact] public void RemoteNamesCannotEscapeParent(){Assert.Throws<IOException>(()=>RemotePath.Child("/home","../escape"));Assert.Throws<IOException>(()=>RemotePath.Normalize("C:\\Users"));Assert.Equal("/",RemotePath.Parent("/home"));Assert.Null(RemotePath.Parent("/"));}
 [Fact] public async Task FirstKeyNeedsConsentAndAcceptedKeyIsPinned(){var calls=0;var store=new KnownHostsStore(Hosts);var key=new byte[]{1,2,3};await store.VerifyAsync("EXAMPLE.test",22,"test-alg",key,(_,_)=>{calls++;return Task.FromResult(true);},default);await new KnownHostsStore(Hosts).VerifyAsync("example.test",22,"test-alg",key,(_,_)=>throw new Exception("Repeated prompt"),default);Assert.Equal(1,calls);}
 [Fact] public async Task ChangedKeyAlwaysBlocksAndNeverPromptsForAcceptance(){var store=new KnownHostsStore(Hosts);await store.VerifyAsync("host.test",22,"alg",new byte[]{1},(_,_)=>Task.FromResult(true),default);await Assert.ThrowsAsync<HostKeyMismatchException>(()=>store.VerifyAsync("host.test",22,"alg",new byte[]{2},(_,_)=>throw new Exception("Unsafe acceptance fallback"),default));}
 [Fact] public async Task DecliningFirstKeyDoesNotPersistAnything(){var store=new KnownHostsStore(Hosts);await Assert.ThrowsAsync<IOException>(()=>store.VerifyAsync("host.test",22,"alg",new byte[]{1},(_,_)=>Task.FromResult(false),default));Assert.False(File.Exists(Hosts));}
 [Fact] public async Task InvalidTrustFileIsNotTreatedAsEmpty(){await File.WriteAllTextAsync(Hosts,"corrupt");var prompted=false;await Assert.ThrowsAnyAsync<Exception>(()=>new KnownHostsStore(Hosts).VerifyAsync("host.test",22,"alg",new byte[]{1},(_,_)=>{prompted=true;return Task.FromResult(true);},default));Assert.False(prompted);Assert.Equal("corrupt",await File.ReadAllTextAsync(Hosts));}
 [Fact] public async Task PinsAreScopedToHostAndPort(){var store=new KnownHostsStore(Hosts);var count=0;Task<bool> Accept(HostKeyRequest _,CancellationToken __){count++;return Task.FromResult(true);}await store.VerifyAsync("host.test",22,"alg",new byte[]{1},Accept,default);await store.VerifyAsync("host.test",2222,"alg",new byte[]{2},Accept,default);Assert.Equal(2,count);}
 [Fact] public void CredentialIdentityChangesWhenEndpointOrUserChanges(){var location=new SavedLocation{Name="x",Kind=LocationKind.Sftp,Host="host.test",Username="user"};Assert.NotEqual(CredentialVault.Target(location),CredentialVault.Target(location with{Host="another.test"}));Assert.NotEqual(CredentialVault.Target(location),CredentialVault.Target(location with{Username="other"}));Assert.NotEqual(CredentialVault.Target(location),CredentialVault.Target(location with{Id=Guid.NewGuid()}));}
 public void Dispose(){if(Directory.Exists(root))Directory.Delete(root,true);}
}
