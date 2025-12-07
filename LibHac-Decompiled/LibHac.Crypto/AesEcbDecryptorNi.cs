using System;
using LibHac.Crypto.Impl;

namespace LibHac.Crypto;

public class AesEcbDecryptorNi : ICipher
{
	private AesEcbModeNi _baseCipher;

	public AesEcbDecryptorNi(global::System.ReadOnlySpan<byte> key)
	{
		_baseCipher = default(AesEcbModeNi);
		_baseCipher.Initialize(key, isDecrypting: true);
	}

	public int Transform(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		return _baseCipher.Decrypt(input, output);
	}
}
