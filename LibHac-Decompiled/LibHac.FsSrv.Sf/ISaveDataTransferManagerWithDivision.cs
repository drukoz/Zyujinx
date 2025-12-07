using System;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Ncm;
using LibHac.Sf;

namespace LibHac.FsSrv.Sf;

public interface ISaveDataTransferManagerWithDivision : global::System.IDisposable
{
	Result GetChallenge(OutBuffer challenge);

	Result SetKeySeedPackage(InBuffer keySeedPackage);

	Result OpenSaveDataExporter(ref SharedRef<ISaveDataDivisionExporter> outExporter, SaveDataSpaceId spaceId, ulong saveDataId);

	Result OpenSaveDataExporterForDiffExport(ref SharedRef<ISaveDataDivisionExporter> outExporter, InBuffer initialData, SaveDataSpaceId spaceId, ulong saveDataId);

	Result OpenSaveDataExporterByContext(ref SharedRef<ISaveDataDivisionExporter> outExporter, InBuffer exportContext);

	Result OpenSaveDataImporterDeprecated(ref SharedRef<ISaveDataDivisionImporter> outImporter, InBuffer initialData, in UserId userId, SaveDataSpaceId spaceId);

	Result OpenSaveDataImporterForDiffImport(ref SharedRef<ISaveDataDivisionImporter> outImporter, InBuffer initialData, SaveDataSpaceId spaceId, ulong saveDataId);

	Result OpenSaveDataImporterForDuplicateDiffImport(ref SharedRef<ISaveDataDivisionImporter> outImporter, InBuffer initialData, SaveDataSpaceId spaceId, ulong saveDataId);

	Result OpenSaveDataImporter(ref SharedRef<ISaveDataDivisionImporter> outImporter, InBuffer initialData, in SaveDataCreationInfo2 creationInfo, SaveDataSpaceId spaceId, bool useSwap);

	Result OpenSaveDataImporterByContext(ref SharedRef<ISaveDataDivisionImporter> outImporter, InBuffer importContext);

	Result CancelSuspendingImport(LibHac.Ncm.ApplicationId applicationId, in UserId userId);

	Result CancelSuspendingImportByAttribute(in SaveDataAttribute attribute);

	Result SwapSecondary(in SaveDataAttribute attribute, bool doSwap, long primaryCommitId);
}
