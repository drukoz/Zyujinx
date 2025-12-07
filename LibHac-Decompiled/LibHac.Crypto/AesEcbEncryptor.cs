using System;
using LibHac.Crypto.Impl;

namespace LibHac.Crypto;

public class AesEcbEncryptor : ICipher
{
	private AesEcbMode _baseCipher;

	public AesEcbEncryptor(global::System.ReadOnlySpan<byte> key)
	{
		_baseCipher = default(AesEcbMode);
		_baseCipher.Initialize(key, isDecrypting: false);
	}

	public int Transform(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		return _baseCipher.Encrypt(input, output);
	}
}
