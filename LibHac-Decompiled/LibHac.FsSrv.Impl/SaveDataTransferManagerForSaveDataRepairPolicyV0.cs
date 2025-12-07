using System;
using System.Runtime.InteropServices;

namespace LibHac.FsSrv.Impl;

[StructLayout(0, Size = 1)]
internal struct SaveDataTransferManagerForSaveDataRepairPolicyV0 : ISaveDataTransferManagerForSaveDataRepairPolicy
{
	public static ulong DecryptAesGcm(global::System.Span<byte> destination, global::System.Span<byte> outMac, global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> iv, global::System.ReadOnlySpan<byte> source, global::System.ReadOnlySpan<byte> aad)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
