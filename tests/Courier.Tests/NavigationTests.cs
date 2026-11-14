using Xunit; using Courier;
public class NavigationTests {
[Fact] public void ClosingLastTabRestoresStart(){var vm=new ShellViewModel();vm.Close(vm.Current);Assert.Single(vm.Tabs);Assert.True(vm.Current.IsStart);}
[Fact] public void TabsKeepIndependentState(){var vm=new ShellViewModel();vm.Open("Debian");var first=vm.Current;vm.Add();vm.Open("Projects");Assert.Equal("Debian",first.Left.Location);Assert.NotSame(first.Left,vm.Current.Left);}
[Fact] public void PanelsHaveIndependentHistory(){var t=new TabState();t.Left.Navigate("/a");t.Right.Navigate("/b");t.Left.GoBack();Assert.Equal("/b",t.Right.Path);t.Left.GoForward();Assert.Equal("/a",t.Left.Path);}
[Fact] public void ClosingSplitKeepsActivePanel(){var vm=new ShellViewModel();vm.ToggleSplit();vm.Current.Right.Navigate("/right");vm.Current.Active=1;vm.ToggleSplit();Assert.False(vm.Current.Split);Assert.Equal("/right",vm.Current.Left.Path);}
[Fact] public void ReorderingKeepsActiveTabAndPanelState(){var vm=new ShellViewModel();var first=vm.Current;first.Left.Navigate("/kept");vm.Add();var second=vm.Current;vm.MoveTab(first,1);Assert.Same(first,vm.Tabs[1]);Assert.Same(second,vm.Current);Assert.Equal("/kept",first.Left.Path);vm.MoveTab(first,0);Assert.Same(first,vm.Tabs[0]);}
[Fact] public void PanelSelectionKeepsCaseSensitiveRemoteNamesDistinct(){var panel=new PanelState();panel.Selected.Add("/file.txt");panel.Selected.Add("/File.txt");Assert.Equal(2,panel.Selected.Count);}
}
