using System;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSystem;
using LibHac.FsSystem.Save;

namespace LibHac.FsSrv.FsCreator;

internal static class _003CSaveDataFileSystemCreator_003EF0149D3DF763F530D67FED1EA81670EAD73AE7D9420EDB8E9000E5F2D1F2C26E3__Anonymous
{
	public static Result GetSaveDataFormatType(out SaveDataFormatType outFormatType, IStorage saveImageStorage, IBufferManager bufferManager, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, uint minimumVersion)
	{
		UnsafeHelpers.SkipParamInit<SaveDataFormatType>(out outFormatType);
		long size;
		Result size2 = saveImageStorage.GetSize(out size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		ValueSubStorage saveImageStorage2 = new ValueSubStorage(saveImageStorage, 0L, size);
		try
		{
			Result result = JournalIntegritySaveDataFileSystem.VerifyMasterHeader(in saveImageStorage2, bufferManager, macGenerator, hashGeneratorFactorySelector, minimumVersion);
			if (result.IsSuccess())
			{
				outFormatType = SaveDataFormatType.Normal;
				return Result.Success;
			}
			if (IntegritySaveDataFileSystem.VerifyMasterHeader(in saveImageStorage2, bufferManager, macGenerator, hashGeneratorFactorySelector).IsSuccess())
			{
				outFormatType = SaveDataFormatType.NoJournal;
				return Result.Success;
			}
			return result.Miss();
		}
		finally
		{
			((global::System.IDisposable)saveImageStorage2).Dispose();
		}
	}
}
