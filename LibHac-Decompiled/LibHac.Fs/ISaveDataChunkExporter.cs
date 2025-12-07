using System;

namespace LibHac.Fs;

public interface ISaveDataChunkExporter : global::System.IDisposable
{
	Result Pull(out ulong outPulledSize, global::System.Span<byte> destination);

	long GetRestRawDataSize();
}
