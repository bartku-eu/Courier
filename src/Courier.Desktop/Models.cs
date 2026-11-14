using System.ComponentModel;
using Courier.Core;
namespace Courier;
public class PanelState {
 public IFileEndpoint? Endpoint {get;set;}
 public SavedLocation? RemoteLocation {get;set;}
 public string Location {get;set;}="Lokalny";
 public string Path {get;set;}=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
 public Stack<string> Back {get;}=new(); public Stack<string> Forward {get;}=new();
 public IReadOnlyList<FileEntry> Entries {get;set;}=Array.Empty<FileEntry>();
 public HashSet<string> Selected {get;}=new(StringComparer.Ordinal);
 public string Filter {get;set;}=""; public string Sort {get;set;}="Name";public bool Descending {get;set;}public bool ShowHidden {get;set;}public bool Loaded {get;set;}public string? Error {get;set;}public int LoadVersion {get;set;}
 public void Navigate(string path){if(Path!=path){Back.Push(Path);Path=path;Forward.Clear();}Loaded=false;Selected.Clear();Filter="";}
 public void GoBack(){if(Back.Count>0){Forward.Push(Path);Path=Back.Pop();Loaded=false;Selected.Clear();}}
 public void GoForward(){if(Forward.Count>0){Back.Push(Path);Path=Forward.Pop();Loaded=false;Selected.Clear();}}
}
public class TabState {
 public string View {get;set;}="Files";
 public string Title {get;set;}="Start";public bool IsStart {get;set;}=true;public bool Split {get;set;}public int Active {get;set;}
 public PanelState Left {get;set;}=new();public PanelState Right {get;set;}=new();
}
public class ShellViewModel:INotifyPropertyChanged {
 public event PropertyChangedEventHandler? PropertyChanged;public List<TabState> Tabs {get;}=new(){new()};public TabState Current {get;private set;}
 public ShellViewModel(){Current=Tabs[0];}
 public void Select(TabState tab){Current=tab;PropertyChanged?.Invoke(this,new(nameof(Current)));}
 public void Add(){var tab=new TabState();Tabs.Add(tab);Select(tab);}
 public void Close(TabState tab){var index=Tabs.IndexOf(tab);Tabs.Remove(tab);if(Tabs.Count==0)Tabs.Add(new());if(Current==tab)Select(Tabs[Math.Clamp(index,0,Tabs.Count-1)]);}
 public void Open(string name){Current.View="Files";Current.IsStart=false;Current.Title=name;Current.Left.Location=name;}
 public void MoveTab(TabState tab,int destination){var source=Tabs.IndexOf(tab);if(source<0)return;Tabs.RemoveAt(source);Tabs.Insert(Math.Clamp(destination,0,Tabs.Count),tab);}
 public void ToggleSplit(){if(Current.Split&&Current.Active==1)Current.Left=Current.Right;if(Current.Split)Current.Right=new();Current.Split=!Current.Split;Current.Active=0;}
}
