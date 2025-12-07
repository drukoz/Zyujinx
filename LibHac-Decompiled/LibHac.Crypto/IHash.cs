using System;

namespace LibHac.Crypto;

public interface IHash
{
	void Initialize();

	void Update(global::System.ReadOnlySpan<byte> data);

	void GetHash(global::System.Span<byte> hashBuffer);
}
