using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Crypto;
using LibHac.Util;

namespace LibHac.Boot;

public struct EncryptedKeyBlob
{
	public AesCmac Cmac;

	public AesIv Counter;

	public Array144<byte> Payload;

	[UnscopedRef]
	public global::System.Span<byte> Bytes => SpanHelpers.AsByteSpan(ref this);

	[UnscopedRef]
	public readonly global::System.ReadOnlySpan<byte> BytesRo => SpanHelpers.AsReadOnlyByteSpan(ref this);

	[MethodImpl(256)]
	public unsafe readonly bool IsZeros()
	{
		global::System.ReadOnlySpan<ulong> readOnlySpan = SpanHelpers.AsReadOnlySpan<EncryptedKeyBlob, ulong>(ref this);
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			if (*(long*)readOnlySpan[i] != 0L)
			{
				return false;
			}
		}
		return true;
	}

	[MethodImpl(256)]
	public static implicit operator global::System.ReadOnlySpan<byte>(in EncryptedKeyBlob value)
	{
		return SpanHelpers.AsReadOnlyByteSpan(ref value);
	}

	public readonly string ToString()
	{
		return BytesRo.ToHexString();
	}
}
