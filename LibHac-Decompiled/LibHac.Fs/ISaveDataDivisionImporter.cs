using System;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs.Impl;
using LibHac.Time;

namespace LibHac.Fs;

public interface ISaveDataDivisionImporter : global::System.IDisposable
{
	public struct ImportContext
	{
		public Array16384<byte> Value;
	}

	Result OpenSaveDataDiffChunkIterator(ref UniqueRef<ISaveDataChunkIterator> outIterator);

	Result InitializeImport(out long remaining, long sizeToProcess);

	Result FinalizeImport();

	Result FinalizeImportWithoutSwap();

	Result CancelImport();

	Result GetImportContext(out ImportContext outContext);

	Result SuspendImport();

	Result OpenSaveDataChunkImporter(ref UniqueRef<ISaveDataChunkImporter> outImporter, ushort chunkId);

	Result GetImportInitialDataAad(out InitialDataAad outInitialDataAad);

	Result GetSaveDataCommitId(out long outCommitId);

	Result GetSaveDataTimeStamp(out PosixTime outTimeStamp);

	Result GetReportInfo(out ImportReportInfo outReportInfo);
}
