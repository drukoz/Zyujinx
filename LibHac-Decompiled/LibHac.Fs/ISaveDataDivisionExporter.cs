using System;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs.Impl;
using LibHac.Time;

namespace LibHac.Fs;

public interface ISaveDataDivisionExporter : global::System.IDisposable
{
	public struct ExportContext
	{
		public Array16384<byte> Value;
	}

	Result SetDivisionCount(int divisionCount);

	Result OpenSaveDataDiffChunkIterator(ref UniqueRef<ISaveDataChunkIterator> outIterator);

	Result OpenSaveDataChunkExporter(ref UniqueRef<ISaveDataChunkExporter> outExporter, ushort chunkId);

	Result GetKeySeed(out KeySeed outKeySeed);

	Result GetInitialDataMac(out InitialDataMac outInitialDataMac);

	Result GetInitialDataMacKeyGeneration(out int outKeyGeneration);

	Result FinalizeExport();

	Result CancelExport();

	Result SuspendExport(out ExportContext outContext);

	Result GetImportInitialDataAad(out InitialDataAad outInitialDataAad);

	Result SetExportInitialDataAad(in InitialDataAad initialDataAad);

	Result GetSaveDataCommitId(out long outCommitId);

	Result GetSaveDataTimeStamp(out PosixTime outTimeStamp);

	Result GetReportInfo(out ExportReportInfo outReportInfo);
}
