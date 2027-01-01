// Adapted from the original CAN plugin. Copyright 2026–2027 the original contributors.
// SPDX-License-Identifier: Apache-2.0

using System.Net.Sockets;
using System.Runtime.InteropServices;
using SocketCANSharp;
using SocketCANSharp.Network;
using CanFrame = VindurMarine.Can.CanFrame;
using NativeCanFrame = SocketCANSharp.CanFrame;
using NativeCanFdFrame = SocketCANSharp.CanFdFrame;

namespace VindurMarine.SocketCan;

/// <summary>A raw Linux SocketCAN connection bound to one CAN interface.</summary>
public sealed class SocketCanConnection : IDisposable
{
    private const int PollIn = 0x0001;
    private const int PollError = 0x0008;
    private const int PollHangup = 0x0010;
    private const int PollInvalid = 0x0020;
    private const int MsgDontWait = 0x40;
    private const int CanErrCountMask = 0x200;
    private readonly RawCanSocket _socket;
    private readonly int _receiveTimeoutMs;
    private int _disposed;

    /// <summary>Opens a non-blocking-capable SocketCAN raw socket and binds it to <paramref name="bus"/>.</summary>
    public SocketCanConnection(string bus, int receiveTimeoutMs = 500, bool monitorErrors = false)
    {
        if (!OperatingSystem.IsLinux())
            throw new PlatformNotSupportedException("SocketCAN is available only on Linux.");
        ArgumentException.ThrowIfNullOrWhiteSpace(bus);
        ArgumentOutOfRangeException.ThrowIfNegative(receiveTimeoutMs);

        var socket = new RawCanSocket();
        try
        {
            socket.ReceiveTimeout = receiveTimeoutMs;
            socket.EnableCanFdFrames = true;
            socket.ErrorFilters = monitorErrors
                ? CanErrorClass.CAN_ERR_CRTL | CanErrorClass.CAN_ERR_TX_TIMEOUT |
                  CanErrorClass.CAN_ERR_BUSOFF | CanErrorClass.CAN_ERR_RESTARTED |
                  (CanErrorClass)CanErrCountMask
                : 0;
            var iface = CanNetworkInterface.GetInterfaceByName(socket.SafeHandle, bus);
            socket.Bind(iface);
            _socket = socket;
            _receiveTimeoutMs = receiveTimeoutMs;
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    /// <summary>Reads one raw SocketCAN frame; returns false when the receive timeout expires.</summary>
    public bool TryRead(out NativeCanFdFrame frame, out int size)
    {
        frame = default;
        size = 0;
        ThrowIfDisposed();

        bool addedRef = false;
        try
        {
            _socket.SafeHandle.DangerousAddRef(ref addedRef);
            int fd = _socket.SafeHandle.DangerousGetHandle().ToInt32();
            var descriptor = new PollDescriptor { FileDescriptor = fd, Events = PollIn };
            int ready = NativeMethods.Poll(ref descriptor, 1, _receiveTimeoutMs);
            if (ready == 0)
                return false;
            if (ready < 0)
                throw NativeError("Polling the SocketCAN receive socket failed.");
            if ((descriptor.ReturnedEvents & (PollError | PollHangup | PollInvalid)) != 0)
                throw new IOException($"SocketCAN receive socket reported poll events 0x{descriptor.ReturnedEvents:X}.");

            int bufferSize = Marshal.SizeOf<NativeCanFdFrame>();
            IntPtr buffer = Marshal.AllocHGlobal(bufferSize);
            try
            {
                Marshal.Copy(new byte[bufferSize], 0, buffer, bufferSize);
                nint received = NativeMethods.Recv(fd, buffer, (nuint)bufferSize, MsgDontWait);
                if (received == -1)
                {
                    int error = Marshal.GetLastPInvokeError();
                    if (error == 11) // EAGAIN / EWOULDBLOCK on Linux
                        return false;
                    throw NativeError("Receiving from the SocketCAN socket failed.", error);
                }

                size = checked((int)received);
                frame = Marshal.PtrToStructure<NativeCanFdFrame>(buffer);
                return true;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
        catch (ObjectDisposedException) when (Volatile.Read(ref _disposed) != 0)
        {
            throw new ObjectDisposedException(nameof(SocketCanConnection));
        }
        finally
        {
            if (addedRef)
                _socket.SafeHandle.DangerousRelease();
        }
    }

    /// <summary>Sends one classical CAN frame without waiting or retrying on a full socket queue.</summary>
    public void Send(CanFrame frame, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ThrowIfDisposed();
        NativeCanFrame nativeFrame = SocketCanFrameCodec.Encode(frame);

        IntPtr buffer = Marshal.AllocHGlobal(Marshal.SizeOf<NativeCanFrame>());
        try
        {
            Marshal.StructureToPtr(nativeFrame, buffer, false);
            bool addedRef = false;
            try
            {
                _socket.SafeHandle.DangerousAddRef(ref addedRef);
                nint written = NativeMethods.Send(
                    _socket.SafeHandle.DangerousGetHandle().ToInt32(),
                    buffer,
                    (nuint)Marshal.SizeOf<NativeCanFrame>(),
                    MsgDontWait);
                if (written == -1)
                    throw NativeError("Sending to the SocketCAN socket failed.");
                if (written != Marshal.SizeOf<NativeCanFrame>())
                    throw new IOException($"SocketCAN sent {written} bytes instead of a complete classical CAN frame.");
            }
            catch (ObjectDisposedException) when (Volatile.Read(ref _disposed) != 0)
            {
                throw new ObjectDisposedException(nameof(SocketCanConnection));
            }
            finally
            {
                if (addedRef)
                    _socket.SafeHandle.DangerousRelease();
            }
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0)
            _socket.Dispose();
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
    }

    private static SocketException NativeError(string message, int? error = null)
    {
        int code = error ?? Marshal.GetLastPInvokeError();
        var exception = new SocketException(code);
        exception.Data["SocketCAN operation"] = message;
        return exception;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PollDescriptor
    {
        public int FileDescriptor;
        public short Events;
        public short ReturnedEvents;
    }

    private static class NativeMethods
    {
        [DllImport("libc", EntryPoint = "poll", SetLastError = true)]
        internal static extern int Poll(ref PollDescriptor descriptors, nuint count, int timeout);

        [DllImport("libc", EntryPoint = "recv", SetLastError = true)]
        internal static extern nint Recv(int socket, IntPtr buffer, nuint length, int flags);

        [DllImport("libc", EntryPoint = "send", SetLastError = true)]
        internal static extern nint Send(int socket, IntPtr buffer, nuint length, int flags);
    }
}
