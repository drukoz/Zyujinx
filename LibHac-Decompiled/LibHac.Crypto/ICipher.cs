using System;

namespace LibHac.Crypto;

public interface ICipher
{
	int Transform(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output);
}
