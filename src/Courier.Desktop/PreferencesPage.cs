using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Courier.Core;
namespace Courier;
public partial class MainWindow {
 const double SettingsNarrowWidth=800;
 const double SettingsNavWidth=224;
 Button? settingsActiveNavButton;
 bool restoreSettingsNavFocus;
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

 static Control Centered(Control child){
  child.HorizontalAlignment=HorizontalAlignment.Center;child.VerticalAlignment=VerticalAlignment.Center;return child;
 }
 TextBlock WrappedText(string value,double size,IBrush? color=null,FontWeight? weight=null){
  var text=Text(value,size,color,weight);text.TextWrapping=TextWrapping.Wrap;return text;
 }
 Control SettingsHeader(string title,string subtitle){
  var stack=new StackPanel{Spacing=4};
  stack.Children.Add(Text(title,22,Ink,FontWeight.SemiBold));
  stack.Children.Add(WrappedText(subtitle,13,Muted));
  return stack;
 }
 Control SettingsCardHeader(string title,string? description=null){
  var stack=new StackPanel{Spacing=4};
  stack.Children.Add(Text(title,15,Ink,FontWeight.SemiBold));
  if(description!=null)stack.Children.Add(WrappedText(description,12,Muted));
  return stack;
 }
 Border SettingsDivider()=>new(){Height=1,Background=Line};
 Border SettingsRowView(string label,string helper,Control control){
  var left=new StackPanel{Spacing=2,VerticalAlignment=VerticalAlignment.Center};
  left.Children.Add(Text(label,14,Ink,FontWeight.Medium));
  var sub=WrappedText(helper,12,Muted);sub.MaxWidth=530;left.Children.Add(sub);
  control.HorizontalAlignment=HorizontalAlignment.Left;control.VerticalAlignment=VerticalAlignment.Center;
  AutomationProperties.SetHelpText(control,helper);
  var row=new SettingsRow{StackBelowWidth=620,HorizontalSpacing=24,Children={left,control}};
  return new Border{Padding=new Thickness(0,11),Child=row};
 }
 Control SettingsInfoRow(string icon,string label,string helper){
  var grid=new Grid{ColumnDefinitions=new ColumnDefinitions("34,*"),ColumnSpacing=10};
  var badge=new Border{Width=32,Height=32,CornerRadius=new CornerRadius(UiTokens.PanelRadius),Background=TileBadge,VerticalAlignment=VerticalAlignment.Center,Child=Centered(Glyph(icon,17,Accent))};
  grid.Children.Add(badge);
  var stack=new StackPanel{Spacing=2,VerticalAlignment=VerticalAlignment.Center};
  stack.Children.Add(Text(label,14,Ink,FontWeight.Medium));
  stack.Children.Add(WrappedText(helper,12,Muted));
  Grid.SetColumn(stack,1);grid.Children.Add(stack);
  return new Border{Padding=new Thickness(0,11),Child=grid};
 }
 ComboBox SettingsCombo(string accessibleName,string[] items,int selectedIndex,double width,Action<int>? changed){
  var combo=new ComboBox{ItemsSource=items,SelectedIndex=selectedIndex,Width=width,Height=36,MinHeight=36,
   CornerRadius=new CornerRadius(UiTokens.PanelRadius),Background=PageSurface,Foreground=Ink,BorderBrush=Line,BorderThickness=new Thickness(1),
   Padding=new Thickness(12,0,10,0),FontSize=13,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center};
  AutomationProperties.SetName(combo,accessibleName);
  if(changed!=null)combo.SelectionChanged+=(_,_)=>{if(combo.SelectedIndex>=0)changed(combo.SelectedIndex);};
  return combo;
 }
 SettingsSwitch SettingsToggle(string name,string accessibleName,string helper,bool initial,Func<bool,Task> changed){
  var sw=new SettingsSwitch{Name=name,IsChecked=initial,OnBrush=Accent,OffBrush=PageSurface,TrackBorder=Line,TrackHover=IconInk,KnobOn=Brushes.White,KnobOff=Muted,FocusRing=Ink};
  AutomationProperties.SetName(sw,accessibleName);AutomationProperties.SetHelpText(sw,helper);
  sw.PropertyChanged+=(_,e)=>{if(e.Property==ToggleButton.IsCheckedProperty)_=changed(sw.IsChecked==true);};
  return sw;
 }
 Button SettingsActionButton(string label,string icon,Action action){
  var content=new StackPanel{Orientation=Orientation.Horizontal,Spacing=6,VerticalAlignment=VerticalAlignment.Center};
  content.Children.Add(Glyph(icon,15,Accent));content.Children.Add(Text(label,13,Accent,FontWeight.SemiBold));
  var button=new Button{Content=content,Height=36,MinHeight=36,Padding=new Thickness(12,0),Background=Brushes.Transparent,BorderThickness=new Thickness(0),HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center,HorizontalContentAlignment=HorizontalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center,Cursor=new Cursor(StandardCursorType.Hand)};
  AutomationProperties.SetName(button,label);ToolTip.SetTip(button,label);
  button.Template=new FuncControlTemplate<Button>((owner,_)=>{
   var surface=new Border{CornerRadius=new CornerRadius(UiTokens.PanelRadius),BorderThickness=new Thickness(1),Padding=owner.Padding,Child=new ContentPresenter{Content=owner.Content,HorizontalContentAlignment=HorizontalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center}};
   void Update(){
    surface.Opacity=owner.IsEnabled?1:.4;
    surface.Background=owner.IsPressed?SoftHover:owner.IsPointerOver?SoftHover:TileBadge;
    surface.BorderBrush=owner.IsFocused?Ink:Accent;
   }
   owner.PropertyChanged+=(_,e)=>{if(e.Property==IsPointerOverProperty||e.Property==IsFocusedProperty||e.Property?.Name=="IsPressed")Update();};
   Update();return surface;
  });
  button.Click+=(_,_)=>action();return button;
 }
 Border KeyCap(string label)=>new(){
  MinWidth=26,Height=26,CornerRadius=new CornerRadius(UiTokens.PanelRadius),Background=PageSurface,BorderBrush=Line,BorderThickness=new Thickness(1),Padding=new Thickness(5,0),
  Child=new TextBlock{Text=label,FontSize=11.5,Foreground=Ink,FontFamily=new FontFamily("Cascadia Mono,DejaVu Sans Mono"),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}
 };
 Control KeySequence(params string[][] groups){
  var row=new StackPanel{Orientation=Orientation.Horizontal,Spacing=3,VerticalAlignment=VerticalAlignment.Center};
  for(var g=0;g<groups.Length;g++){
   if(g>0)row.Children.Add(Text("/",12,Muted));
   var group=new StackPanel{Orientation=Orientation.Horizontal,Spacing=3};
   for(var i=0;i<groups[g].Length;i++){
    if(i>0)group.Children.Add(Text("+",12,Muted));
    group.Children.Add(KeyCap(groups[g][i]));
   }
   row.Children.Add(group);
  }
  return row;
 }
 Border ShortcutRow(Control keys,string description){
  var text=WrappedText(description,13,Ink);text.MaxWidth=420;
  var row=new SettingsRow{StackBelowWidth=700,HorizontalSpacing=14,LeftWidth=372,RightAligned=false,Children={keys,text}};
  return new Border{Padding=new Thickness(0,11),Child=row};
 }
 IBrush PreviewBrush(string hex)=>Brush.Parse(hex);
 Control MiniWindow(bool dark){
  IBrush page=PreviewBrush(dark?"#101824":"#F5F9FF"),title=PreviewBrush(dark?"#162131":"#EEF4FC"),strip=PreviewBrush(dark?"#131D2D":"#E8F0FB"),surface=PreviewBrush(dark?"#1B222D":"#FFFFFF"),line=PreviewBrush(dark?"#30394A":"#E1E5F1"),accent=PreviewBrush("#218BEE");
  var root=new Grid{RowDefinitions=new RowDefinitions("12,9,*"),Background=page};
  root.Children.Add(new Border{Background=title});
  var stripBorder=new Border{Background=strip,BorderBrush=line,BorderThickness=new Thickness(0,0,0,1)};
  var stripGrid=new Grid{ColumnDefinitions=new ColumnDefinitions("32,*")};
  var activeTab=new Border{Background=page,Margin=new Thickness(5,0,0,0),BorderBrush=line,BorderThickness=new Thickness(1,1,1,0),Child=new Border{Height=2,Background=accent,VerticalAlignment=VerticalAlignment.Bottom}};
  stripGrid.Children.Add(activeTab);stripBorder.Child=stripGrid;Grid.SetRow(stripBorder,1);root.Children.Add(stripBorder);
  Border MiniCard(){
   var inner=new StackPanel{Spacing=3,Margin=new Thickness(5,4,5,4)};
   inner.Children.Add(new Border{Width=16,Height=2,Background=accent,HorizontalAlignment=HorizontalAlignment.Left});
   inner.Children.Add(new Border{Width=26,Height=2,Background=line,HorizontalAlignment=HorizontalAlignment.Left});
   return new Border{Background=surface,BorderBrush=line,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(1),Child=inner};
  }
  var body=new Grid{Margin=new Thickness(8,7,8,0),ColumnDefinitions=new ColumnDefinitions("*,*"),ColumnSpacing=6};
  body.Children.Add(MiniCard());var second=MiniCard();Grid.SetColumn(second,1);body.Children.Add(second);Grid.SetRow(body,2);root.Children.Add(body);
  return root;
 }
 Control ThemePreview(ThemeChoice choice){
  var border=new Border{Height=72,CornerRadius=new CornerRadius(0),ClipToBounds=true,BorderThickness=new Thickness(1)};
  if(choice==ThemeChoice.System){
   border.BorderBrush=Line;
   var split=new Grid{ColumnDefinitions=new ColumnDefinitions("*,*")};
   split.Children.Add(MiniWindow(true));var right=MiniWindow(false);Grid.SetColumn(right,1);split.Children.Add(right);border.Child=split;
  }else{
   border.BorderBrush=PreviewBrush(choice==ThemeChoice.Light?"#E1E5F1":"#30394A");
   border.Child=MiniWindow(choice!=ThemeChoice.Light);
  }
  return border;
 }
 Button ThemeTile(ThemeChoice choice,string title,string caption,bool selected){
  var stack=new StackPanel{Spacing=8};
  stack.Children.Add(ThemePreview(choice));
  var labelRow=new Grid{ColumnDefinitions=new ColumnDefinitions("*,Auto")};
  labelRow.Children.Add(Text(title,14,Ink,FontWeight.SemiBold));
  if(selected){
   var badge=new Border{Width=20,Height=20,CornerRadius=new CornerRadius(UiTokens.PanelRadius),Background=Accent,Child=Centered(Glyph("check",12,Brushes.White))};
   Grid.SetColumn(badge,1);labelRow.Children.Add(badge);
  }else{
   var empty=new Border{Width=20,Height=20,CornerRadius=new CornerRadius(UiTokens.PanelRadius),BorderBrush=Line,BorderThickness=new Thickness(1)};
   Grid.SetColumn(empty,1);labelRow.Children.Add(empty);
  }
  stack.Children.Add(labelRow);stack.Children.Add(WrappedText(caption,12,Muted));
  var button=new Button{Name="Theme"+choice,Content=stack,Height=double.NaN,MinHeight=0,Padding=new Thickness(12),Background=Brushes.Transparent,BorderThickness=new Thickness(0),HorizontalAlignment=HorizontalAlignment.Stretch,VerticalAlignment=VerticalAlignment.Stretch,HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Stretch,Cursor=new Cursor(StandardCursorType.Hand)};
  AutomationProperties.SetName(button,T("Motyw: ","Theme: ")+title);AutomationProperties.SetHelpText(button,caption);
  button.Template=new FuncControlTemplate<Button>((owner,_)=>{
   var surface=new Border{CornerRadius=new CornerRadius(UiTokens.PanelRadius),Padding=owner.Padding,Child=new ContentPresenter{Content=owner.Content,HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Stretch}};
   void Update(){
    surface.Opacity=owner.IsEnabled?1:.4;
    if(selected){
     surface.Background=Surface;surface.BorderBrush=Accent;surface.BorderThickness=new Thickness(2);
    }else{
     surface.Background=owner.IsPressed||owner.IsPointerOver?SoftHover:PageSurface;
     surface.BorderBrush=owner.IsFocused||owner.IsPointerOver?Accent:Line;
     surface.BorderThickness=new Thickness(owner.IsFocused?2:1);
    }
   }
   Update();return surface;
  });
  button.Click+=(_,_)=>{if(appState.Preferences.Theme==choice)return;_=ChangePreferencesAsync(p=>p with{Theme=choice});};
  return button;
 }
 async Task ChangeConflictPreferenceAsync(int index){
  var choice=(ConflictPolicy)index;
  if(appState.Preferences.NameConflicts==choice)return;
  if(choice==ConflictPolicy.Overwrite&&!await ConfirmAsync(T("Automatyczne nadpisywanie?","Automatic overwriting?"),T("Istniejące pliki w celu będą zastępowane bez pytania. Foldery nadal wymagają decyzji.","Existing destination files will be replaced without asking. Folders still require a choice."),T("Włącz","Enable"))){Render();return;}
  await ChangePreferencesAsync(p=>p with{NameConflicts=choice});
 }
 Button NavButton(string key,string icon,string label){
  var active=section==key;
  var grid=new Grid{ColumnDefinitions=new ColumnDefinitions("3,18,*"),ColumnSpacing=8,Margin=new Thickness(0,0,10,0)};
  if(active)grid.Children.Add(new Border{Width=3,Height=20,CornerRadius=new CornerRadius(1.5),Background=Accent,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center});
  var glyph=Glyph(icon,17,active?Accent:IconInk);Grid.SetColumn(glyph,1);grid.Children.Add(glyph);
  var text=Text(label,13.5,active?Accent:Ink,active?FontWeight.SemiBold:FontWeight.Normal);Grid.SetColumn(text,2);grid.Children.Add(text);
  var button=new Button{Name="SettingsNav"+key,Content=grid,Height=42,MinHeight=42,Padding=new Thickness(0),Background=Brushes.Transparent,BorderThickness=new Thickness(0),HorizontalAlignment=HorizontalAlignment.Stretch,VerticalAlignment=VerticalAlignment.Center,HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Center,Cursor=new Cursor(StandardCursorType.Hand)};
  AutomationProperties.SetName(button,label);
  button.Template=new FuncControlTemplate<Button>((owner,_)=>{
   var surface=new Border{CornerRadius=new CornerRadius(UiTokens.PanelRadius),BorderThickness=new Thickness(1),Padding=owner.Padding,Child=new ContentPresenter{Content=owner.Content,HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Center}};
   void Update(){
    surface.Background=active?TileBadge:owner.IsPressed?SoftHover:owner.IsPointerOver?SoftHover:Brushes.Transparent;
    surface.BorderBrush=owner.IsFocused?Accent:Brushes.Transparent;
    surface.Opacity=owner.IsEnabled?1:.4;
   }
   owner.PropertyChanged+=(_,e)=>{if(e.Property==IsPointerOverProperty||e.Property==IsFocusedProperty||e.Property?.Name=="IsPressed")Update();};
   Update();return surface;
  });
  button.Click+=(_,_)=>{
   if(section==key)return;
   section=key;restoreSettingsNavFocus=true;Render();
   Dispatcher.UIThread.Post(()=>{if(restoreSettingsNavFocus){restoreSettingsNavFocus=false;settingsActiveNavButton?.Focus();}});
  };
  if(active)settingsActiveNavButton=button;
  return button;
 }
 void BuildSettingsGeneral(StackPanel content){
  content.Children.Add(SettingsHeader(T("Ogólne","General"),T("Język, zachowanie aplikacji i obsługa plików.","Language, application behaviour and file handling.")));
  var language=new StackPanel{Spacing=0};
  language.Children.Add(SettingsCardHeader(T("Język","Language")));
  var languageCombo=SettingsCombo(T("Język interfejsu","Interface language"),new[]{"Polski","English"},english?1:0,220,index=>{
   var value=index==1?"en":"pl";if(appState.Preferences.Language==value)return;_=ChangePreferencesAsync(p=>p with{Language=value});
  });
  language.Children.Add(SettingsRowView(T("Język interfejsu","Interface language"),T("Zmiana języka od razu aktualizuje cały interfejs.","Changing the language updates the whole interface immediately."),languageCombo));
  content.Children.Add(Card(language));

  var behaviour=new StackPanel{Spacing=0};
  behaviour.Children.Add(SettingsCardHeader(T("Zachowanie","Behaviour")));
  var splitToggle=SettingsToggle("SettingsDefaultSplit",T("Domyślnie dwa panele","Default split view"),T("Nowe widoki otwierają się z podziałem na dwa panele.","New views open with two side-by-side panes."),appState.Preferences.DefaultSplit,value=>{
   if(appState.Preferences.DefaultSplit==value)return Task.CompletedTask;return ChangePreferencesAsync(p=>p with{DefaultSplit=value});
  });
  behaviour.Children.Add(SettingsRowView(T("Domyślnie dwa panele","Default split view"),T("Nowe widoki otwierają się z podziałem na dwa panele.","New views open with two side-by-side panes."),splitToggle));
  behaviour.Children.Add(SettingsDivider());
  var hiddenToggle=SettingsToggle("SettingsShowHidden",T("Domyślnie pokazuj ukryte pliki","Show hidden files by default"),T("Ukryte pliki i foldery są widoczne w nowych widokach.","Hidden files and folders are visible in new views."),appState.Preferences.ShowHidden,value=>{
   if(appState.Preferences.ShowHidden==value)return Task.CompletedTask;return ChangePreferencesAsync(p=>p with{ShowHidden=value});
  });
  behaviour.Children.Add(SettingsRowView(T("Domyślnie pokazuj ukryte pliki","Show hidden files by default"),T("Ukryte pliki i foldery są widoczne w nowych widokach.","Hidden files and folders are visible in new views."),hiddenToggle));
  behaviour.Children.Add(SettingsDivider());
  SettingsSwitch? confirmToggle=null;
  confirmToggle=SettingsToggle("SettingsConfirmDelete",T("Potwierdzaj przenoszenie do kosza","Confirm moving to Recycle Bin"),T("Courier pyta przed przeniesieniem zaznaczonych elementów do Kosza.","Courier asks before moving selected items to the Recycle Bin."),appState.Preferences.ConfirmDelete,async enabled=>{
   if(appState.Preferences.ConfirmDelete==enabled)return;
   if(!enabled&&!await ConfirmAsync(T("Wyłączyć potwierdzenie kosza?","Disable Recycle Bin confirmation?"),T("Delete będzie przenosić zaznaczone elementy do kosza bez dodatkowego pytania Courier. System może nadal pokazać własny dialog.","Delete will move selected items to the Recycle Bin without an additional Courier prompt. System dialogs may still appear."),T("Wyłącz potwierdzenie","Disable confirmation"))){if(confirmToggle!=null)confirmToggle.IsChecked=true;return;}
   await ChangePreferencesAsync(p=>p with{ConfirmDelete=enabled});
  });
  behaviour.Children.Add(SettingsRowView(T("Potwierdzaj przenoszenie do kosza","Confirm moving to Recycle Bin"),T("Courier pyta przed przeniesieniem zaznaczonych elementów do Kosza.","Courier asks before moving selected items to the Recycle Bin."),confirmToggle));
  content.Children.Add(Card(behaviour));

  var conflicts=new StackPanel{Spacing=0};
  conflicts.Children.Add(SettingsCardHeader(T("Konflikty nazw","Name conflicts")));
  var conflictCombo=SettingsCombo(T("Akcja przy istniejącym pliku","Action for an existing file"),new[]{T("Pytaj za każdym razem","Ask every time"),T("Pomiń","Skip"),T("Zmień nazwę automatycznie","Rename automatically"),T("Nadpisz plik (foldery: pytaj)","Overwrite file (folders: ask)")},(int)appState.Preferences.NameConflicts,280,index=>_=ChangeConflictPreferenceAsync(index));
  conflicts.Children.Add(SettingsRowView(T("Akcja przy istniejącym pliku","Action for an existing file"),T("Zachowanie przy kolizji nazw podczas kopiowania i przenoszenia. Foldery zawsze wymagają decyzji.","Behaviour when names collide during copy and move. Folders always require a choice."),conflictCombo));
  content.Children.Add(Card(conflicts));
  content.Children.Add(SettingsNote("info",T("Ustawienia zapisują się automatycznie. Zmiana języka i motywu działa natychmiast.","Settings save automatically. Language and theme changes apply immediately.")));
 }
 void BuildSettingsAppearance(StackPanel content){
  content.Children.Add(SettingsHeader(T("Wygląd","Appearance"),T("Motyw aplikacji. Zmiana jest stosowana od razu.","Application theme. Changes apply immediately.")));
  var stack=new StackPanel{Spacing=12};
  stack.Children.Add(SettingsCardHeader(T("Motyw","Theme"),T("Wybierz jasny, ciemny lub automatyczny motyw zgodny z ustawieniem systemu Windows.","Choose a light, dark or automatic theme that follows the Windows setting.")));
  var tiles=new ResponsiveGrid{MinColumnWidth=220,MaxColumnWidth=400,ColumnSpacing=12,RowSpacing=12,MaxColumns=3};
  tiles.Children.Add(ThemeTile(ThemeChoice.Dark,T("Ciemny","Dark"),T("Ciemne tło i powierzchnie","Dark background and surfaces"),appState.Preferences.Theme==ThemeChoice.Dark));
  tiles.Children.Add(ThemeTile(ThemeChoice.Light,T("Jasny","Light"),T("Jasne tło i powierzchnie","Light background and surfaces"),appState.Preferences.Theme==ThemeChoice.Light));
  tiles.Children.Add(ThemeTile(ThemeChoice.System,T("Systemowy","System"),T("Zgodny z ustawieniem Windows","Follows the Windows setting"),appState.Preferences.Theme==ThemeChoice.System));
  stack.Children.Add(tiles);
  content.Children.Add(Card(stack));
  content.Children.Add(SettingsNote("info",T("Motyw systemowy podąża za ustawieniem Windows i zmienia się bez restartu aplikacji.","The system theme follows the Windows setting and changes without restarting the application.")));
 }
 void BuildSettingsTransfers(StackPanel content){
  content.Children.Add(SettingsHeader(T("Transfery","Transfers"),T("Kolejka, postęp i zasady kopiowania.","Queue, progress and copying rules.")));
  var queue=new StackPanel{Spacing=0};
  queue.Children.Add(SettingsCardHeader(T("Kolejka transferów","Transfer queue")));
  queue.Children.Add(SettingsInfoRow("transfer",T("Postęp i prędkość","Progress and speed"),T("Transfery trafiają do kolejki u dołu okna. Pokazuje ona postęp, prędkość, źródło i cel.","Transfers go to the queue at the bottom of the window. It shows progress, speed, source and destination.")));
  queue.Children.Add(SettingsDivider());
  queue.Children.Add(SettingsInfoRow("close",T("Anulowanie","Cancelling"),T("Możesz anulować pojedynczy element lub całą kolejkę.","You can cancel a single item or the whole queue.")));
  content.Children.Add(Card(queue));
  var copying=new StackPanel{Spacing=0};
  copying.Children.Add(SettingsCardHeader(T("Kopiowanie i przeciąganie","Copying and dragging")));
  copying.Children.Add(SettingsInfoRow("copy",T("Przeciąganie zawsze kopiuje","Dragging always copies"),T("Przeciąganie między panelami zawsze kopiuje pliki.","Dragging between panes always copies files.")));
  copying.Children.Add(SettingsDivider());
  copying.Children.Add(SettingsInfoRow("folder",T("Eksplorator Windows","Windows Explorer"),T("Pliki lokalne można przeciągać do i z Eksploratora Windows; zdalne najpierw pobierz do folderu lokalnego.","Local files can be dragged to and from Windows Explorer; download remote files to a local folder first.")));
  content.Children.Add(Card(copying));
  var limits=new StackPanel{Spacing=0};
  limits.Children.Add(SettingsCardHeader(T("Ograniczenia","Limitations")));
  limits.Children.Add(SettingsInfoRow("info",T("Brak pauzy i wznawiania","No pause or resume"),T("Nie ma pauzy ani wznawiania transferu.","Pause and resume are not supported.")));
  content.Children.Add(Card(limits));
 }
 void BuildSettingsConnections(StackPanel content){
  content.Children.Add(SettingsHeader(T("Połączenia","Connections"),T("Zapisane lokalizacje i bezpieczeństwo połączeń SFTP.","Saved locations and SFTP connection security.")));
  var locations=new StackPanel{Spacing=0};
  locations.Children.Add(SettingsCardHeader(T("Lokalizacje i profile","Locations and profiles"),T("Zapisane foldery lokalne oraz profile SFTP z nazwą, hostem i folderem początkowym.","Saved local folders and SFTP profiles with a name, host and starting folder.")));
  var hint=new Grid{ColumnDefinitions=new ColumnDefinitions("34,*"),ColumnSpacing=10,VerticalAlignment=VerticalAlignment.Center};
  hint.Children.Add(new Border{Width=34,Height=34,CornerRadius=new CornerRadius(UiTokens.PanelRadius),Background=TileBadge,Child=Centered(Glyph("folder",18,Accent))});
  var hintText=WrappedText(T("Zarządzaj listą ulubionych i ostatnio otwieranych folderów.","Manage favourite and recently opened folders."),12,Muted);
  Grid.SetColumn(hintText,1);hint.Children.Add(hintText);
  var actionRow=new SettingsRow{StackBelowWidth=620,HorizontalSpacing=16,Children={hint,SettingsActionButton(T("Zarządzaj lokalizacjami","Manage locations"),"folder",()=>OpenPage("Locations"))}};
  actionRow.Margin=new Thickness(0,12,0,0);
  locations.Children.Add(actionRow);
  content.Children.Add(Card(locations));

  var security=new StackPanel{Spacing=0};
  security.Children.Add(SettingsCardHeader(T("Bezpieczeństwo SFTP","SFTP security"),T("Profile SFTP obsługują logowanie hasłem i kluczem. Fingerprint jest weryfikowany przy każdym połączeniu.","SFTP profiles support password and key authentication. Host keys are verified on every connection.")));
  security.Children.Add(SettingsDivider());
  security.Children.Add(SettingsInfoRow("shield",T("Weryfikacja klucza hosta","Host key verification"),T("Fingerprint jest sprawdzany przy każdym połączeniu (TOFU z zapamiętaniem klucza).","The fingerprint is checked on every connection (TOFU with key pinning).")));
  security.Children.Add(SettingsDivider());
  security.Children.Add(SettingsInfoRow("eye",T("Zapamiętane sekrety","Saved secrets"),T("Opcjonalne zapamiętanie hasła lub passphrase korzysta z magazynu Windows (Menedżer poświadczeń).","Optional password or passphrase storage uses the Windows vault (Credential Manager).")));
  content.Children.Add(Card(security));
  content.Children.Add(SettingsNote("info",T("Profile i sekrety są zarządzane oddzielnie dla każdej lokalizacji.","Profiles and secrets are managed separately for each location.")));
 }
 void BuildSettingsShortcuts(StackPanel content){
  content.Children.Add(SettingsHeader(T("Skróty klawiaturowe","Keyboard shortcuts"),T("Skróty dostępne w oknie Courier.","Shortcuts available in the Courier window.")));
  var cards=new StackPanel{Spacing=0};
  cards.Children.Add(SettingsCardHeader(T("Karty","Tabs")));
  cards.Children.Add(ShortcutRow(KeySequence(new[]{"Ctrl","T"}),T("Otwórz nową kartę","Open a new tab")));
  cards.Children.Add(SettingsDivider());
  cards.Children.Add(ShortcutRow(KeySequence(new[]{"Ctrl","W"}),T("Zamknij bieżącą kartę","Close the current tab")));
  cards.Children.Add(SettingsDivider());
  cards.Children.Add(ShortcutRow(KeySequence(new[]{"Ctrl","Tab"}),T("Przejdź do następnej karty","Switch to the next tab")));
  content.Children.Add(Card(cards));
  var files=new StackPanel{Spacing=0};
  files.Children.Add(SettingsCardHeader(T("Pliki i zaznaczenie","Files and selection")));
  files.Children.Add(ShortcutRow(KeySequence(new[]{"Ctrl","C"},new[]{"Ctrl","X"},new[]{"Ctrl","V"},new[]{"Ctrl","A"}),T("Kopiuj, wytnij, wklej lub zaznacz wszystko","Copy, cut, paste or select all")));
  files.Children.Add(SettingsDivider());
  files.Children.Add(ShortcutRow(KeySequence(new[]{"F2"}),T("Zmień nazwę zaznaczonego elementu","Rename the selected item")));
  files.Children.Add(SettingsDivider());
  files.Children.Add(ShortcutRow(KeySequence(new[]{"Delete"}),T("Lokalnie: przenieś do Kosza. SFTP: usuń trwale (z potwierdzeniem).","Local: move to Recycle Bin. SFTP: delete permanently (with confirmation).")));
  content.Children.Add(Card(files));
  content.Children.Add(SettingsNote("info",T("Skróty działają w aktywnym oknie Courier i nie zmieniają skrótów systemowych.","Shortcuts work in the active Courier window and do not change system shortcuts.")));
 }
 void BuildSettingsAbout(StackPanel content){
  content.Children.Add(SettingsHeader(T("O aplikacji","About"),T("Informacje o wersji i danych aplikacji.","Version and application data information.")));
  var hero=new Grid{ColumnDefinitions=new ColumnDefinitions("Auto,*"),ColumnSpacing=16};
  var logo=Logo(56);logo.VerticalAlignment=VerticalAlignment.Center;hero.Children.Add(logo);
  var info=new StackPanel{Spacing=4,VerticalAlignment=VerticalAlignment.Center};
  info.Children.Add(Text("Courier",20,Ink,FontWeight.SemiBold));
  info.Children.Add(Text(T("Menedżer plików dwupanelowy","Dual-pane file manager"),13,Muted));
  var badge=new Border{Background=TileBadge,CornerRadius=new CornerRadius(UiTokens.PanelRadius),Padding=new Thickness(8,3),HorizontalAlignment=HorizontalAlignment.Left,Child=Text(BuildMetadata.Display,12,Accent,FontWeight.SemiBold)};
  info.Children.Add(badge);Grid.SetColumn(info,1);hero.Children.Add(info);
  content.Children.Add(Card(hero));
  var details=new StackPanel{Spacing=0};
  details.Children.Add(SettingsCardHeader(T("Informacje","Information")));
  details.Children.Add(AboutRow(T("Wersja","Version"),BuildMetadata.Display));
  details.Children.Add(SettingsDivider());
  details.Children.Add(AboutRow(T("System","System"),System.Runtime.InteropServices.RuntimeInformation.OSDescription));
  details.Children.Add(SettingsDivider());
  details.Children.Add(AboutRow(T("Dane aplikacji","Application data"),stateStore.FilePath));
  content.Children.Add(Card(details));
  content.Children.Add(SettingsNote("info",T("Ustawienia, ulubione i ostatnio otwierane foldery są zapisywane lokalnie.","Settings, favourites and recently opened folders are stored locally.")));
 }
 Control AboutRow(string label,string value){
  var grid=new Grid{ColumnDefinitions=new ColumnDefinitions("170,*"),ColumnSpacing=16};
  grid.Children.Add(Text(label,13,Muted));
  var text=WrappedText(value,13,Ink);Grid.SetColumn(text,1);grid.Children.Add(text);
  return new Border{Padding=new Thickness(0,11),Child=grid};
 }
 Control SettingsNote(string icon,string text){
  var row=new StackPanel{Orientation=Orientation.Horizontal,Spacing=6,Margin=new Thickness(2,0,0,0)};
  row.Children.Add(Glyph(icon,14,Muted));
  row.Children.Add(WrappedText(text,12,Muted));
  return row;
 }
 Control Settings(){
  settingsActiveNavButton=null;
  var root=new Grid{Name="SettingsLayout",Margin=new Thickness(15),Background=PageSurface};
  var navBorder=Card(new StackPanel(),new Thickness(8));
  navBorder.Name="SettingsNav";navBorder.Width=SettingsNavWidth;navBorder.HorizontalAlignment=HorizontalAlignment.Left;navBorder.VerticalAlignment=VerticalAlignment.Top;
  var contentStack=new StackPanel{Spacing=14};
  switch(section){
   case "Wygląd":BuildSettingsAppearance(contentStack);break;
   case "Transfery":BuildSettingsTransfers(contentStack);break;
   case "Połączenia":BuildSettingsConnections(contentStack);break;
   case "Skróty":BuildSettingsShortcuts(contentStack);break;
   case "O aplikacji":BuildSettingsAbout(contentStack);break;
   default:BuildSettingsGeneral(contentStack);break;
  }
  var scroll=new ScrollViewer{Name="SettingsContent",Content=contentStack,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
  root.Children.Add(navBorder);root.Children.Add(scroll);
  var navButtons=new List<Button>{
   NavButton("Ogólne","sliders",T("Ogólne","General")),
   NavButton("Wygląd","sun",T("Wygląd","Appearance")),
   NavButton("Transfery","transfer",T("Transfery","Transfers")),
   NavButton("Połączenia","server",T("Połączenia","Connections")),
   NavButton("Skróty","keyboard",T("Skróty","Shortcuts")),
   NavButton("O aplikacji","info",T("O aplikacji","About"))
  };
  bool? narrowState=null;
  void ApplyLayout(double width){
   var narrow=width<SettingsNarrowWidth;
   if(narrowState==narrow)return;
   narrowState=narrow;
   if(navBorder.Child is Panel oldPanel)oldPanel.Children.Clear();
   if(narrow){
    root.ColumnDefinitions=new ColumnDefinitions("*");
    root.RowDefinitions=new RowDefinitions("Auto,14,*");
    navBorder.Width=double.NaN;navBorder.HorizontalAlignment=HorizontalAlignment.Stretch;navBorder.VerticalAlignment=VerticalAlignment.Top;
    Grid.SetRow(navBorder,0);Grid.SetColumn(navBorder,0);Grid.SetRow(scroll,1);Grid.SetColumn(scroll,0);
    var wrap=new WrapPanel{Orientation=Orientation.Horizontal};
    foreach(var item in navButtons){item.Margin=new Thickness(0,0,4,4);item.HorizontalAlignment=HorizontalAlignment.Left;wrap.Children.Add(item);}
    navBorder.Child=wrap;
   }else{
    root.ColumnDefinitions=new ColumnDefinitions($"{SettingsNavWidth},18,*");
    root.RowDefinitions=new RowDefinitions("*");
    navBorder.Width=SettingsNavWidth;navBorder.HorizontalAlignment=HorizontalAlignment.Left;navBorder.VerticalAlignment=VerticalAlignment.Top;
    Grid.SetRow(navBorder,0);Grid.SetColumn(navBorder,0);Grid.SetRow(scroll,0);Grid.SetColumn(scroll,2);
    var stack=new StackPanel{Spacing=2};
    for(var i=0;i<navButtons.Count;i++){
     if(i==navButtons.Count-1)stack.Children.Add(new Border{Height=1,Background=Line,Margin=new Thickness(6)});
     var item=navButtons[i];item.Margin=new Thickness(0);item.HorizontalAlignment=HorizontalAlignment.Stretch;stack.Children.Add(item);
    }
    navBorder.Child=stack;
   }
  }
  root.SizeChanged+=(_,e)=>{if(e.NewSize.Width>0)ApplyLayout(e.NewSize.Width);};
  ApplyLayout(Bounds.Width>0?Math.Max(0,Bounds.Width-30):1090);
  return root;
 }
}
