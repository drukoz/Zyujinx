using System;
using LibHac.Common;
using LibHac.Fs.Impl;
using LibHac.Sf;

namespace LibHac.FsSrv.Sf;

public interface ISaveDataDivisionExporter : global::System.IDisposable
{
	Result SetDivisionCount(int divisionCount);

	Result ReadSaveDataExtraData(OutBuffer outExtraData);

	Result OpenSaveDataDiffChunkIterator(ref SharedRef<ISaveDataChunkIterator> outIterator);

	Result OpenSaveDataChunkExporter(ref SharedRef<ISaveDataChunkExporter> outExporter, uint chunkId);

	Result CancelExport();

	Result SuspendExport(OutBuffer outExportContext);

	Result GetKeySeed(out KeySeed outKeySeed);

	Result GetInitialDataMac(out InitialDataMac outInitialDataMac);

	Result FinalizeExport();

	Result GetInitialDataMacKeyGeneration(out int outKeyGeneration);

	Result GetImportInitialDataAad(out InitialDataAad outInitialDataAad);

	Result SetExportInitialDataAad(in InitialDataAad initialDataAad);

	Result GetReportInfo(out ExportReportInfo outReportInfo);
}
