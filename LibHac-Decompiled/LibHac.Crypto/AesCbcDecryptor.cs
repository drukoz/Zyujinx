using System;
using LibHac.Crypto.Impl;

namespace LibHac.Crypto;

public class AesCbcDecryptor : ICipher
{
	private AesCbcMode _baseCipher;

	public AesCbcDecryptor(global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> iv)
	{
		_baseCipher = default(AesCbcMode);
		_baseCipher.Initialize(key, iv, isDecrypting: true);
	}

	public int Transform(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		return _baseCipher.Decrypt(input, output);
	}
}
