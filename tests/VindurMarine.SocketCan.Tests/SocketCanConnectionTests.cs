// SPDX-License-Identifier: Apache-2.0

using VindurMarine.SocketCan;

namespace VindurMarine.SocketCan.Tests;

public class SocketCanConnectionTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void A_receive_timeout_must_be_finite_and_positive(int timeout)
    {
        var open = () => new SocketCanConnection("test", timeout);
        open.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("can0\0extra")]
    [InlineData("0123456789abcdef")]
    public void Rejects_ambiguous_or_truncated_interface_names_before_open(string name)
    {
        var open = () => new SocketCanConnection(name);
        open.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Constructor_rejects_non_Linux_platforms()
    {
        if (OperatingSystem.IsLinux())
            return;

        var act = () => new SocketCanConnection("can0");

        act.Should().Throw<PlatformNotSupportedException>();
    }
}
