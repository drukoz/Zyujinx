using System;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using LibHac.Common;
using LibHac.Crypto.Impl;

namespace LibHac.Crypto;

public class AesCbcEncryptorNi : ICipherWithIv, ICipher
{
	private AesCbcModeNi _baseCipher;

	public ref Buffer16 Iv => ref global::System.Runtime.CompilerServices.Unsafe.As<Vector128<byte>, Buffer16>(ref _baseCipher.Iv);

	public AesCbcEncryptorNi(global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> iv)
	{
		_baseCipher = default(AesCbcModeNi);
		_baseCipher.Initialize(key, iv, isDecrypting: false);
	}

	public int Transform(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		return _baseCipher.Encrypt(input, output);
	}
}
