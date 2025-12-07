using System;
using LibHac.Fs;
using LibHac.Sf;

namespace LibHac.FsSrv.Sf;

public interface ISaveDataImporter : global::System.IDisposable
{
	Result GetSaveDataInfo(out SaveDataInfo outInfo);

	Result GetRestSize(out ulong outRemainingSize);

	Result Push(InBuffer buffer);

	Result FinalizeImport();
}
