using System;
using System.Security.Cryptography;
using LibHac.Diag;

namespace LibHac.Crypto;

public static class HmacSha256
{
	public const int HashSize = 32;

	public static void GenerateHmacSha256(global::System.Span<byte> outMac, global::System.ReadOnlySpan<byte> data, global::System.ReadOnlySpan<byte> key)
	{
		int num = default(int);
		Abort.DoAbortUnless(HMACSHA256.TryHashData(key, data, outMac, ref num) && num == 32);
	}
}
