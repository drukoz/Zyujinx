using System;

namespace LibHac.Fs;

public interface ISaveDataChunkImporter : global::System.IDisposable
{
	Result Push(global::System.ReadOnlySpan<byte> source);
}
