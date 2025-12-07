using System;
using LibHac.Sf;

namespace LibHac.FsSrv.Sf;

public interface ISaveDataChunkExporter : global::System.IDisposable
{
	Result Pull(out ulong outBytesRead, OutBuffer buffer, ulong size);

	Result GetRestRawDataSize(out long outRemainingSize);
}
