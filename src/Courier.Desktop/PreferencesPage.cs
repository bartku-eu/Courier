using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Courier.Core;
namespace Courier;
public partial class MainWindow {
 async Task ChangePreferencesAsync(Func<UserPreferences,UserPreferences> update){
  if(await UpdateStateAsync(s=>s with{Preferences=update(s.Preferences)},false)){ApplyPreferences();}Render();
 }
 void ClosePane(PanelState panel){
  if(operationCancellation!=null)return;var tab=vm.Current;if(!tab.Split)return;
  if(ReferenceEquals(panel,tab.Left)){
   var remaining=tab.Right;DisposePanel(tab.Left);tab.Left=remaining;tab.Right=new();tab.Active=0;tab.Split=false;
  }else if(ReferenceEquals(panel,tab.Right)){
   DisposePanel(tab.Right);tab.Right=new();tab.Active=0;tab.Split=false;
  }else return;
  tab.Title=tab.Left.RemoteLocation?.Name??(Endpoint(tab.Left).NameOf(tab.Left.Path) is {Length:>0} name?name:tab.Left.Path);
  tab.Left.Loaded=false;Render();
 }
 void ToggleSplitView(){if(operationCancellation!=null||vm.Current.Split)return;vm.ToggleSplit();vm.Current.Right.ShowHidden=appState.Preferences.ShowHidden;Render();}
 Control Settings(){
  var grid=new Grid{ColumnDefinitions=new ColumnDefinitions("170,24,*")};
  var menu=new StackPanel{Spacing=9};
  foreach(var (key,label) in new[]{("Ogólne",T("Ogólne","General")),("Wygląd",T("Wygląd","Appearance")),("Transfery",T("Transfery","Transfers")),("Połączenia",T("Połączenia","Connections")),("Skróty",T("Skróty","Shortcuts")),("O aplikacji",T("O aplikacji","About"))})menu.Children.Add(Btn(label,()=>{section=key;Render();},section==key));grid.Children.Add(menu);
  var content=new StackPanel{Spacing=18,MaxWidth=680};
  if(section is "Ogólne" or "Wygląd"){
   content.Children.Add(Text(section=="Ogólne"?T("Ogólne","General"):T("Wygląd","Appearance"),26));content.Children.Add(Text(T("Język","Language")));
   var language=new ComboBox{CornerRadius=new CornerRadius(8),ItemsSource=new[]{"Polski","English"},SelectedIndex=english?1:0,HorizontalAlignment=HorizontalAlignment.Stretch};language.SelectionChanged+=async(_,_)=>{var value=language.SelectedIndex==1?"en":"pl";await ChangePreferencesAsync(p=>p with{Language=value});};content.Children.Add(language);
   content.Children.Add(Text(T("Motyw","Theme")));var modes=new WrapPanel{Orientation=Orientation.Horizontal};foreach(var (value,label) in new[]{(ThemeChoice.Light,T("Jasny","Light")),(ThemeChoice.Dark,T("Ciemny","Dark")),(ThemeChoice.System,T("Systemowy","System"))})modes.Children.Add(Btn(label,()=>_ = ChangePreferencesAsync(p=>p with{Theme=value}),appState.Preferences.Theme==value));content.Children.Add(modes);
   var split=new ToggleSwitch{Content=T("Domyślnie dwa panele","Default split view"),IsChecked=appState.Preferences.DefaultSplit};split.IsCheckedChanged+=(_,_)=>_ = ChangePreferencesAsync(p=>p with{DefaultSplit=split.IsChecked==true});content.Children.Add(split);
   var hidden=new ToggleSwitch{Content=T("Domyślnie pokazuj ukryte pliki","Show hidden files by default"),IsChecked=appState.Preferences.ShowHidden};hidden.IsCheckedChanged+=(_,_)=>_ = ChangePreferencesAsync(p=>p with{ShowHidden=hidden.IsChecked==true});content.Children.Add(hidden);
   var confirm=new ToggleSwitch{Content=T("Potwierdzaj przenoszenie do kosza","Confirm moving to Recycle Bin"),IsChecked=appState.Preferences.ConfirmDelete};confirm.IsCheckedChanged+=async(_,_)=>{var enabled=confirm.IsChecked==true;if(!enabled&&!await ConfirmAsync(T("Wyłączyć potwierdzenie kosza?","Disable Recycle Bin confirmation?"),T("Delete będzie przenosić zaznaczone elementy do kosza bez dodatkowego pytania Courier. System może nadal pokazać własny dialog.","Delete will move selected items to the Recycle Bin without an additional Courier prompt. System dialogs may still appear."),T("Wyłącz potwierdzenie","Disable confirmation"))){confirm.IsChecked=true;return;}await ChangePreferencesAsync(p=>p with{ConfirmDelete=enabled});};content.Children.Add(confirm);
   content.Children.Add(Text(T("Konflikty nazw","Name conflicts")));var conflicts=new ComboBox{CornerRadius=new CornerRadius(8),ItemsSource=new[]{T("Pytaj za każdym razem","Ask every time"),T("Pomiń","Skip"),T("Zmień nazwę automatycznie","Rename automatically"),T("Nadpisz plik (foldery: pytaj)","Overwrite file (folders: ask)")},SelectedIndex=(int)appState.Preferences.NameConflicts,HorizontalAlignment=HorizontalAlignment.Stretch};conflicts.SelectionChanged+=async(_,_)=>{var choice=(ConflictPolicy)conflicts.SelectedIndex;if(choice==ConflictPolicy.Overwrite&&!await ConfirmAsync(T("Automatyczne nadpisywanie?","Automatic overwriting?"),T("Istniejące pliki w celu będą zastępowane bez pytania. Foldery nadal wymagają decyzji.","Existing destination files will be replaced without asking. Folders still require a choice."),T("Włącz","Enable"))){Render();return;}await ChangePreferencesAsync(p=>p with{NameConflicts=choice});};content.Children.Add(conflicts);
   var note=Text(T("Ustawienia zapisują się automatycznie. Domyślny Split i ukryte pliki dotyczą nowych widoków.","Settings save automatically. Default split and hidden-file settings apply to new views."),12,Muted);note.TextWrapping=TextWrapping.Wrap;content.Children.Add(note);
  }else if(section=="O aplikacji"){
   content.Children.Add(Text(T("O aplikacji","About"),26));content.Children.Add(Logo(80));content.Children.Add(Text("Courier",22));content.Children.Add(Text(BuildMetadata.Display,14));content.Children.Add(Text(System.Runtime.InteropServices.RuntimeInformation.OSDescription,12,Muted));var path=Text(T("Dane: ","Data: ")+stateStore.FilePath,12,Muted);path.TextWrapping=TextWrapping.Wrap;content.Children.Add(path);
  }else if(section=="Połączenia"){
   content.Children.Add(Text(T("Połączenia","Connections"),26));content.Children.Add(Btn(T("Zarządzaj lokalizacjami","Manage locations"),()=>OpenPage("Locations")));var text=Text(T("Profile SFTP obsługują logowanie hasłem i kluczem. Fingerprint jest weryfikowany przy każdym połączeniu; opcjonalne zapamiętanie sekretu korzysta z magazynu Windows.","SFTP profiles support password and key authentication. Host keys are verified on every connection; optional secret storage uses Windows Credential Manager."),14,Muted);text.TextWrapping=TextWrapping.Wrap;content.Children.Add(text);
  }else if(section=="Skróty"){
   content.Children.Add(Text(T("Skróty klawiaturowe","Keyboard shortcuts"),26));content.Children.Add(Text("Ctrl+T · "+T("nowa karta","new tab")+"\nCtrl+W · "+T("zamknij kartę","close tab")+"\nCtrl+Tab · "+T("następna karta","next tab")+"\nCtrl+C / X / V / A · "+T("operacje na zaznaczeniu","selection operations")+"\nF2 · "+T("zmiana nazwy","rename")+"\nDelete · "+T("lokalnie do kosza; SFTP — trwale z potwierdzeniem","local Recycle Bin; SFTP — permanent with confirmation")));
  }else{content.Children.Add(Text(T("Transfery","Transfers"),26));var text=Text(T("Transfery trafiają do kolejki u dołu okna. Pokazuje ona postęp, prędkość, źródło i cel. Możesz anulować pojedynczy element lub całą kolejkę. Przeciąganie między panelami zawsze kopiuje. Pliki lokalne można przeciągać do i z Eksploratora Windows; zdalne najpierw pobierz do folderu lokalnego. Nie ma pauzy ani wznawiania.","Transfers appear in the bottom queue with progress, speed, source and destination. Cancel an item or the whole queue. Dragging between panes always copies. Local files can be dragged to and from Windows Explorer; download remote files to a local folder first. Pause and resume are not supported."),14,Muted);text.TextWrapping=TextWrapping.Wrap;content.Children.Add(text);}
  var scroll=new ScrollViewer{Content=content};Grid.SetColumn(scroll,2);grid.Children.Add(scroll);return grid;
 }
}
