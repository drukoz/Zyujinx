using System;
using LibHac.Crypto.Impl;

namespace LibHac.Crypto;

public static class Sha256
{
	public const int DigestSize = 32;

	/// <summary>
	/// Creates an uninitialized SHA-256 <see cref="T:LibHac.Crypto.IHash" /> object.
	/// </summary>
	/// <returns> The new uninitialized SHA-256 <see cref="T:LibHac.Crypto.IHash" /> object.</returns>
	public static IHash CreateSha256Generator()
	{
		return new Sha256Generator();
	}

	public static void GenerateSha256Hash(global::System.ReadOnlySpan<byte> data, global::System.Span<byte> hashBuffer)
	{
		Sha256Impl sha256Impl = default(Sha256Impl);
		sha256Impl.Initialize();
		sha256Impl.Update(data);
		sha256Impl.GetHash(hashBuffer);
	}
}
