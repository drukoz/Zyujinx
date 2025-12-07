using System;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using LibHac.Common;
using LibHac.Crypto.Impl;

namespace LibHac.Crypto;

public class AesCtrCipherNi : ICipherWithIv, ICipher
{
	private AesCtrModeNi _baseCipher;

	public ref Buffer16 Iv => ref global::System.Runtime.CompilerServices.Unsafe.As<Vector128<byte>, Buffer16>(ref _baseCipher.Iv);

	public AesCtrCipherNi(global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> iv)
	{
		_baseCipher = default(AesCtrModeNi);
		_baseCipher.Initialize(key, iv);
	}

	public int Transform(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		return _baseCipher.Transform(input, output);
	}
}
