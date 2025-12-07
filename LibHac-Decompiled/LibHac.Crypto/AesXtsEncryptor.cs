using System;
using LibHac.Common;
using LibHac.Crypto.Impl;

namespace LibHac.Crypto;

public class AesXtsEncryptor : ICipherWithIv, ICipher
{
	private AesXtsMode _baseCipher;

	public ref Buffer16 Iv => ref _baseCipher.Iv;

	public AesXtsEncryptor(global::System.ReadOnlySpan<byte> key1, global::System.ReadOnlySpan<byte> key2, global::System.ReadOnlySpan<byte> iv)
	{
		_baseCipher = default(AesXtsMode);
		_baseCipher.Initialize(key1, key2, iv, isDecrypting: false);
	}

	public int Transform(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		return _baseCipher.Encrypt(input, output);
	}
}
