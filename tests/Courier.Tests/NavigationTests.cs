using Xunit; using Courier;
public class NavigationTests {
[Fact] public void ClosingLastTabRestoresStart(){var vm=new ShellViewModel();vm.Close(vm.Current);Assert.Single(vm.Tabs);Assert.True(vm.Current.IsStart);}
[Fact] public void TabsKeepIndependentState(){var vm=new ShellViewModel();vm.Open("Debian");var first=vm.Current;vm.Add();vm.Open("Projects");Assert.Equal("Debian",first.Left.Location);Assert.NotSame(first.Left,vm.Current.Left);}
[Fact] public void PanelsHaveIndependentHistory(){var t=new TabState();t.Left.Navigate("/a");t.Right.Navigate("/b");t.Left.GoBack();Assert.Equal("/b",t.Right.Path);t.Left.GoForward();Assert.Equal("/a",t.Left.Path);}
[Fact] public void ClosingSplitKeepsActivePanel(){var vm=new ShellViewModel();vm.ToggleSplit();vm.Current.Right.Navigate("/right");vm.Current.Active=1;vm.ToggleSplit();Assert.False(vm.Current.Split);Assert.Equal("/right",vm.Current.Left.Path);}
}
