using System;
using System.Runtime.CompilerServices;

namespace LibHac.FsSystem;

[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
public ref struct DecompressionTask
{
	public global::System.Span<byte> Destination;

	public global::System.ReadOnlySpan<byte> Source;
}
