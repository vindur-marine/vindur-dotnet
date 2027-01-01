// Adapted for Vindur Marine. See the repository NOTICE for original copyright and attribution.
// SPDX-License-Identifier: Apache-2.0

using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using SocketCANSharp;
using SocketCANSharp.Network;
using CanFrame = VindurMarine.Can.CanFrame;

namespace VindurMarine.SocketCan;

/// <summary>A Linux raw CAN socket bound to one named interface.</summary>
public sealed class SocketCanConnection : IDisposable
{
    // Linux CAN_ERR_CNT is absent from the SocketCANSharp 0.13 enum.
    private const CanErrorClass ErrorCounters = (CanErrorClass)0x200;
    private const CanErrorClass Diagnostics = CanErrorClass.CAN_ERR_CRTL | CanErrorClass.CAN_ERR_TX_TIMEOUT |
        CanErrorClass.CAN_ERR_BUSOFF | CanErrorClass.CAN_ERR_RESTARTED | CanErrorClass.CAN_ERR_LOSTARB |
        CanErrorClass.CAN_ERR_ACK | CanErrorClass.CAN_ERR_PROT | CanErrorClass.CAN_ERR_TRX | ErrorCounters;

    private readonly RawCanSocket _socket;
    private readonly SockAddrCan _address;

    /// <summary>Opens one CAN interface with a bounded receive timeout. Controller events are opt-in.</summary>
    public SocketCanConnection(string bus, int receiveTimeoutMs = 500, bool monitorErrors = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(bus);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(receiveTimeoutMs);
        if (bus.Contains('\0') || Encoding.UTF8.GetByteCount(bus) > 15)
            throw new ArgumentException("Linux interface names must fit in 15 bytes and cannot contain NUL.", nameof(bus));
        if (!OperatingSystem.IsLinux())
            throw new PlatformNotSupportedException("SocketCAN is available only on Linux.");

        var socket = new RawCanSocket();
        try
        {
            var device = CanNetworkInterface.GetInterfaceByName(socket.SafeHandle, bus);
            if (device.Index <= 0) throw new IOException($"CAN interface '{bus}' was not found.");

            _address = new SockAddrCan(device.Index);
            socket.ReceiveTimeout = receiveTimeoutMs;
            socket.ReceiveOwnMessages = false;
            socket.EnableCanFdFrames = true;
            socket.ErrorFilters = monitorErrors ? Diagnostics : 0;
            socket.Bind(_address);
            _socket = socket;
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    /// <summary>Returns false on receive timeout. Read into the larger buffer to distinguish
    /// classical (16-byte) and FD (72-byte) frames even with the same payload length.</summary>
    public bool TryRead(out CanFdFrame frame, out int size)
    {
        try
        {
            size = _socket.Read(out frame);
            if (size <= 0) throw new IOException("SocketCAN receive socket closed.");
            return true;
        }
        catch (SocketCanException ex) when (ex.SocketErrorCode == SocketError.WouldBlock || ex.NativeErrorCode == 11)
        {
            // SO_RCVTIMEO reports EAGAIN on Linux.
            frame = default;
            size = 0;
            return false;
        }
    }

    /// <summary>Sends a classical frame on this connection's interface, without waiting or retrying.</summary>
    public void Send(CanFrame frame, CancellationToken cancellationToken = default)
    {
        var output = SocketCanFrameCodec.Encode(frame);
        cancellationToken.ThrowIfCancellationRequested();

        const int frameSize = 16;
        int written = LibcNativeMethods.SendTo(_socket.SafeHandle, ref output, frameSize,
            MessageFlags.MSG_DONTWAIT, _address, Marshal.SizeOf<SockAddrCan>());

        if (written < 0) throw new IOException("SocketCAN send failed.", new SocketCanException());
        if (written != frameSize) throw new IOException($"SocketCAN short write: {written} bytes.");
    }

    public void Dispose() => _socket.Dispose();
}
