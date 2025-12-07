using System;
using LibHac.Common;
using LibHac.Crypto.Impl;

namespace LibHac.Crypto;

public class AesXtsDecryptor : ICipherWithIv, ICipher
{
	private AesXtsMode _baseCipher;

	public ref Buffer16 Iv => ref _baseCipher.Iv;

	public AesXtsDecryptor(global::System.ReadOnlySpan<byte> key1, global::System.ReadOnlySpan<byte> key2, global::System.ReadOnlySpan<byte> iv)
	{
		_baseCipher = default(AesXtsMode);
		_baseCipher.Initialize(key1, key2, iv, isDecrypting: true);
	}

	public int Transform(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		return _baseCipher.Decrypt(input, output);
	}
}
