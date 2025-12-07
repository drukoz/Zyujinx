using System;
using System.Security.Cryptography;

namespace LibHac.Crypto.Impl;

public struct AesEcbMode
{
	private AesCore _aesCore;

	public void Initialize(global::System.ReadOnlySpan<byte> key, bool isDecrypting)
	{
		_aesCore = default(AesCore);
		_aesCore.Initialize(key, global::System.ReadOnlySpan<byte>.Empty, (CipherMode)2, isDecrypting);
	}

	public int Encrypt(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		return _aesCore.Encrypt(input, output);
	}

	public int Decrypt(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		return _aesCore.Decrypt(input, output);
	}
}
