using System;
using LibHac.Crypto.Impl;

namespace LibHac.Crypto;

public class AesEcbDecryptor : ICipher
{
	private AesEcbMode _baseCipher;

	public AesEcbDecryptor(global::System.ReadOnlySpan<byte> key)
	{
		_baseCipher = default(AesEcbMode);
		_baseCipher.Initialize(key, isDecrypting: true);
	}

	public int Transform(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		return _baseCipher.Decrypt(input, output);
	}
}
