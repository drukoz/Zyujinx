using System;
using System.Numerics;
using System.Security.Cryptography;

namespace LibHac.Crypto;

public static class Rsa
{
	public const int ModulusSize2048Pss = 256;

	public const int MaximumExponentSize2048Pss = 3;

	public static bool VerifyRsa2048PssSha256(global::System.ReadOnlySpan<byte> signature, global::System.ReadOnlySpan<byte> modulus, global::System.ReadOnlySpan<byte> exponent, global::System.ReadOnlySpan<byte> message)
	{
		return VerifyRsa2048Sha256(signature, modulus, exponent, message, RSASignaturePadding.Pss);
	}

	public static bool VerifyRsa2048Pkcs1Sha256(global::System.ReadOnlySpan<byte> signature, global::System.ReadOnlySpan<byte> modulus, global::System.ReadOnlySpan<byte> exponent, global::System.ReadOnlySpan<byte> message)
	{
		return VerifyRsa2048Sha256(signature, modulus, exponent, message, RSASignaturePadding.Pkcs1);
	}

	private static bool VerifyRsa2048Sha256(global::System.ReadOnlySpan<byte> signature, global::System.ReadOnlySpan<byte> modulus, global::System.ReadOnlySpan<byte> exponent, global::System.ReadOnlySpan<byte> message, RSASignaturePadding padding)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			RSAParameters val = default(RSAParameters);
			val.Modulus = modulus.ToArray();
			val.Exponent = exponent.ToArray();
			RSA val2 = RSA.Create(val);
			try
			{
				return val2.VerifyData(message, signature, HashAlgorithmName.SHA256, padding);
			}
			finally
			{
				((global::System.IDisposable)val2)?.Dispose();
			}
		}
		catch (global::System.Exception ex) when (((ex is CryptographicException || ex is OutOfMemoryException) ? 1 : 0) != 0)
		{
			return false;
		}
	}

	public static bool VerifyRsa2048PssSha256WithHash(global::System.ReadOnlySpan<byte> signature, global::System.ReadOnlySpan<byte> modulus, global::System.ReadOnlySpan<byte> exponent, global::System.ReadOnlySpan<byte> message)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			RSAParameters val = default(RSAParameters);
			val.Modulus = modulus.ToArray();
			val.Exponent = exponent.ToArray();
			RSA val2 = RSA.Create(val);
			try
			{
				return val2.VerifyHash(message, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pss);
			}
			finally
			{
				((global::System.IDisposable)val2)?.Dispose();
			}
		}
		catch (CryptographicException)
		{
			return false;
		}
	}

	/// <param name="n">The RSA Modulus (n)</param>
	/// <param name="e">The RSA Public Exponent (e)</param>
	/// <param name="d">The RSA Private Exponent (d)</param>
	public static RSAParameters RecoverParameters(BigInteger n, BigInteger e, BigInteger d)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		ValueTuple<BigInteger, BigInteger> val = DeriveRsaPrimeNumberPair(n, e, d);
		BigInteger item = val.Item1;
		BigInteger item2 = val.Item2;
		BigInteger value = d % (item - BigInteger.One);
		BigInteger value2 = d % (item2 - BigInteger.One);
		BigInteger value3 = ModInverse(item2, item);
		byte[] array = ((BigInteger)(ref n)).ToByteArray();
		int num = array.Length;
		if (array[array.Length - 1] == 0)
		{
			num--;
		}
		int size = (num + 1) / 2;
		RSAParameters result = default(RSAParameters);
		result.Modulus = n.GetBytes(num);
		result.Exponent = e.GetBytes(-1);
		result.D = d.GetBytes(num);
		result.P = item.GetBytes(size);
		result.Q = item2.GetBytes(size);
		result.DP = value.GetBytes(size);
		result.DQ = value2.GetBytes(size);
		result.InverseQ = value3.GetBytes(size);
		return result;
	}

	/// <param name="n">The RSA Modulus (n)</param>
	/// <param name="e">The RSA Public Exponent (e)</param>
	/// <param name="d">The RSA Private Exponent (d)</param>
	public static RSAParameters RecoverParameters(global::System.ReadOnlySpan<byte> n, global::System.ReadOnlySpan<byte> e, global::System.ReadOnlySpan<byte> d)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		return RecoverParameters(n.GetBigInteger(), e.GetBigInteger(), d.GetBigInteger());
	}

	/// <summary>
	/// Derive RSA Prime Number Pair (p, q) from RSA Modulus (n), RSA Public Exponent (e) and RSA Private Exponent (d)
	/// </summary>
	/// <param name="n">The RSA Modulus (n)</param>
	/// <param name="e">The RSA Public Exponent (e)</param>
	/// <param name="d">The RSA Private Exponent (d)</param>
	/// <returns>RSA Prime Number Pair</returns>
	private static ValueTuple<BigInteger, BigInteger> DeriveRsaPrimeNumberPair(BigInteger n, BigInteger e, BigInteger d)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Expected O, but got Unknown
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_014d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_0168: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_0173: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		BigInteger val = d * e - BigInteger.One;
		if (!((BigInteger)(ref val)).IsEven)
		{
			throw new InvalidOperationException("d*e - 1 is odd");
		}
		BigInteger val2 = BigInteger.One + BigInteger.One;
		BigInteger val3 = BigInteger.One;
		BigInteger val4 = val / val2;
		while (((BigInteger)(ref val4)).IsEven)
		{
			val3 = BigInteger.op_Increment(val3);
			val4 /= val2;
		}
		byte[] array = ((BigInteger)(ref n)).ToByteArray();
		byte[] array2 = array;
		if (array2[array2.Length - 1] == 0)
		{
			array = new byte[array.Length - 1];
		}
		BigInteger val5 = n - BigInteger.One;
		bool flag = false;
		BigInteger val6 = BigInteger.Zero;
		Random val7 = new Random(0);
		for (int i = 0; i < 100; i++)
		{
			if (flag)
			{
				break;
			}
			BigInteger bigInteger;
			do
			{
				val7.NextBytes(array);
				bigInteger = global::System.ReadOnlySpan<byte>.op_Implicit(array).GetBigInteger();
			}
			while (bigInteger >= n);
			val6 = BigInteger.ModPow(bigInteger, val4, n);
			if (((BigInteger)(ref val6)).IsOne || val6 == val5)
			{
				i--;
				continue;
			}
			BigInteger val8 = BigInteger.One;
			while (val8 < val3)
			{
				BigInteger val9 = BigInteger.ModPow(val6, val2, n);
				if (((BigInteger)(ref val9)).IsOne)
				{
					flag = true;
					break;
				}
				if (val9 == val5)
				{
					break;
				}
				val6 = val9;
				val8 = BigInteger.op_Increment(val8);
			}
		}
		if (!flag)
		{
			throw new InvalidOperationException("Prime factors not found");
		}
		BigInteger val10 = BigInteger.GreatestCommonDivisor(val6 - BigInteger.One, n);
		BigInteger val11 = n / val10;
		return new ValueTuple<BigInteger, BigInteger>(val10, val11);
	}

	private static BigInteger GetBigInteger(this global::System.ReadOnlySpan<byte> bytes)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		byte[] array = new byte[bytes.Length + 1];
		bytes.CopyTo(MemoryExtensions.AsSpan<byte>(array, 1));
		global::System.Array.Reverse<byte>(array);
		return new BigInteger(array);
	}

	private static byte[] GetBytes(this BigInteger value, int size)
	{
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		byte[] array = ((BigInteger)(ref value)).ToByteArray();
		if (size == -1)
		{
			size = array.Length;
		}
		if (array.Length > size + 1)
		{
			throw new InvalidOperationException($"Cannot squeeze value {value} to {size} bytes from {array.Length}.");
		}
		if (array.Length == size + 1 && array[array.Length - 1] != 0)
		{
			throw new InvalidOperationException($"Cannot squeeze value {value} to {size} bytes from {array.Length}.");
		}
		global::System.Array.Resize<byte>(ref array, size);
		global::System.Array.Reverse<byte>(array);
		return array;
	}

	private static BigInteger ModInverse(BigInteger e, BigInteger n)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		BigInteger val = n;
		BigInteger val2 = e;
		BigInteger val3 = BigInteger.op_Implicit(0);
		BigInteger val4 = BigInteger.op_Implicit(1);
		while (val2 != 0L)
		{
			BigInteger val5 = val / val2;
			BigInteger val6 = val3;
			val3 = val4;
			val4 = val6 - val5 * val4;
			BigInteger val7 = val;
			val = val2;
			val2 = val7 - val5 * val2;
		}
		if (val3 < 0L)
		{
			val3 += n;
		}
		return val3;
	}
}
