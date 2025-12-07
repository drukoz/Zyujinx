using System;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using LibHac.Common;
using LibHac.Crypto.Impl;

namespace LibHac.Crypto;

public class AesXtsEncryptorNi : ICipherWithIv, ICipher
{
	private AesXtsModeNi _baseCipher;

	public ref Buffer16 Iv => ref global::System.Runtime.CompilerServices.Unsafe.As<Vector128<byte>, Buffer16>(ref _baseCipher.Iv);

	public AesXtsEncryptorNi(global::System.ReadOnlySpan<byte> key1, global::System.ReadOnlySpan<byte> key2, global::System.ReadOnlySpan<byte> iv)
	{
		_baseCipher = default(AesXtsModeNi);
		_baseCipher.Initialize(key1, key2, iv, decrypting: false);
	}

	public int Transform(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		return _baseCipher.Encrypt(input, output);
	}
}
