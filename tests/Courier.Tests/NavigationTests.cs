using Xunit; using Courier;
public class NavigationTests {
[Fact] public void ClosingLastTabRestoresStart(){var vm=new ShellViewModel();vm.Close(vm.Current);Assert.Single(vm.Left.Tabs);Assert.True(vm.Current.IsStart);}
[Fact] public void TabsKeepIndependentState(){var vm=new ShellViewModel();vm.Open("Debian");var first=vm.Current;vm.Add();vm.Open("Projects");Assert.Equal("Debian",first.Panel.Location);Assert.NotSame(first.Panel,vm.Current.Panel);}
[Fact] public void PanelsHaveIndependentHistory(){var left=new PanelState();var right=new PanelState();left.Navigate("/a");right.Navigate("/b");left.GoBack();Assert.Equal("/b",right.Path);left.GoForward();Assert.Equal("/a",left.Path);}
[Fact] public void PanelSelectionKeepsCaseSensitiveRemoteNamesDistinct(){var panel=new PanelState();panel.Selected.Add("/file.txt");panel.Selected.Add("/File.txt");Assert.Equal(2,panel.Selected.Count);}
[Fact] public void ReorderingKeepsActiveTabAndPanelState(){var vm=new ShellViewModel();var first=vm.Current;first.Panel.Navigate("/kept");vm.Add();var second=vm.Current;vm.MoveTab(first,1);Assert.Same(first,vm.Left.Tabs[1]);Assert.Same(second,vm.Current);Assert.Equal("/kept",first.Panel.Path);vm.MoveTab(first,0);Assert.Same(first,vm.Left.Tabs[0]);}
[Fact] public void SplittingTabCreatesRightGroupWithItsOwnTabs(){
 var vm=new ShellViewModel();var leftFirst=vm.Current;leftFirst.Panel.Navigate("/left");var leftSecond=vm.Add();leftSecond.Panel.Navigate("/second");vm.Select(leftSecond);
 vm.SplitTabToRight(leftSecond);
 Assert.True(vm.Split);Assert.True(vm.ActiveRight);
 Assert.Single(vm.Left.Tabs);Assert.Same(leftFirst,vm.Left.Current);
 Assert.Single(vm.Right!.Tabs);Assert.Same(leftSecond,vm.Right.Current);
 Assert.Same(leftSecond,vm.Current);Assert.Equal("/second",vm.Current.Panel.Path);Assert.Equal("/left",vm.Left.Current.Panel.Path);
}
[Fact] public void SplittingOnlyTabLeavesStartOnLeft(){var vm=new ShellViewModel();var only=vm.Current;only.Panel.Navigate("/moved");vm.SplitTabToRight(only);Assert.True(vm.Split);Assert.Single(vm.Left.Tabs);Assert.True(vm.Left.Current.IsStart);Assert.Same(only,vm.Right!.Current);}
[Fact] public void ClosingLastRightTabCollapsesSplit(){var vm=new ShellViewModel();var left=vm.Current;left.Panel.Navigate("/left");var right=vm.Add();right.Title="Right";vm.SplitTabToRight(right);vm.Close(right);Assert.False(vm.Split);Assert.False(vm.ActiveRight);Assert.Single(vm.Left.Tabs);Assert.Same(left,vm.Current);Assert.Equal("/left",vm.Current.Panel.Path);}
[Fact] public void ClosingLastLeftTabPromotesRightGroup(){var vm=new ShellViewModel();var original=vm.Current;var right=vm.Add();right.Title="Right";vm.SplitTabToRight(right);var autoStart=vm.Left.Current;Assert.True(autoStart.IsStart);vm.Close(autoStart);Assert.False(vm.Split);Assert.Single(vm.Left.Tabs);Assert.Same(right,vm.Current);}
[Fact] public void MovingLastLeftTabOutCreatesNewStartOnLeft(){var vm=new ShellViewModel();var first=vm.Current;var second=vm.Add();vm.SplitTabToRight(second);Assert.Single(vm.Left.Tabs);Assert.Same(first,vm.Left.Current);vm.MoveTab(first,vm.Right!,1);Assert.True(vm.Split);Assert.Single(vm.Left.Tabs);Assert.True(vm.Left.Current.IsStart);Assert.Equal(2,vm.Right!.Tabs.Count);}
[Fact] public void MovingLastRightTabToLeftCollapsesSplit(){var vm=new ShellViewModel();var left=vm.Current;var right=vm.Add();vm.SplitTabToRight(right);vm.MoveTab(right,vm.Left,1);Assert.False(vm.Split);Assert.Equal(2,vm.Left.Tabs.Count);Assert.Same(right,vm.Current);}
}
