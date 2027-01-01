# VindurMarine.Can

`CanFrame` represents one CAN frame in .NET 10. It carries the identifier,
payload bytes, frame format and bus name. The package has no runtime dependencies
beyond .NET.

```csharp
using VindurMarine.Can;

var frame = new CanFrame(0x123, [0x01, 0x02], Extended: false, Bus: "can0");
Console.WriteLine($"{frame.Bus}: {frame.CanId:X} {Convert.ToHexString(frame.Data)}");
```

Set `Extended` to `false` for an 11-bit identifier or `true` for a 29-bit
identifier. Pass the identifier with transport flags removed. `Data` holds the
supplied byte array, so copy it first if the transport reuses the buffer.

[Source and attribution](https://github.com/vindur-marine/vindur-dotnet/blob/main/NOTICE) · [Apache-2.0](https://github.com/vindur-marine/vindur-dotnet/blob/main/LICENSE)
