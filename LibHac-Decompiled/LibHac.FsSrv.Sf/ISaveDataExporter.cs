using System;
using LibHac.Fs;
using LibHac.Sf;

namespace LibHac.FsSrv.Sf;

public interface ISaveDataExporter : global::System.IDisposable
{
	Result GetSaveDataInfo(out SaveDataInfo outInfo);

	Result GetRestSize(out ulong outRemainingSize);

	Result Pull(out ulong outBytesRead, OutBuffer buffer);

	Result PullInitialData(OutBuffer initialDataBuffer);
}
