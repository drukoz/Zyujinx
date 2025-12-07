using System;
using System.Security.Cryptography;
using LibHac.Common;
using LibHac.Crypto;

namespace LibHac.Tools.Crypto;

public static class CryptoOld
{
	public static Validity Rsa2048Pkcs1Verify(byte[] data, byte[] signature, byte[] modulus)
	{
		if (!Rsa.VerifyRsa2048Pkcs1Sha256(global::System.ReadOnlySpan<byte>.op_Implicit(signature), global::System.ReadOnlySpan<byte>.op_Implicit(modulus), (global::System.ReadOnlySpan<byte>)new byte[3] { 1, 0, 1 }, global::System.ReadOnlySpan<byte>.op_Implicit(data)))
		{
			return Validity.Invalid;
		}
		return Validity.Valid;
	}

	public static Validity Rsa2048PssVerify(byte[] data, byte[] signature, byte[] modulus)
	{
		if (!Rsa.VerifyRsa2048PssSha256(global::System.ReadOnlySpan<byte>.op_Implicit(signature), global::System.ReadOnlySpan<byte>.op_Implicit(modulus), (global::System.ReadOnlySpan<byte>)new byte[3] { 1, 0, 1 }, global::System.ReadOnlySpan<byte>.op_Implicit(data)))
		{
			return Validity.Invalid;
		}
		return Validity.Valid;
	}

	public static byte[] DecryptRsaOaep(byte[] data, RSAParameters rsaParams)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		RSA obj = RSA.Create();
		obj.ImportParameters(rsaParams);
		return obj.Decrypt(data, RSAEncryptionPadding.OaepSHA256);
	}

	public static bool DecryptRsaOaep(global::System.ReadOnlySpan<byte> data, global::System.Span<byte> destination, RSAParameters rsaParams, out int bytesWritten)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		RSA val = RSA.Create();
		try
		{
			val.ImportParameters(rsaParams);
			return val.TryDecrypt(data, destination, RSAEncryptionPadding.OaepSHA256, ref bytesWritten);
		}
		catch (CryptographicException)
		{
			bytesWritten = 0;
			return false;
		}
		finally
		{
			((global::System.IDisposable)val)?.Dispose();
		}
	}
}
