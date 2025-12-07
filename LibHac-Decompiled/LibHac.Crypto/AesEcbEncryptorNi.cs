using System;
using LibHac.Crypto.Impl;

namespace LibHac.Crypto;

public class AesEcbEncryptorNi : ICipher
{
	private AesEcbModeNi _baseCipher;

	public AesEcbEncryptorNi(global::System.ReadOnlySpan<byte> key)
	{
		_baseCipher = default(AesEcbModeNi);
		_baseCipher.Initialize(key, isDecrypting: false);
	}

	public int Transform(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		return _baseCipher.Encrypt(input, output);
	}
}
