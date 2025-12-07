using System;

namespace LibHac.FsSrv.Impl;

public interface ISaveDataTransferManagerForSaveDataRepairPolicy
{
	static abstract ulong DecryptAesGcm(global::System.Span<byte> destination, global::System.Span<byte> outMac, global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> iv, global::System.ReadOnlySpan<byte> source, global::System.ReadOnlySpan<byte> aad);
}
