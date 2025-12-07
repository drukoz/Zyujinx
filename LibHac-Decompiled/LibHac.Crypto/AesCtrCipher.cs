using System;
using LibHac.Common;
using LibHac.Crypto.Impl;

namespace LibHac.Crypto;

public class AesCtrCipher : ICipherWithIv, ICipher
{
	private AesCtrMode _baseCipher;

	public ref Buffer16 Iv => ref _baseCipher.Iv;

	public AesCtrCipher(global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> iv)
	{
		_baseCipher = default(AesCtrMode);
		_baseCipher.Initialize(key, iv);
	}

	public int Transform(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		return _baseCipher.Transform(input, output);
	}
}
