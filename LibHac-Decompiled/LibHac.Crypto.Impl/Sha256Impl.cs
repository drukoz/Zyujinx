using System;
using System.Security.Cryptography;
using LibHac.Common;

namespace LibHac.Crypto.Impl;

public struct Sha256Impl
{
	private SHA256 _baseHash;

	private HashState _state;

	public void Initialize()
	{
		if (_state == HashState.Initial)
		{
			_baseHash = SHA256.Create();
		}
		else
		{
			((HashAlgorithm)_baseHash).Initialize();
		}
		_state = HashState.Initialized;
	}

	public void Update(global::System.ReadOnlySpan<byte> data)
	{
		RentedArray<byte> rentedArray = new RentedArray<byte>(data.Length);
		try
		{
			data.CopyTo(rentedArray.Span);
			((HashAlgorithm)_baseHash).TransformBlock(rentedArray.Array, 0, data.Length, (byte[])null, 0);
		}
		finally
		{
			rentedArray.Dispose();
		}
	}

	public void GetHash(global::System.Span<byte> hashBuffer)
	{
		if (_state == HashState.Initialized)
		{
			((HashAlgorithm)_baseHash).TransformFinalBlock(global::System.Array.Empty<byte>(), 0, 0);
			_state = HashState.Done;
		}
		MemoryExtensions.CopyTo<byte>(((HashAlgorithm)_baseHash).Hash, hashBuffer);
	}
}
