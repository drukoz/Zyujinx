using System;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics.X86;
using LibHac.Common;
using LibHac.Crypto.Impl;

namespace LibHac.Crypto;

public static class Aes
{
	public const int KeySize128 = 16;

	public const int BlockSize = 16;

	public static bool IsAesNiSupported()
	{
		return Aes.IsSupported;
	}

	public static ICipher CreateEcbDecryptor(global::System.ReadOnlySpan<byte> key, bool preferDotNetCrypto = false)
	{
		if (IsAesNiSupported() && !preferDotNetCrypto)
		{
			return new AesEcbDecryptorNi(key);
		}
		return new AesEcbDecryptor(key);
	}

	public static ICipher CreateEcbEncryptor(global::System.ReadOnlySpan<byte> key, bool preferDotNetCrypto = false)
	{
		if (IsAesNiSupported() && !preferDotNetCrypto)
		{
			return new AesEcbEncryptorNi(key);
		}
		return new AesEcbEncryptor(key);
	}

	public static ICipher CreateCbcDecryptor(global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> iv, bool preferDotNetCrypto = false)
	{
		if (IsAesNiSupported() && !preferDotNetCrypto)
		{
			return new AesCbcDecryptorNi(key, iv);
		}
		return new AesCbcDecryptor(key, iv);
	}

	public static ICipher CreateCbcEncryptor(global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> iv, bool preferDotNetCrypto = false)
	{
		if (IsAesNiSupported() && !preferDotNetCrypto)
		{
			return new AesCbcEncryptorNi(key, iv);
		}
		return new AesCbcEncryptor(key, iv);
	}

	public static ICipherWithIv CreateCtrDecryptor(global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> iv, bool preferDotNetCrypto = false)
	{
		if (IsAesNiSupported() && !preferDotNetCrypto)
		{
			return new AesCtrCipherNi(key, iv);
		}
		return CreateCtrEncryptor(key, iv, preferDotNetCrypto);
	}

	public static ICipherWithIv CreateCtrEncryptor(global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> iv, bool preferDotNetCrypto = false)
	{
		if (IsAesNiSupported() && !preferDotNetCrypto)
		{
			return new AesCtrCipherNi(key, iv);
		}
		return new AesCtrCipher(key, iv);
	}

	public static ICipherWithIv CreateXtsDecryptor(global::System.ReadOnlySpan<byte> key1, global::System.ReadOnlySpan<byte> key2, global::System.ReadOnlySpan<byte> iv, bool preferDotNetCrypto = false)
	{
		if (IsAesNiSupported() && !preferDotNetCrypto)
		{
			return new AesXtsDecryptorNi(key1, key2, iv);
		}
		return new AesXtsDecryptor(key1, key2, iv);
	}

	public static ICipherWithIv CreateXtsEncryptor(global::System.ReadOnlySpan<byte> key1, global::System.ReadOnlySpan<byte> key2, global::System.ReadOnlySpan<byte> iv, bool preferDotNetCrypto = false)
	{
		if (IsAesNiSupported() && !preferDotNetCrypto)
		{
			return new AesXtsEncryptorNi(key1, key2, iv);
		}
		return new AesXtsEncryptor(key1, key2, iv);
	}

	public static int EncryptEcb128(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output, global::System.ReadOnlySpan<byte> key, bool preferDotNetCrypto = false)
	{
		if (IsAesNiSupported() && !preferDotNetCrypto)
		{
			AesEcbModeNi aesEcbModeNi = default(AesEcbModeNi);
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<AesEcbModeNi>(ref aesEcbModeNi);
			aesEcbModeNi.Initialize(key, isDecrypting: false);
			return aesEcbModeNi.Encrypt(input, output);
		}
		return CreateEcbEncryptor(key, preferDotNetCrypto).Transform(input, output);
	}

	public static int DecryptEcb128(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output, global::System.ReadOnlySpan<byte> key, bool preferDotNetCrypto = false)
	{
		if (IsAesNiSupported() && !preferDotNetCrypto)
		{
			AesEcbModeNi aesEcbModeNi = default(AesEcbModeNi);
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<AesEcbModeNi>(ref aesEcbModeNi);
			aesEcbModeNi.Initialize(key, isDecrypting: true);
			return aesEcbModeNi.Decrypt(input, output);
		}
		return CreateEcbDecryptor(key, preferDotNetCrypto).Transform(input, output);
	}

	public static int EncryptCbc128(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output, global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> iv, bool preferDotNetCrypto = false)
	{
		if (IsAesNiSupported() && !preferDotNetCrypto)
		{
			AesCbcModeNi aesCbcModeNi = default(AesCbcModeNi);
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<AesCbcModeNi>(ref aesCbcModeNi);
			aesCbcModeNi.Initialize(key, iv, isDecrypting: false);
			return aesCbcModeNi.Encrypt(input, output);
		}
		return CreateCbcEncryptor(key, iv, preferDotNetCrypto).Transform(input, output);
	}

	public static int DecryptCbc128(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output, global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> iv, bool preferDotNetCrypto = false)
	{
		if (IsAesNiSupported() && !preferDotNetCrypto)
		{
			AesCbcModeNi aesCbcModeNi = default(AesCbcModeNi);
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<AesCbcModeNi>(ref aesCbcModeNi);
			aesCbcModeNi.Initialize(key, iv, isDecrypting: true);
			return aesCbcModeNi.Decrypt(input, output);
		}
		return CreateCbcDecryptor(key, iv, preferDotNetCrypto).Transform(input, output);
	}

