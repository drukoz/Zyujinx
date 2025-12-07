using System;
using LibHac.Crypto.Impl;

namespace LibHac.Crypto;

public class Sha256Generator : IHash
{
	public const int HashSize = 32;

	private Sha256Impl _baseHash;

	public Sha256Generator()
	{
		_baseHash = default(Sha256Impl);
	}

	public void Initialize()
	{
		_baseHash.Initialize();
	}

	public void Update(global::System.ReadOnlySpan<byte> data)
	{
		_baseHash.Update(data);
	}

	public void GetHash(global::System.Span<byte> hashBuffer)
	{
		_baseHash.GetHash(hashBuffer);
	}
}
