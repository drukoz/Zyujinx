using System;

namespace LibHac.FsSystem;

public interface IMacGenerator
{
	Result Generate(global::System.Span<byte> macDestBuffer, global::System.ReadOnlySpan<byte> data);
}
