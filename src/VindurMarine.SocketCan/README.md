# VindurMarine.SocketCan

`VindurMarine.SocketCan` provides a Linux SocketCAN transport for
`VindurMarine.Can` frames. It binds a raw socket to a named CAN interface, reads
classical and FD-sized SocketCAN frames for explicit decoding, and sends
classical CAN frames without blocking on a full transmit queue.

```csharp
using VindurMarine.Can;
using VindurMarine.SocketCan;

using var connection = new SocketCanConnection("can0");
connection.Send(new CanFrame(0x123, [0x01, 0x02], Extended: false, Bus: "can0"));

if (connection.TryRead(out var rawFrame, out var size) &&
    SocketCanFrameCodec.TryDecode(rawFrame, size, "can0", out var frame))
{
    Console.WriteLine(Convert.ToHexString(frame!.Data));
}
```

`TryRead` returns `false` when its configured receive timeout expires. The raw
frame and byte count are retained so callers can identify and handle error or
FD frames. The codec accepts only 16-byte classical data frames, copies payload
bytes, strips identifier flags and rejects RTR, error and CAN FD frames.

Set `monitorErrors: true` to subscribe to controller, overflow, counter,
transmit-timeout, bus-off and controller-restart error notifications. Noisy
per-frame protocol and bus-error notifications are not enabled. Applications
decide how to report, retry or recover from those low-level events.

This package is Linux-only and uses SocketCAN. It depends on
[SocketCANSharp 0.13.0](https://github.com/derek-will/SocketCANSharp), under
BSD-3-Clause. See [NOTICE](NOTICE) for attribution and license text and
[LICENSE](https://github.com/vindur-marine/vindur-dotnet/blob/main/LICENSE) for
Apache-2.0.
