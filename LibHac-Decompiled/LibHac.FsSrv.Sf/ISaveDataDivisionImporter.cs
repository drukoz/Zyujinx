using System;
using LibHac.Common;
using LibHac.Fs.Impl;
using LibHac.Sf;

namespace LibHac.FsSrv.Sf;

public interface ISaveDataDivisionImporter : global::System.IDisposable
{
	Result ReadSaveDataExtraData(OutBuffer outExtraData);

	Result OpenSaveDataDiffChunkIterator(ref SharedRef<ISaveDataChunkIterator> outIterator);

	Result InitializeImport(out long outRemaining, long sizeToProcess);

	Result FinalizeImport();

	Result CancelImport();

	Result GetImportContext(OutBuffer outImportContext);

	Result SuspendImport();

	Result FinalizeImportWithoutSwap();

	Result OpenSaveDataChunkImporter(ref SharedRef<ISaveDataChunkImporter> outImporter, uint chunkId);

	Result GetImportInitialDataAad(out InitialDataAad outInitialDataAad);

	Result GetReportInfo(out ImportReportInfo outReportInfo);
}
