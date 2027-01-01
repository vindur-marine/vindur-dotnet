// Adapted for Vindur from signalk-net. Copyright 2026–2027 signalk-net contributors.
// SPDX-License-Identifier: Apache-2.0

namespace VindurMarine.Can.Tests;

public class CanFrameTests
{
    [Fact]
    public void CanFrame_carries_id_data_extended_and_bus()
    {
        var f = new CanFrame(0x351, new byte[] { 1, 2 }, false, "can0");

        f.CanId.Should().Be(0x351u);
        f.Extended.Should().BeFalse();
        f.Bus.Should().Be("can0");
        f.Data.Should().Equal(1, 2);
    }
}
