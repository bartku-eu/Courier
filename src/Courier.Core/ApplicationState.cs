using System.Text.Json;
using System.Text.Json.Serialization;
namespace Courier.Core;

public enum LocationKind { Local, Sftp }
public enum AuthenticationKind { Password, PrivateKey }
public enum ThemeChoice { Dark, Light, System }
public enum ConflictPolicy { Ask, Skip, Rename, Overwrite }
public sealed record SavedLocation {
 public Guid Id { get; init; } = Guid.NewGuid();
 public string Name { get; init; } = "";
 public LocationKind Kind { get; init; }
 public bool Favorite { get; init; }
 public string LocalPath { get; init; } = "";
 public string Host { get; init; } = "";
 public int Port { get; init; } = 22;
 public string Username { get; init; } = "";
 public AuthenticationKind Authentication { get; init; }
 public string PrivateKeyPath { get; init; } = "";
 public string RemotePath { get; init; } = "";
 // Passwords and passphrases deliberately have no representation in persisted state.
 public void Validate() {
  if(Name==null||LocalPath==null||Host==null||Username==null||PrivateKeyPath==null||RemotePath==null)throw new InvalidDataException("Nieprawidłowe pola lokalizacji.");
  if(Id==Guid.Empty||string.IsNullOrWhiteSpace(Name)||Name.Length>100)throw new InvalidDataException("Nazwa lokalizacji jest wymagana (maks. 100 znaków).");
  if(!Enum.IsDefined(Kind)||!Enum.IsDefined(Authentication))throw new InvalidDataException("Nieprawidłowy typ lokalizacji lub uwierzytelniania.");
  if(Kind==LocationKind.Local) {
   if(string.IsNullOrWhiteSpace(LocalPath)||!Path.IsPathFullyQualified(LocalPath))throw new InvalidDataException("Podaj pełną ścieżkę folderu lokalnego.");
  } else {
   if(string.IsNullOrWhiteSpace(Host)||Uri.CheckHostName(Host)==UriHostNameType.Unknown||Port<1||Port>65535)throw new InvalidDataException("Podaj poprawny host/IP oraz port od 1 do 65535.");
   if(string.IsNullOrWhiteSpace(Username)||Username.Length>256)throw new InvalidDataException("Użytkownik SFTP jest wymagany.");
   if(Authentication==AuthenticationKind.PrivateKey&&(string.IsNullOrWhiteSpace(PrivateKeyPath)||!Path.IsPathFullyQualified(PrivateKeyPath)))throw new InvalidDataException("Podaj pełną ścieżkę klucza prywatnego.");
   if(RemotePath.Length>0&&!RemotePath.StartsWith('/'))throw new InvalidDataException("Folder SFTP musi być ścieżką bezwzględną zaczynającą się od /.");
  }
 }
}
public sealed record UserPreferences {
 public ThemeChoice Theme { get; init; } = ThemeChoice.Dark;
 public string Language { get; init; } = "pl";
 public bool DefaultSplit { get; init; }
 public bool ShowHidden { get; init; }
 public bool ConfirmDelete { get; init; } = true;
 public ConflictPolicy NameConflicts { get; init; } = ConflictPolicy.Ask;
}
public sealed record RecentLocation(string Path, DateTimeOffset OpenedUtc);
public sealed record ApplicationState {
 public int SchemaVersion { get; init; } = 2;
 public List<SavedLocation> Locations { get; init; } = new();
 public UserPreferences Preferences { get; init; } = new();
 public List<RecentLocation> Recent { get; init; } = new();
 public void Validate() {
  if(SchemaVersion!=2||Locations==null||Preferences==null||Recent==null)throw new InvalidDataException("Nieprawidłowa struktura ustawień Courier.");
  if(Locations.Count>10000||Recent.Count>20||Locations.Any(l=>l==null)||Locations.Select(l=>l.Id).Distinct().Count()!=Locations.Count)throw new InvalidDataException("Nieprawidłowa lista lokalizacji.");
  foreach(var location in Locations)location.Validate();
  if(!Enum.IsDefined(Preferences.Theme)||!Enum.IsDefined(Preferences.NameConflicts)||Preferences.Language is not ("pl" or "en"))throw new InvalidDataException("Nieprawidłowe preferencje.");
  if(Recent.Any(r=>r==null||string.IsNullOrWhiteSpace(r.Path)||!Path.IsPathFullyQualified(r.Path)))throw new InvalidDataException("Nieprawidłowa historia folderów.");
 }
 public ApplicationState Upsert(SavedLocation location) {
  location.Validate();var list=Locations.ToList();var i=list.FindIndex(l=>l.Id==location.Id);if(i<0)list.Add(location);else list[i]=location;
  return this with{Locations=list};
 }
 public ApplicationState Remove(Guid id)=>this with{Locations=Locations.Where(l=>l.Id!=id).ToList()};
 public ApplicationState Remember(string path,DateTimeOffset now) {
  path=LocalFileProvider.Normalize(path);
  return this with{Recent=new[]{new RecentLocation(path,now)}.Concat(Recent.Where(r=>!string.Equals(r.Path,path,LocalFileProvider.Comparison))).Take(20).ToList()};
 }
}
public sealed record StateLoadResult(ApplicationState State,string? Warning=null);
public sealed class FutureStateVersionException:IOException { public FutureStateVersionException():base("Ustawienia pochodzą z nowszej wersji Courier. Zapis został zablokowany, aby ich nie nadpisać."){} }
public sealed class StateStore {
 public string FilePath { get; }
 readonly SemaphoreSlim gate=new(1,1);
 bool recovered;
 bool blocked;
 string? observed;
 bool observedInitialized;
 public static string DefaultPath=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Courier","state.json");
 public StateStore(string filePath){FilePath=Path.GetFullPath(filePath);}
 static readonly JsonSerializerOptions Options=new(){PropertyNamingPolicy=JsonNamingPolicy.CamelCase,WriteIndented=true,Converters={new JsonStringEnumConverter()}};
 public static string Serialize(ApplicationState state){state.Validate();return JsonSerializer.Serialize(state,Options);}
 public static ApplicationState Deserialize(string json) {
  using var document=JsonDocument.Parse(json);
  var version=document.RootElement.GetProperty("schemaVersion").GetInt32();
  if(version>2)throw new FutureStateVersionException();
  if(version<1)throw new InvalidDataException("Nieobsługiwana wersja formatu ustawień.");
  var state=JsonSerializer.Deserialize<ApplicationState>(json,Options)??throw new InvalidDataException("Pusty plik ustawień.");
  // Schema 1 had saved locations/preferences, but no recently-opened folders.
  if(version==1)state=state with{SchemaVersion=2,Recent=new()};
  state.Validate();return state;
 }
 static async Task<ApplicationState> ReadAsync(string path,CancellationToken ct) {
  if(new FileInfo(path).Length>4*1024*1024)throw new InvalidDataException("Plik ustawień jest zbyt duży.");
  return Deserialize(await File.ReadAllTextAsync(path,ct));
 }
 public async Task<StateLoadResult> LoadAsync(CancellationToken ct=default) {
  await gate.WaitAsync(ct);
  try {
   observed=File.Exists(FilePath)?await File.ReadAllTextAsync(FilePath,ct):null;observedInitialized=true;
   if(!File.Exists(FilePath)){
    if(File.Exists(FilePath+".bak")){var backup=await ReadAsync(FilePath+".bak",ct);recovered=true;return new(backup,"Przywrócono ustawienia z kopii zapasowej.");}
    return new(new());
   }
   try{return new(await ReadAsync(FilePath,ct));}
   catch(FutureStateVersionException){blocked=true;throw;}
   catch(Exception e) when(e is JsonException or InvalidDataException or KeyNotFoundException or InvalidOperationException or FormatException){
    if(!File.Exists(FilePath+".bak")){blocked=true;throw new InvalidDataException("Plik ustawień jest uszkodzony. Zachowano go; zapis jest zablokowany.",e);}
    try{var backup=await ReadAsync(FilePath+".bak",ct);recovered=true;return new(backup,"Odczytano kopię zapasową. Uszkodzony plik zostanie zachowany osobno przy następnym zapisie.");}
    catch{blocked=true;throw;}
   }
  } catch(OperationCanceledException){throw;} catch{blocked=true;throw;} finally {gate.Release();}
 }
 public async Task SaveAsync(ApplicationState state,CancellationToken ct=default) {
  var payload=Serialize(state);
  await gate.WaitAsync(ct);
  string? temporary=null;
  try {
   if(blocked)throw new IOException("Zapis ustawień jest zablokowany po błędzie odczytu. Oryginalne pliki pozostawiono bez zmian.");
   var directory=Path.GetDirectoryName(FilePath)!;Directory.CreateDirectory(directory);
   using var writeLock=new FileStream(FilePath+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
   var onDisk=File.Exists(FilePath)?await File.ReadAllTextAsync(FilePath,ct):null;
   if((observedInitialized||onDisk!=null)&&onDisk!=observed)throw new IOException("Dane zmieniły się w innym oknie Courier. Uruchom aplikację ponownie przed zapisem; cudze zmiany zachowano.");
   temporary=Path.Combine(directory,".state-"+Guid.NewGuid().ToString("N")+".tmp");
   await using(var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None,4096,FileOptions.Asynchronous|FileOptions.WriteThrough)){
    await stream.WriteAsync(System.Text.Encoding.UTF8.GetBytes(payload),ct);await stream.FlushAsync(ct);stream.Flush(true);
   }
   ct.ThrowIfCancellationRequested();
   if(File.Exists(FilePath)){
    if(recovered){File.Copy(FilePath,FilePath+".corrupt-"+Guid.NewGuid().ToString("N"));File.Move(temporary,FilePath,true);}
    else {await ReadAsync(FilePath,ct);File.Replace(temporary,FilePath,FilePath+".bak");}
   }else File.Move(temporary,FilePath);
   temporary=null;recovered=false;observed=payload;observedInitialized=true;
  }finally{if(temporary!=null&&File.Exists(temporary))File.Delete(temporary);gate.Release();}
 }
}
