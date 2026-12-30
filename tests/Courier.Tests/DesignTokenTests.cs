using Courier;
using Xunit;
namespace Courier.Tests;
public sealed class DesignTokenTests
{
 [Fact] public void WindowUsesNativeDwmAndChromeUsesOneDipHairline(){Assert.Equal(0,UiTokens.WindowRadius);Assert.Equal(1,UiTokens.HairlineRadius);Assert.Equal(1,UiTokens.DialogRadius);Assert.Equal(1,UiTokens.TabRadius);}
 [Fact] public void CardsUseFourDipRadiusAndSixteenDipPadding(){Assert.Equal(4,UiTokens.PanelRadius);Assert.Equal(16,UiTokens.CardPadding);Assert.Equal(12,UiTokens.CompactCardPadding);}
 [Fact] public void TitleBarAndTabStripStayAtThirtySixDip(){Assert.Equal(36,UiTokens.TitleBarHeight);Assert.Equal(36,UiTokens.TabStripHeight);}
}
