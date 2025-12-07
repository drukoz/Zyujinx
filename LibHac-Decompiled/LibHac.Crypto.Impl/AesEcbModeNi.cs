using System;

namespace LibHac.Crypto.Impl;

public struct AesEcbModeNi
{
	private AesCoreNi _aesCore;

	public void Initialize(global::System.ReadOnlySpan<byte> key, bool isDecrypting)
	{
		_aesCore.Initialize(key, isDecrypting);
	}

	public int Encrypt(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		return _aesCore.EncryptInterleaved8(input, output);
	}

	public int Decrypt(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		return _aesCore.DecryptInterleaved8(input, output);
	}
}
