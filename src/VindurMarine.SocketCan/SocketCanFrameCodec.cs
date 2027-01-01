// Adapted from the original CAN plugin. Copyright 2026–2027 the original contributors.
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using CanFrame = VindurMarine.Can.CanFrame;
using NativeCanFrame = SocketCANSharp.CanFrame;
using NativeCanFdFrame = SocketCANSharp.CanFdFrame;

namespace VindurMarine.SocketCan;

/// <summary>Converts between SocketCANSharp frame structures and Vindur CAN frames.</summary>
public static class SocketCanFrameCodec
{
    private const uint EffFlag = 0x80000000;
    private const uint RtrFlag = 0x40000000;
    private const uint ErrFlag = 0x20000000;
    private const uint EffMask = 0x1fffffff;
    private const uint SffMask = 0x000007ff;

    /// <summary>Decodes one classical CAN data frame. Invalid or unsupported frames return false.</summary>
    public static bool TryDecode(NativeCanFdFrame input, int size, string bus, [NotNullWhen(true)] out CanFrame? frame)
    {
        frame = null;
        if (size != 16 || input.Data is null || input.Length > 8 || input.Length > input.Data.Length ||
            input.Flags != SocketCANSharp.CanFdFlags.None)
            return false;

        uint rawId = input.CanId;
        if ((rawId & (ErrFlag | RtrFlag)) != 0)
            return false;

        bool extended = (rawId & EffFlag) != 0;
        uint id = rawId & (extended ? EffMask : SffMask);
        if (!extended && (rawId & EffMask) > SffMask)
            return false;

        var payload = new byte[input.Length];
        Array.Copy(input.Data, payload, input.Length);
        frame = new CanFrame(id, payload, extended, bus);
        return true;
    }

    /// <summary>Encodes a classical CAN frame, rejecting invalid identifiers and payloads.</summary>
    public static NativeCanFrame Encode(CanFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        if (frame.Data is null)
            throw new ArgumentException("The CAN payload cannot be null.", nameof(frame));
        if (frame.Data.Length > 8)
            throw new ArgumentException("Classical CAN payloads cannot exceed 8 bytes.", nameof(frame));
        if (frame.Extended ? frame.CanId > EffMask : frame.CanId > SffMask)
            throw new ArgumentOutOfRangeException(nameof(frame), "The identifier does not fit the selected CAN frame format.");

        uint canId = frame.CanId | (frame.Extended ? EffFlag : 0);
        return new NativeCanFrame(canId, frame.Data.ToArray());
    }
}
