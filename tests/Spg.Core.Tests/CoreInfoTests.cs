using Spg.Core;

namespace Spg.Core.Tests;

public sealed class CoreInfoTests
{
    [Fact]
    public void GameName_IsTheTitle()
    {
        Assert.Equal("STOP PLAYING GOD!", CoreInfo.GameName);
    }
}
