using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Courier.Core;
namespace Courier.Infrastructure;
public sealed class CredentialVault {
 public bool IsAvailable=>OperatingSystem.IsWindows();
 public static string Target(SavedLocation location)=>"Courier/SFTP/"+location.Id+"/"+Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{location.Host.ToLowerInvariant()}:{location.Port}|{location.Username}|{location.Authentication}|{location.PrivateKeyPath}")));
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct Credential{public uint Flags,Type;public string TargetName;public string? Comment;public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;public uint BlobSize;public IntPtr Blob;public uint Persist,AttributeCount;public IntPtr Attributes;public string? Alias;public string Username;}
 [DllImport("advapi32.dll",EntryPoint="CredReadW",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool ReadNative(string target,uint type,uint flags,out IntPtr credential);
 [DllImport("advapi32.dll",EntryPoint="CredWriteW",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool WriteNative(ref Credential credential,uint flags);
 [DllImport("advapi32.dll",EntryPoint="CredDeleteW",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool DeleteNative(string target,uint type,uint flags);
 [DllImport("advapi32.dll")]static extern void CredFree(IntPtr credential);
 void EnsureAvailable(){if(!IsAvailable)throw new PlatformNotSupportedException("Systemowy magazyn sekretów jest niedostępny. Hasło można podawać przy każdym połączeniu; nie zostanie zapisane w pliku.");}
 public string? Read(string target){EnsureAvailable();if(!ReadNative(target,1,0,out var pointer)){var error=Marshal.GetLastWin32Error();if(error==1168)return null;throw new Win32Exception(error,"Nie można odczytać systemowego magazynu sekretów.");}try{var value=Marshal.PtrToStructure<Credential>(pointer);var bytes=new byte[checked((int)value.BlobSize)];try{Marshal.Copy(value.Blob,bytes,0,bytes.Length);return Encoding.Unicode.GetString(bytes);}finally{CryptographicOperations.ZeroMemory(bytes);}}finally{CredFree(pointer);}}
 public void Save(string target,string username,string secret){EnsureAvailable();var bytes=Encoding.Unicode.GetBytes(secret);if(bytes.Length>2560)throw new IOException("Sekret jest zbyt długi dla systemowego magazynu.");var pointer=Marshal.AllocHGlobal(bytes.Length);try{Marshal.Copy(bytes,0,pointer,bytes.Length);var value=new Credential{Type=1,TargetName=target,Username=username,Blob=pointer,BlobSize=(uint)bytes.Length,Persist=2};if(!WriteNative(ref value,0))throw new Win32Exception(Marshal.GetLastWin32Error(),"Nie można zapisać sekretu w magazynie systemowym.");}finally{for(var i=0;i<bytes.Length;i++)Marshal.WriteByte(pointer,i,0);Marshal.FreeHGlobal(pointer);CryptographicOperations.ZeroMemory(bytes);}}
 public void Delete(string target){EnsureAvailable();if(!DeleteNative(target,1,0)&&Marshal.GetLastWin32Error()!=1168)throw new Win32Exception(Marshal.GetLastWin32Error(),"Nie można usunąć sekretu z magazynu systemowego.");}
}
