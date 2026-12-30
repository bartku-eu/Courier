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
 public string Title {get;set;}="Start";public bool IsStart {get;set;}=true;
 public PanelState Panel {get;set;}=new();
}
public class PaneGroup {
 public List<TabState> Tabs {get;}=new();
 public TabState Current {get;private set;}
 public double ScrollOffset {get;set;}
 public PaneGroup(bool createStart=true){if(createStart)Tabs.Add(new TabState());Current=Tabs.Count>0?Tabs[0]:new TabState();}
 public void Select(TabState tab){if(Tabs.Contains(tab))Current=tab;}
 public TabState Add(){var tab=new TabState();Tabs.Add(tab);Current=tab;return tab;}
 internal void SelectIndex(int index){if(index>=0&&index<Tabs.Count)Current=Tabs[index];else if(Tabs.Count>0)Current=Tabs[0];}
}
public class ShellViewModel:INotifyPropertyChanged {
 public event PropertyChangedEventHandler? PropertyChanged;
 public PaneGroup Left {get;private set;}=new();
 public PaneGroup? Right {get;private set;}
 public bool ActiveRight {get;private set;}
 public bool Split=>Right!=null;
 public PaneGroup ActiveGroup=>ActiveRight&&Right!=null?Right:Left;
 public TabState Current=>ActiveGroup.Current;
 public IEnumerable<TabState> AllTabs=>Right==null?Left.Tabs:Left.Tabs.Concat(Right.Tabs);
 public IReadOnlyList<TabState> ActiveTabs=>ActiveGroup.Tabs;
 void Notify()=>PropertyChanged?.Invoke(this,new(nameof(Current)));
 public PaneGroup? GroupOf(TabState tab){if(Left.Tabs.Contains(tab))return Left;if(Right?.Tabs.Contains(tab)==true)return Right;return null;}
 public PaneGroup? GroupOf(PanelState panel){if(Left.Tabs.Any(t=>ReferenceEquals(t.Panel,panel)))return Left;if(Right!=null&&Right.Tabs.Any(t=>ReferenceEquals(t.Panel,panel)))return Right;return null;}
 public TabState? TabOf(PanelState panel)=>Left.Tabs.FirstOrDefault(t=>ReferenceEquals(t.Panel,panel))??Right?.Tabs.FirstOrDefault(t=>ReferenceEquals(t.Panel,panel));
 public void SelectGroup(bool right){if(right&&Right==null)return;if(ActiveRight==right)return;ActiveRight=right;Notify();}
 public void Select(TabState tab){var group=GroupOf(tab);if(group==null)return;group.Select(tab);ActiveRight=ReferenceEquals(group,Right);Notify();}
 public TabState Add(bool right=false){var group=right&&Right!=null?Right:ActiveGroup;var tab=group.Add();ActiveRight=ReferenceEquals(group,Right);Notify();return tab;}
 public void AttachRight(PaneGroup group,bool activate=false){Right=group;if(activate)ActiveRight=true;Notify();}
 public void SplitTabToRight(TabState tab){
  if(GroupOf(tab)!=Left)return;
  Right??=new PaneGroup(false);
  var index=Left.Tabs.IndexOf(tab);var wasCurrent=ReferenceEquals(Left.Current,tab);
  Left.Tabs.RemoveAt(index);
  if(Left.Tabs.Count==0)Left.Add();else if(wasCurrent)Left.SelectIndex(index);
  Right.Tabs.Add(tab);Right.Select(tab);ActiveRight=true;Notify();
 }
 public void Close(TabState tab){
  var group=GroupOf(tab);if(group==null)return;
  var index=group.Tabs.IndexOf(tab);var wasCurrent=ReferenceEquals(group.Current,tab);
  group.Tabs.RemoveAt(index);
  if(ReferenceEquals(group,Right)){
   if(Right.Tabs.Count==0){Right=null;ActiveRight=false;}
   else if(wasCurrent)Right.SelectIndex(index);
  }else{
   if(Left.Tabs.Count==0){
    if(Right!=null){Left=Right;Right=null;ActiveRight=false;}
    else Left.Add();
   }else if(wasCurrent)Left.SelectIndex(index);
   if(Right==null)ActiveRight=false;
  }
  Notify();
 }
 public void Open(string name){var tab=Current;tab.View="Files";tab.IsStart=false;tab.Title=name;tab.Panel.Location=name;}
 public void MoveTab(TabState tab,PaneGroup target,int destination){
  var source=GroupOf(tab);if(source==null)return;
  destination=Math.Clamp(destination,0,target.Tabs.Count);
  if(ReferenceEquals(source,target)){
   var old=source.Tabs.IndexOf(tab);if(old<0)return;
   source.Tabs.RemoveAt(old);
   destination=Math.Clamp(destination,0,source.Tabs.Count);
   source.Tabs.Insert(destination,tab);
   Notify();return;
  }
  source.Tabs.RemoveAt(source.Tabs.IndexOf(tab));
  destination=Math.Clamp(destination,0,target.Tabs.Count);
  target.Tabs.Insert(destination,tab);target.Select(tab);
  ActiveRight=ReferenceEquals(target,Right);
  if(ReferenceEquals(source,Left)&&Left.Tabs.Count==0)Left.Add();
  if(ReferenceEquals(source,Right)&&Right!=null&&Right.Tabs.Count==0){Right=null;ActiveRight=false;}
  Notify();
 }
 public void MoveTab(TabState tab,int destination){var group=GroupOf(tab);if(group!=null)MoveTab(tab,group,destination);}
 public void CloseRightGroup(){if(Right==null)return;Right=null;ActiveRight=false;Notify();}
 public void PromoteRightGroup(){if(Right==null)return;Left=Right;Right=null;ActiveRight=false;Notify();}
}