	public static int EncryptCtr128(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output, global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> iv, bool preferDotNetCrypto = false)
	{
		if (IsAesNiSupported() && !preferDotNetCrypto)
		{
			AesCtrModeNi aesCtrModeNi = default(AesCtrModeNi);
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<AesCtrModeNi>(ref aesCtrModeNi);
			aesCtrModeNi.Initialize(key, iv);
			return aesCtrModeNi.Transform(input, output);
		}
		return CreateCtrEncryptor(key, iv, preferDotNetCrypto).Transform(input, output);
	}

	public static int DecryptCtr128(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output, global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> iv, bool preferDotNetCrypto = false)
	{
		if (IsAesNiSupported() && !preferDotNetCrypto)
		{
			AesCtrModeNi aesCtrModeNi = default(AesCtrModeNi);
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<AesCtrModeNi>(ref aesCtrModeNi);
			aesCtrModeNi.Initialize(key, iv);
			return aesCtrModeNi.Transform(input, output);
		}
		return CreateCtrDecryptor(key, iv, preferDotNetCrypto).Transform(input, output);
	}

	public static int EncryptXts128(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output, global::System.ReadOnlySpan<byte> key1, global::System.ReadOnlySpan<byte> key2, global::System.ReadOnlySpan<byte> iv, bool preferDotNetCrypto = false)
	{
		if (IsAesNiSupported() && !preferDotNetCrypto)
		{
			AesXtsModeNi aesXtsModeNi = default(AesXtsModeNi);
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<AesXtsModeNi>(ref aesXtsModeNi);
			aesXtsModeNi.Initialize(key1, key2, iv, decrypting: false);
			return aesXtsModeNi.Encrypt(input, output);
		}
		return CreateXtsEncryptor(key1, key2, iv, preferDotNetCrypto).Transform(input, output);
	}

	public static int DecryptXts128(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output, global::System.ReadOnlySpan<byte> key1, global::System.ReadOnlySpan<byte> key2, global::System.ReadOnlySpan<byte> iv, bool preferDotNetCrypto = false)
	{
		if (IsAesNiSupported() && !preferDotNetCrypto)
		{
			AesXtsModeNi aesXtsModeNi = default(AesXtsModeNi);
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<AesXtsModeNi>(ref aesXtsModeNi);
			aesXtsModeNi.Initialize(key1, key2, iv, decrypting: true);
			return aesXtsModeNi.Decrypt(input, output);
		}
		return CreateXtsDecryptor(key1, key2, iv, preferDotNetCrypto).Transform(input, output);
	}

	/// <summary>
	/// Computes the CMAC of the provided data using AES-128.
	/// </summary>
	/// <param name="mac">The buffer where the generated MAC will be placed. Must be at least 16 bytes long.</param>
	/// <param name="data">The message on which the MAC will be calculated.</param>
	/// <param name="key">The 128-bit AES key used to calculate the MAC.</param>
	/// <remarks>https://tools.ietf.org/html/rfc4493</remarks>
	public static void CalculateCmac(global::System.Span<byte> mac, global::System.ReadOnlySpan<byte> data, global::System.ReadOnlySpan<byte> key)
	{
		Buffer16 value = default(Buffer16);
		global::System.ReadOnlySpan<byte> readOnlySpan = value;
		int length = data.Length;
		global::System.Span<byte> span = stackalloc byte[16];
		EncryptCbc128(readOnlySpan, span, key, readOnlySpan);
		global::System.Span<byte> span2 = stackalloc byte[16];
		LeftShiftBytes(global::System.Span<byte>.op_Implicit(span), span2);
		if ((span[0] & 0x80) == 128)
		{
			span2[15] ^= 135;
		}
		global::System.Span<byte> output = stackalloc byte[16];
		LeftShiftBytes(global::System.Span<byte>.op_Implicit(span2), output);
		if ((span2[0] & 0x80) == 128)
		{
			output[15] ^= 135;
		}
		global::System.Span<byte> span3 = span;
		if (length != 0 && length % 16 == 0)
		{
			global::System.Span<byte> span4 = ((length >= 2048) ? global::System.Span<byte>.op_Implicit(new byte[length]) : stackalloc byte[length]);
			span3 = span4;
			data.CopyTo(span3);
			for (int i = 0; i < span2.Length; i++)
			{
				span3[span3.Length - 16 + i] ^= span2[i];
			}
		}
		else
		{
			int num = length + (16 - length % 16);
			global::System.Span<byte> span4 = ((num >= 2048) ? global::System.Span<byte>.op_Implicit(new byte[num]) : stackalloc byte[num]);
			span3 = span4;
			span3.Slice(length).Clear();
			span3[length] = 128;
			data.CopyTo(span3);
			for (int j = 0; j < output.Length; j++)
			{
				span3[span3.Length - 16 + j] ^= output[j];
			}
		}
		EncryptCbc128(global::System.Span<byte>.op_Implicit(span3), span3, key, readOnlySpan);
		span3.Slice(span3.Length - 16).CopyTo(mac);
	}

	private unsafe static void LeftShiftBytes(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output)
	{
		byte b = 0;
		for (int num = input.Length - 1; num >= 0; num--)
		{
			ushort num2 = (ushort)(*(byte*)input[num] << 1);
			output[num] = (byte)((num2 & 0xFF) + b);
			b = (byte)((num2 & 0xFF00) >> 8);
		}
	}
}
