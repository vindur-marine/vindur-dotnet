// Adapted from the original CAN plugin. Copyright 2026–2027 the original contributors.
// SPDX-License-Identifier: Apache-2.0

using SocketCANSharp;
using CanFrame = VindurMarine.Can.CanFrame;
using VindurMarine.SocketCan;

namespace VindurMarine.SocketCan.Tests;

public class SocketCanFrameCodecTests
{
    [Theory]
    [InlineData(false, 0x7ffu, 0x000007ffu)]
    [InlineData(true, 0x1fffffffu, 0x9fffffffu)]
    public void Encode_sets_identifier_and_extended_flag(bool extended, uint id, uint expectedId)
    {
        var frame = new CanFrame(id, [0x10, 0x20], extended, "can0");

        var encoded = SocketCanFrameCodec.Encode(frame);

        encoded.CanId.Should().Be(expectedId);
        encoded.Length.Should().Be(2);
        encoded.Data.Take(2).Should().Equal(0x10, 0x20);
        encoded.Data.Should().HaveCount(8);
    }

    [Fact]
    public void Encode_copies_payload_instead_of_reusing_frame_buffer()
    {
        byte[] payload = [1, 2, 3];
        var encoded = SocketCanFrameCodec.Encode(new CanFrame(1, payload, false, "can0"));

        payload[0] = 9;

        encoded.Data[0].Should().Be(1);
    }

    [Theory]
    [InlineData(false, 0x800u)]
    [InlineData(true, 0x20000000u)]
    public void Encode_rejects_identifiers_outside_the_selected_format(bool extended, uint id)
    {
        var frame = new CanFrame(id, [], extended, "can0");

        var act = () => SocketCanFrameCodec.Encode(frame);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Encode_rejects_payloads_longer_than_classical_can()
    {
        var frame = new CanFrame(1, new byte[9], false, "can0");

        var act = () => SocketCanFrameCodec.Encode(frame);

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(false, 0x321u, 0x00000321u)]
    [InlineData(true, 0x1234567u, 0x81234567u)]
    public void TryDecode_masks_transport_flags_and_copies_payload(bool extended, uint id, uint nativeId)
    {
        var input = new CanFdFrame(nativeId, [0x11, 0x22], CanFdFlags.None);

        var decoded = SocketCanFrameCodec.TryDecode(input, 16, "can2", out var frame);

        decoded.Should().BeTrue();
        frame.Should().NotBeNull();
        frame!.CanId.Should().Be(id);
        frame.Extended.Should().Be(extended);
        frame.Bus.Should().Be("can2");
        frame.Data.Should().Equal(0x11, 0x22);
        input.Data[0] = 0xff;
        frame.Data[0].Should().Be(0x11);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    public void TryDecode_rejects_non_classic_frame_size(int size)
    {
        var input = new CanFdFrame(1, [1], CanFdFlags.None);

        SocketCanFrameCodec.TryDecode(input, size, "can0", out var frame).Should().BeFalse();
        frame.Should().BeNull();
    }

    [Theory]
    [InlineData(9)]
    [InlineData(64)]
    public void TryDecode_rejects_payload_lengths_over_classic_limit(byte length)
    {
        var input = new CanFdFrame(1, new byte[length], CanFdFlags.None);

        SocketCanFrameCodec.TryDecode(input, 16, "can0", out var frame).Should().BeFalse();
        frame.Should().BeNull();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    public void TryDecode_accepts_classical_payload_boundary_lengths(byte length)
    {
        var input = new CanFdFrame(1, new byte[length], CanFdFlags.None);

        SocketCanFrameCodec.TryDecode(input, 16, "can0", out var frame).Should().BeTrue();
        frame!.Data.Should().HaveCount(length);
    }

    [Fact]
    public void TryDecode_rejects_frame_with_short_native_payload_buffer()
    {
        var input = new CanFdFrame(1, [1, 2], CanFdFlags.None) { Data = [1] };

        SocketCanFrameCodec.TryDecode(input, 16, "can0", out var frame).Should().BeFalse();
        frame.Should().BeNull();
    }

    [Theory]
    [InlineData(0x40000001u)]
    [InlineData(0x20000001u)]
    public void TryDecode_rejects_remote_and_error_frames(uint canId)
    {
        var input = new CanFdFrame(canId, [1], CanFdFlags.None);

        SocketCanFrameCodec.TryDecode(input, 16, "can0", out var frame).Should().BeFalse();
        frame.Should().BeNull();
    }

    [Fact]
    public void TryDecode_rejects_fd_flags_even_if_received_size_is_classic()
    {
        var input = new CanFdFrame(1, [1], CanFdFlags.CANFD_FDF);

        SocketCanFrameCodec.TryDecode(input, 16, "can0", out var frame).Should().BeFalse();
        frame.Should().BeNull();
    }
}
