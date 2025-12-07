using System;

namespace LibHac.FsSrv;

public delegate Result GenerateSeedUniqueMac(global::System.Span<byte> outMacBuffer, global::System.ReadOnlySpan<byte> data, global::System.ReadOnlySpan<byte> seed);
