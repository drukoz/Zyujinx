using System;
using LibHac.FsSrv.FsCreator;

namespace LibHac.FsSrv;

public delegate Result GenerateDeviceUniqueMac(global::System.Span<byte> outMacBuffer, global::System.ReadOnlySpan<byte> data, DeviceUniqueMacType macType);
