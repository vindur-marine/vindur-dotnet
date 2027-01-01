// SPDX-License-Identifier: Apache-2.0

using VindurMarine.SocketCan;

namespace VindurMarine.SocketCan.Tests;

public class SocketCanConnectionTests
{
    [Fact]
    public void Constructor_rejects_non_Linux_platforms()
    {
        if (OperatingSystem.IsLinux())
            return;

        var act = () => new SocketCanConnection("can0");

        act.Should().Throw<PlatformNotSupportedException>();
    }
}
