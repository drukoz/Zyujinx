using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Diag;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSrv.FsCreator;
using LibHac.FsSrv.Impl;
using LibHac.FsSystem;
using LibHac.FsSystem.Save;
using LibHac.Ncm;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.FsSrv;

/// <summary>
/// Handles the lower-level operations on save data.
/// <see cref="T:LibHac.FsSrv.SaveDataFileSystemService" /> uses this class to provide save data APIs at a higher level of abstraction.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class SaveDataFileSystemServiceImpl : global::System.IDisposable
{
	private class TimeStampGetter : ISaveDataCommitTimeStampGetter
	{
		private SaveDataFileSystemServiceImpl _saveService;

		public TimeStampGetter(SaveDataFileSystemServiceImpl saveService)
		{
			_saveService = saveService;
		}

		public Result Get(out long timeStamp)
		{
			return _saveService.GetSaveDataCommitTimeStamp(out timeStamp).Ret();
		}
	}

	public struct Configuration
	{
		public BaseFileSystemServiceImpl BaseFsService;

		public TimeServiceImpl TimeService;

		public ILocalFileSystemCreator LocalFsCreator;

		public ITargetManagerFileSystemCreator TargetManagerFsCreator;

		public ISaveDataFileSystemCreator SaveFsCreator;

		public IEncryptedFileSystemCreator EncryptedFsCreator;

		public ProgramRegistryServiceImpl ProgramRegistryService;

		public IBufferManager BufferManager;

		public RandomDataGenerator GenerateRandomData;

		public SaveDataTransferCryptoConfiguration SaveTransferCryptoConfig;

		public int SaveDataFileSystemCacheCount;

		public Func<bool> IsPseudoSaveData;

		public ISaveDataIndexerManager SaveIndexerManager;

		public DebugConfigurationServiceImpl DebugConfigService;

		public uint JournalIntegritySaveDataVersion;

		public uint JournalIntegritySupportedVersionMin;

		public uint JournalIntegritySupportedVersionMax;

		public uint IntegritySaveDataVersion;

		public uint IntegritySupportedVersionMin;

		public uint IntegritySupportedVersionMax;

		public FileSystemServer FsServer;
	}

	private static readonly bool UseTargetManager = true;

	private Configuration _config;

	private EncryptionSeed _encryptionSeed;

	private SaveDataFileSystemCacheManager _saveFileSystemCacheManager;

	private SaveDataExtraDataAccessorCacheManager _saveExtraDataCacheManager;

	private SaveDataPorterManager _saveDataPorterManager;

	private bool _isSdCardAccessible;

	private Optional<uint> _integritySaveDataVersion;

	private Optional<uint> _journalIntegritySaveDataVersion;

	private TimeStampGetter _timeStampGetter;

	internal HorizonClient Hos => _config.FsServer.Hos;

	internal FileSystemServer FsServer => _config.FsServer;

	public SaveDataFileSystemServiceImpl(in Configuration configuration)
	{
		_config = configuration;
		_saveFileSystemCacheManager = new SaveDataFileSystemCacheManager();
		_saveExtraDataCacheManager = new SaveDataExtraDataAccessorCacheManager();
		_saveDataPorterManager = new SaveDataPorterManager();
		_isSdCardAccessible = false;
		_integritySaveDataVersion = default(Optional<uint>);
		_journalIntegritySaveDataVersion = default(Optional<uint>);
		_timeStampGetter = new TimeStampGetter(this);
		Abort.DoAbortUnless(_saveFileSystemCacheManager.Initialize(_config.SaveDataFileSystemCacheCount).IsSuccess());
		IntegritySaveDataFileSystem.SetVersionSupported(_config.FsServer, _config.IntegritySupportedVersionMin, _config.IntegritySupportedVersionMax);
		JournalIntegritySaveDataFileSystem.SetVersionSupported(_config.FsServer, _config.JournalIntegritySupportedVersionMin, _config.JournalIntegritySupportedVersionMax);
	}

	public void Dispose()
	{
		_saveFileSystemCacheManager.Dispose();
		_saveExtraDataCacheManager.Dispose();
	}

	public DebugConfigurationServiceImpl GetDebugConfigurationService()
	{
		return _config.DebugConfigService;
	}

	public void SetIntegritySaveDataVersion(uint version)
	{
		_integritySaveDataVersion.Set(version);
	}

	public void SetJournalIntegritySaveDataVersion(uint version)
	{
		_journalIntegritySaveDataVersion.Set(version);
	}

	public uint GetIntegritySaveDataVersion()
	{
		if (_integritySaveDataVersion.HasValue)
		{
			return _integritySaveDataVersion.Value;
		}
		return _config.IntegritySaveDataVersion;
	}

	public uint GetJournalIntegritySaveDataVersion()
	{
		if (_journalIntegritySaveDataVersion.HasValue)
		{
			return _journalIntegritySaveDataVersion.Value;
		}
		return _config.JournalIntegritySaveDataVersion;
	}

	public Result DoesSaveDataEntityExist(out bool exists, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		UnsafeHelpers.SkipParamInit<bool>(out exists);
		using SharedRef<IFileSystem> sharedRef = default(SharedRef<IFileSystem>);
		Result result = OpenSaveDataDirectoryFileSystem(ref sharedRef.Ref, spaceId, saveDataId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		Array18<byte> buffer = default(Array18<byte>);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array18<byte>>(ref buffer);
		Path path = new Path();
		try
		{
			result = PathFunctions.SetUpFixedPathSaveId(ref path.Ref(), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array18<byte>, byte>(ref buffer, 18), saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = sharedRef.Get.GetEntryType(out var _, ref path);
			if (result.IsSuccess())
			{
				exists = true;
				return Result.Success;
			}
			if (ResultFs.PathNotFound.Includes(result))
			{
				exists = false;
				return Result.Success;
			}
			return result.Miss();
		}
		finally
		{
			path.Dispose();
		}
	}

	private Result GetSaveDataCommitTimeStamp(out long timeStamp)
	{
		return _config.TimeService.GetCurrentPosixTime(out timeStamp).Ret();
	}

	public Result OpenSaveDataFile(ref SharedRef<IFile> outFile, SaveDataSpaceId spaceId, ulong saveDataId, OpenMode openMode)
	{
		SharedRef<IFileSystem> fileSystem = default(SharedRef<IFileSystem>);
		try
		{
			Result result = OpenSaveDataDirectoryFileSystem(ref fileSystem.Ref, spaceId, saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using SharedRef<IFile> sharedRef = default(SharedRef<IFile>);
			_saveFileSystemCacheManager.Unregister(spaceId, saveDataId);
			result = _config.SaveFsCreator.CreateRaw(ref sharedRef.Ref, ref fileSystem, saveDataId, openMode);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			outFile.SetByMove(ref sharedRef.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)fileSystem).Dispose();
		}
	}

	public Result OpenSaveDataFileSystem(ref SharedRef<IFileSystem> outFileSystem, SaveDataSpaceId spaceId, ulong saveDataId, [In][RequiresLocation] ref Path saveDataRootPath, bool openReadOnly, SaveDataType type, bool cacheExtraData)
	{
		SharedRef<IFileSystem> baseFileSystem = default(SharedRef<IFileSystem>);
		try
		{
			Result result = OpenSaveDataDirectoryFileSystem(ref baseFileSystem.Ref, spaceId, saveDataId, ref saveDataRootPath, allowEmulatedSave: true);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			bool flag = IsAllowedDirectorySaveData(spaceId, ref saveDataRootPath);
			if (flag)
			{
				Array18<byte> buffer = default(Array18<byte>);
				global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array18<byte>>(ref buffer);
				Path path = new Path();
				try
				{
					result = PathFunctions.SetUpFixedPathSaveId(ref path.Ref(), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array18<byte>, byte>(ref buffer, 18), saveDataId);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					result = LibHac.FsSystem.Utility.EnsureDirectory(baseFileSystem.Get, ref path);
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				finally
				{
					path.Dispose();
				}
			}
			SharedRef<ISaveDataFileSystem> other = default(SharedRef<ISaveDataFileSystem>);
			try
			{
				UniqueLockRef<SdkRecursiveMutexType> scopedLock = _saveFileSystemCacheManager.GetScopedLock();
				try
				{
					UniqueLockRef<SdkRecursiveMutexType> scopedLock2 = _saveExtraDataCacheManager.GetScopedLock();
					try
					{
						if (flag || !_saveFileSystemCacheManager.GetCache(ref other.Ref, spaceId, saveDataId))
						{
							bool isDeviceUniqueMac = _003CSaveDataFileSystemServiceImpl_003EFDCD8F6565F12E11E97235656A078822C30FD522D797E50D03927E5AA2331C337__Anonymous.IsDeviceUniqueMac(spaceId);
							bool isJournalingSupported = SaveDataProperties.IsJournalingSupported(type);
							bool isMultiCommitSupported = SaveDataProperties.IsMultiCommitSupported(type);
							bool openShared = SaveDataProperties.IsSharedOpenNeeded(type);
							bool isReconstructible = SaveDataProperties.IsReconstructible(type, spaceId);
							result = _config.SaveFsCreator.Create(ref other.Ref, ref baseFileSystem, spaceId, saveDataId, flag, isDeviceUniqueMac, isJournalingSupported, isMultiCommitSupported, openReadOnly, openShared, _timeStampGetter, isReconstructible);
							if (result.IsFailure())
							{
								return result.Miss();
							}
						}
						if (!flag && cacheExtraData)
						{
							SharedRef<ISaveDataExtraDataAccessor> accessor = SharedRef<ISaveDataExtraDataAccessor>.CreateCopy(ref other);
							try
							{
								result = _saveExtraDataCacheManager.Register(ref accessor, spaceId, saveDataId);
								if (result.IsFailure())
								{
									return result.Miss();
								}
							}
							finally
							{
								((global::System.IDisposable)accessor).Dispose();
							}
						}
					}
					finally
					{
						scopedLock2.Dispose();
					}
				}
				finally
				{
					scopedLock.Dispose();
				}
				using SharedRef<SaveDataFileSystemCacheRegister> sharedRef = new SharedRef<SaveDataFileSystemCacheRegister>(new SaveDataFileSystemCacheRegister(ref other, _saveFileSystemCacheManager, spaceId, saveDataId));
				if (openReadOnly)
				{
					SharedRef<IFileSystem> baseFileSystem2 = SharedRef<IFileSystem>.CreateMove(ref sharedRef.Ref);
					try
					{
						using SharedRef<ReadOnlyFileSystem> sharedRef2 = new SharedRef<ReadOnlyFileSystem>(new ReadOnlyFileSystem(ref baseFileSystem2));
						if (!sharedRef2.HasValue)
						{
							return ResultFs.AllocationMemoryFailedInSaveDataFileSystemServiceImplB.Log();
						}
						outFileSystem.SetByMove(ref sharedRef2.Ref);
					}
					finally
					{
						((global::System.IDisposable)baseFileSystem2).Dispose();
					}
				}
				else
				{
					outFileSystem.SetByMove(ref sharedRef.Ref);
				}
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)other).Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)baseFileSystem).Dispose();
		}
	}

	public Result OpenSaveDataMetaDirectoryFileSystem(ref SharedRef<IFileSystem> outFileSystem, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		Array27<byte> buffer = default(Array27<byte>);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array27<byte>>(ref buffer);
		Path path = new Path();
		try
		{
			Result result = PathFunctions.SetUpFixedPathSaveMetaDir(ref path.Ref(), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array27<byte>, byte>(ref buffer, 27), saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return OpenSaveDataDirectoryFileSystemImpl(ref outFileSystem, spaceId, saveDataId, ref path).Ret();
		}
		finally
		{
			path.Dispose();
		}
	}

	public Result OpenSaveDataInternalStorageFileSystem(ref SharedRef<IFileSystem> outFileSystem, SaveDataSpaceId spaceId, ulong saveDataId, [In][RequiresLocation] ref Path saveDataRootPath, bool useSecondMacKey, bool isReconstructible)
	{
		SharedRef<IFileSystem> baseFileSystem = default(SharedRef<IFileSystem>);
		try
		{
			Result result = OpenSaveDataDirectoryFileSystem(ref baseFileSystem.Ref, spaceId, saveDataId, ref saveDataRootPath, allowEmulatedSave: true);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			UniqueLockRef<SdkRecursiveMutexType> scopedLock = _saveFileSystemCacheManager.GetScopedLock();
			try
			{
				UniqueLockRef<SdkRecursiveMutexType> scopedLock2 = _saveExtraDataCacheManager.GetScopedLock();
				try
				{
					_saveFileSystemCacheManager.Unregister(spaceId, saveDataId);
					using SharedRef<IFileSystem> sharedRef = default(SharedRef<IFileSystem>);
					result = _config.SaveFsCreator.CreateInternalStorage(ref sharedRef.Ref, ref baseFileSystem, spaceId, saveDataId, _003CSaveDataFileSystemServiceImpl_003EFDCD8F6565F12E11E97235656A078822C30FD522D797E50D03927E5AA2331C337__Anonymous.IsDeviceUniqueMac(spaceId), useSecondMacKey, _timeStampGetter, isReconstructible);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					outFileSystem.SetByMove(ref sharedRef.Ref);
					return Result.Success;
				}
				finally
				{
					scopedLock2.Dispose();
				}
			}
			finally
			{
				scopedLock.Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)baseFileSystem).Dispose();
		}
	}

	private Result OpenSaveDataImageFile(ref UniqueRef<IFile> outFile, SaveDataSpaceId spaceId, ulong saveDataId, [In][RequiresLocation] ref Path saveDataRootPath)
	{
		Array18<byte> buffer = default(Array18<byte>);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array18<byte>>(ref buffer);
		using SharedRef<IFileSystem> sharedRef = default(SharedRef<IFileSystem>);
		Result result = OpenSaveDataDirectoryFileSystem(ref sharedRef.Ref, spaceId, saveDataId, ref saveDataRootPath, allowEmulatedSave: true);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		Path path = new Path();
		try
		{
			result = PathFunctions.SetUpFixedPathSaveId(ref path.Ref(), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array18<byte>, byte>(ref buffer, 18), saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = sharedRef.Get.GetEntryType(out var entryType, ref path);
			if (result.IsFailure())
			{
				if (ResultFs.PathNotFound.Includes(result))
				{
					return ResultFs.TargetNotFound.LogConverted(result);
				}
				return result.Miss();
			}
			if (entryType == DirectoryEntryType.File)
			{
				result = sharedRef.Get.OpenFile(ref outFile.Ref, ref path, OpenMode.ReadWrite);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			return ResultFs.IncompatiblePath.Log();
		}
		finally
		{
			path.Dispose();
		}
	}

	private Result OpenSaveDataExtensionContextFile(ref UniqueRef<IFile> outFile, IFile saveDataFile, ulong saveDataId, SaveDataSpaceId spaceId, long dataSize, long journalSize, bool createIfMissing, bool isReconstructible)
	{
		Result result = OpenSaveDataMeta(ref outFile.Ref, saveDataId, spaceId, SaveDataMetaType.ExtensionContext);
		if (result.IsFailure())
		{
			if (!ResultFs.PathNotFound.Includes(result))
			{
				return result.Miss();
			}
			if (!createIfMissing)
			{
				return result.Rethrow();
			}
			SharedRef<IStorage> baseStorage = new SharedRef<IStorage>(new FileStorage(saveDataFile));
			try
			{
				using SharedRef<ISaveDataExtraDataAccessor> sharedRef = default(SharedRef<ISaveDataExtraDataAccessor>);
				Result result2 = _config.SaveFsCreator.CreateExtraDataAccessor(ref sharedRef.Ref, ref baseStorage, _003CSaveDataFileSystemServiceImpl_003EFDCD8F6565F12E11E97235656A078822C30FD522D797E50D03927E5AA2331C337__Anonymous.IsDeviceUniqueMac(spaceId), isIntegritySaveData: true, isReconstructible);
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
				result2 = sharedRef.Get.ReadExtraData(out var extraData);
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
				if (dataSize < extraData.DataSize || journalSize < extraData.JournalSize)
				{
					return ResultFs.InvalidSize.Log();
				}
				SaveDataExtender saveDataExtender = new SaveDataExtender();
				result2 = _config.SaveFsCreator.ExtractSaveDataParameters(out var outParams, baseStorage.Get, _003CSaveDataFileSystemServiceImpl_003EFDCD8F6565F12E11E97235656A078822C30FD522D797E50D03927E5AA2331C337__Anonymous.IsDeviceUniqueMac(spaceId), isReconstructible);
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
				result2 = saveDataExtender.InitializeContext(in outParams, dataSize, journalSize);
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
				long metaFileSize = SaveDataExtender.QueryContextSize() + saveDataExtender.GetLogSize();
				result2 = CreateSaveDataMeta(saveDataId, spaceId, SaveDataMetaType.ExtensionContext, metaFileSize);
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
				result2 = OpenSaveDataMeta(ref outFile.Ref, saveDataId, spaceId, SaveDataMetaType.ExtensionContext);
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
				using FileStorage contextStorage = new FileStorage(outFile.Get);
				saveDataExtender.WriteContext(contextStorage).IgnoreResult();
			}
			finally
			{
				((global::System.IDisposable)baseStorage).Dispose();
			}
		}
		return Result.Success;
	}

	public Result StartExtendSaveDataFileSystem(out long extendedTotalSize, ulong saveDataId, SaveDataSpaceId spaceId, SaveDataType type, long dataSize, long journalSize, [In][RequiresLocation] ref Path saveDataRootPath)
	{
		return ExtendSaveDataFileSystemCore(out extendedTotalSize, saveDataId, spaceId, type, dataSize, journalSize, ref saveDataRootPath, isExtensionStart: true).Ret();
	}

	public Result ResumeExtendSaveDataFileSystem(out long extendedTotalSize, ulong saveDataId, SaveDataSpaceId spaceId, SaveDataType type, [In][RequiresLocation] ref Path saveDataRootPath)
	{
		return ExtendSaveDataFileSystemCore(out extendedTotalSize, saveDataId, spaceId, type, 0L, 0L, ref saveDataRootPath, isExtensionStart: false).Ret();
	}

	private Result ExtendSaveDataFileSystemCore(out long extendedTotalSize, ulong saveDataId, SaveDataSpaceId spaceId, SaveDataType type, long dataSize, long journalSize, [In][RequiresLocation] ref Path saveDataRootPath, bool isExtensionStart)
	{
		UnsafeHelpers.SkipParamInit<long>(out extendedTotalSize);
		_saveFileSystemCacheManager.Unregister(spaceId, saveDataId);
		using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
		using UniqueRef<IFile> uniqueRef2 = default(UniqueRef<IFile>);
		Result result = OpenSaveDataImageFile(ref uniqueRef.Ref, spaceId, saveDataId, ref saveDataRootPath);
		Result result2;
		if (result.IsFailure())
		{
			if (ResultFs.IncompatiblePath.Includes(result))
			{
				result2 = ReadSaveDataFileSystemExtraData(out var extraData, spaceId, saveDataId, type, ref saveDataRootPath);
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
				extraData.DataSize = dataSize;
				extraData.JournalSize = journalSize;
				result2 = WriteSaveDataFileSystemExtraData(spaceId, saveDataId, in extraData, ref saveDataRootPath, type, updateTimeStamp: true);
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
				return Result.Success;
			}
			return result.Miss();
		}
		result2 = OpenSaveDataExtensionContextFile(ref uniqueRef2.Ref, uniqueRef.Get, saveDataId, spaceId, dataSize, journalSize, isExtensionStart, SaveDataProperties.IsReconstructible(type, spaceId));
		if (result2.IsFailure())
		{
			return result2.Miss();
		}
		SharedRef<IStorage> baseStorage = new SharedRef<IStorage>(new FileStorage(uniqueRef.Get));
		try
		{
			FileStorage fileStorage = new FileStorage(uniqueRef2.Get);
			SaveDataExtender saveDataExtender = new SaveDataExtender();
			result2 = saveDataExtender.ReadContext(fileStorage);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			if (isExtensionStart)
			{
				if (saveDataExtender.GetAvailableSize() != dataSize)
				{
					return ResultFs.DifferentSaveDataExtensionContextParameter.Log();
				}
				if (saveDataExtender.GetJournalSize() != journalSize)
				{
					return ResultFs.DifferentSaveDataExtensionContextParameter.Log();
				}
			}
			extendedTotalSize = saveDataExtender.GetExtendedSaveDataSize();
			result2 = baseStorage.Get.GetSize(out var size);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			if (size < extendedTotalSize)
			{
				result2 = baseStorage.Get.SetSize(extendedTotalSize);
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
			}
			ValueSubStorage baseStorage2 = new ValueSubStorage(baseStorage.Get, 0L, extendedTotalSize);
			try
			{
				ValueSubStorage logStorage = new ValueSubStorage(fileStorage, SaveDataExtender.QueryContextSize(), saveDataExtender.GetLogSize());
				try
				{
					result2 = _config.SaveFsCreator.ExtendSaveData(saveDataExtender, in baseStorage2, in logStorage, _003CSaveDataFileSystemServiceImpl_003EFDCD8F6565F12E11E97235656A078822C30FD522D797E50D03927E5AA2331C337__Anonymous.IsDeviceUniqueMac(spaceId), SaveDataProperties.IsReconstructible(type, spaceId));
					if (result2.IsFailure())
					{
						return result2.Miss();
					}
					using SharedRef<ISaveDataExtraDataAccessor> sharedRef = default(SharedRef<ISaveDataExtraDataAccessor>);
					result2 = _config.SaveFsCreator.CreateExtraDataAccessor(ref sharedRef.Ref, ref baseStorage, _003CSaveDataFileSystemServiceImpl_003EFDCD8F6565F12E11E97235656A078822C30FD522D797E50D03927E5AA2331C337__Anonymous.IsDeviceUniqueMac(spaceId), isIntegritySaveData: true, SaveDataProperties.IsReconstructible(type, spaceId));
					if (result2.IsFailure())
					{
						return result2.Miss();
					}
					result2 = sharedRef.Get.ReadExtraData(out var extraData2);
					if (result2.IsFailure())
					{
						return result2.Miss();
					}
					extraData2.DataSize = saveDataExtender.GetAvailableSize();
					extraData2.JournalSize = saveDataExtender.GetJournalSize();
					_config.GenerateRandomData(SpanHelpers.AsByteSpan<long>(ref extraData2.CommitId));
					if (GetSaveDataCommitTimeStamp(out var timeStamp).IsSuccess())
					{
						extraData2.TimeStamp = timeStamp;
					}
					result2 = sharedRef.Get.WriteExtraData(in extraData2);
					if (result2.IsFailure())
					{
						return result2.Miss();
					}
					result2 = sharedRef.Get.CommitExtraData(updateTimeStamp: true);
					if (result2.IsFailure())
					{
						return result2.Miss();
					}
					return Result.Success;
				}
				finally
				{
					((global::System.IDisposable)logStorage).Dispose();
				}
			}
			finally
			{
				((global::System.IDisposable)baseStorage2).Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)baseStorage).Dispose();
		}
	}

	public Result FinishExtendSaveDataFileSystem(ulong saveDataId, SaveDataSpaceId spaceId)
	{
		Result result = DeleteSaveDataMeta(saveDataId, spaceId, SaveDataMetaType.ExtensionContext);
		if (result.IsFailure())
		{
			if (!ResultFs.PathNotFound.Includes(result))
			{
				return result.Miss();
			}
			result.Catch().Handle();
		}
		return Result.Success;
	}

	public void RevertExtendSaveDataFileSystem(ulong saveDataId, SaveDataSpaceId spaceId, long originalSize, [In][RequiresLocation] ref Path saveDataRootPath)
	{
		using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
		if (OpenSaveDataImageFile(ref uniqueRef.Ref, spaceId, saveDataId, ref saveDataRootPath).IsSuccess())
		{
			uniqueRef.Get.SetSize(originalSize).IgnoreResult();
		}
		FinishExtendSaveDataFileSystem(saveDataId, spaceId).IgnoreResult();
	}

	public Result CreateSaveDataMeta(ulong saveDataId, SaveDataSpaceId spaceId, SaveDataMetaType metaType, long metaFileSize)
	{
		using SharedRef<IFileSystem> sharedRef = default(SharedRef<IFileSystem>);
		Result result = OpenSaveDataMetaDirectoryFileSystem(ref sharedRef.Ref, spaceId, saveDataId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		Array15<byte> buffer = default(Array15<byte>);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array15<byte>>(ref buffer);
		Path path = new Path();
		try
		{
			result = PathFunctions.SetUpFixedPathSaveMetaName(ref path.Ref(), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array15<byte>, byte>(ref buffer, 15), (uint)metaType);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = sharedRef.Get.CreateFile(ref path, metaFileSize);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			path.Dispose();
		}
	}

	public Result DeleteSaveDataMeta(ulong saveDataId, SaveDataSpaceId spaceId, SaveDataMetaType metaType)
	{
		using SharedRef<IFileSystem> sharedRef = default(SharedRef<IFileSystem>);
		Result result = OpenSaveDataMetaDirectoryFileSystem(ref sharedRef.Ref, spaceId, saveDataId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		Array15<byte> buffer = default(Array15<byte>);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array15<byte>>(ref buffer);
		Path path = new Path();
		try
		{
			result = PathFunctions.SetUpFixedPathSaveMetaName(ref path.Ref(), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array15<byte>, byte>(ref buffer, 15), (uint)metaType);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = sharedRef.Get.DeleteFile(ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			path.Dispose();
		}
	}

	public Result DeleteAllSaveDataMetas(ulong saveDataId, SaveDataSpaceId spaceId)
	{
		global::System.ReadOnlySpan<byte> pathBuffer = (global::System.ReadOnlySpan<byte>)new byte[9] { 47, 115, 97, 118, 101, 77, 101, 116, 97 };
		Array18<byte> buffer = default(Array18<byte>);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array18<byte>>(ref buffer);
		using SharedRef<IFileSystem> sharedRef = default(SharedRef<IFileSystem>);
		Path path = new Path();
		try
		{
			Result result = PathFunctions.SetUpFixedPath(ref path.Ref(), pathBuffer);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = OpenSaveDataDirectoryFileSystemImpl(ref sharedRef.Ref, spaceId, saveDataId, ref path, createIfMissing: false);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			Path path2 = new Path();
			try
			{
				PathFunctions.SetUpFixedPathSaveId(ref path2.Ref(), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array18<byte>, byte>(ref buffer, 18), saveDataId);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = sharedRef.Get.DeleteDirectoryRecursively(ref path2);
				if (result.IsFailure())
				{
					if (ResultFs.PathNotFound.Includes(result))
					{
						result.Catch().Handle();
					}
					return result.Miss();
				}
				return Result.Success;
			}
			finally
			{
				path2.Dispose();
			}
		}
		finally
		{
			path.Dispose();
		}
	}

	public Result OpenSaveDataMeta(ref UniqueRef<IFile> outMetaFile, ulong saveDataId, SaveDataSpaceId spaceId, SaveDataMetaType metaType)
	{
		using SharedRef<IFileSystem> sharedRef = default(SharedRef<IFileSystem>);
		Result result = OpenSaveDataMetaDirectoryFileSystem(ref sharedRef.Ref, spaceId, saveDataId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		Array15<byte> buffer = default(Array15<byte>);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array15<byte>>(ref buffer);
		Path path = new Path();
		try
		{
			result = PathFunctions.SetUpFixedPathSaveMetaName(ref path.Ref(), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array15<byte>, byte>(ref buffer, 15), (uint)metaType);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = sharedRef.Get.OpenFile(ref outMetaFile, ref path, OpenMode.ReadWrite);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			path.Dispose();
		}
	}

	public Result QuerySaveDataTotalSize(out long totalSize, long blockSize, long dataSize, long journalSize)
	{
		JournalIntegritySaveDataParameters journalIntegritySaveDataParameters = JournalIntegritySaveDataFileSystemDriver.SetUpSaveDataParameters(blockSize, dataSize, journalSize);
		Result result = JournalIntegritySaveDataFileSystemDriver.QueryTotalSize(out totalSize, journalIntegritySaveDataParameters.BlockSize, journalIntegritySaveDataParameters.CountDataBlock, journalIntegritySaveDataParameters.CountJournalBlock, journalIntegritySaveDataParameters.CountExpandMax, GetJournalIntegritySaveDataVersion());
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result CreateSaveDataFileSystem(ulong saveDataId, in SaveDataCreationInfo2 creationInfo, [In][RequiresLocation] ref Path saveDataRootPath, bool skipFormat)
	{
		Array18<byte> buffer = default(Array18<byte>);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array18<byte>>(ref buffer);
		long size = creationInfo.Size;
		long journalSize = creationInfo.JournalSize;
		ulong ownerId = creationInfo.OwnerId;
		SaveDataSpaceId spaceId = creationInfo.SpaceId;
		SaveDataFlags flags = creationInfo.Flags;
		using SharedRef<IFileSystem> sharedRef = default(SharedRef<IFileSystem>);
		Result result = OpenSaveDataDirectoryFileSystem(ref sharedRef.Ref, spaceId, saveDataId, ref saveDataRootPath, allowEmulatedSave: false);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		Path path = new Path();
		try
		{
			result = PathFunctions.SetUpFixedPathSaveId(ref path.Ref(), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array18<byte>, byte>(ref buffer, 18), saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			bool flag = _config.IsPseudoSaveData.Invoke();
			bool flag2 = SaveDataProperties.IsJournalingSupported(creationInfo.FormatType);
			bool flag3 = false;
			try
			{
				if (flag)
				{
					result = LibHac.FsSystem.Utility.EnsureDirectory(sharedRef.Get, ref path);
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				else
				{
					Optional<IntegritySaveDataParameters> optional = default(Optional<IntegritySaveDataParameters>);
					Optional<JournalIntegritySaveDataParameters> optional2 = default(Optional<JournalIntegritySaveDataParameters>);
					long outSizeTotal;
					if (!flag2)
					{
						IntegritySaveDataParameters value = IntegritySaveDataFileSystemDriver.SetUpSaveDataParameters(16384L, size);
						result = IntegritySaveDataFileSystemDriver.QueryTotalSize(out outSizeTotal, value.BlockSize, value.BlockCount, GetIntegritySaveDataVersion());
						if (result.IsFailure())
						{
							return result.Miss();
						}
						optional.Set(in value);
					}
					else
					{
						JournalIntegritySaveDataParameters value2 = JournalIntegritySaveDataFileSystemDriver.SetUpSaveDataParameters(16384L, size, journalSize);
						result = JournalIntegritySaveDataFileSystemDriver.QueryTotalSize(out outSizeTotal, value2.BlockSize, value2.CountDataBlock, value2.CountJournalBlock, value2.CountExpandMax, GetJournalIntegritySaveDataVersion());
						if (result.IsFailure())
						{
							return result.Miss();
						}
						optional2.Set(in value2);
					}
					result = sharedRef.Get.CreateFile(ref path, outSizeTotal);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					if (skipFormat)
					{
						return Result.Success;
					}
					using SharedRef<FileStorageBasedFileSystem> sharedRef2 = new SharedRef<FileStorageBasedFileSystem>(new FileStorageBasedFileSystem());
					if (!sharedRef2.HasValue)
					{
						return ResultFs.AllocationMemoryFailedInSaveDataFileSystemServiceImplA.Log();
					}
					result = sharedRef2.Get.Initialize(ref sharedRef.Ref, ref path, OpenMode.ReadWrite);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					if (!flag2)
					{
						IntegritySaveDataParameters valueRo = optional.ValueRo;
						ValueSubStorage saveImageStorage = new ValueSubStorage(sharedRef2.Get, 0L, outSizeTotal);
						try
						{
							result = _config.SaveFsCreator.FormatAsIntegritySaveData(in saveImageStorage, valueRo.BlockSize, valueRo.BlockCount, _config.BufferManager, _003CSaveDataFileSystemServiceImpl_003EFDCD8F6565F12E11E97235656A078822C30FD522D797E50D03927E5AA2331C337__Anonymous.IsDeviceUniqueMac(spaceId), _config.GenerateRandomData, SaveDataProperties.IsReconstructible(creationInfo.Attribute.Type, spaceId), GetIntegritySaveDataVersion());
							if (result.IsFailure())
							{
								return result.Miss();
							}
						}
						finally
						{
							((global::System.IDisposable)saveImageStorage).Dispose();
						}
					}
					else
					{
						Optional<HashSalt> optional3 = default(Optional<HashSalt>);
						if (!creationInfo.IsHashSaltEnabled)
						{
							optional3.Set();
							_config.GenerateRandomData(SpanHelpers.AsByteSpan(ref optional3.Value));
						}
						JournalIntegritySaveDataParameters valueRo2 = optional2.ValueRo;
						ValueSubStorage saveImageStorage2 = new ValueSubStorage(sharedRef2.Get, 0L, outSizeTotal);
						try
						{
							ref readonly HashSalt hashSalt = ref creationInfo.IsHashSaltEnabled ? ref creationInfo.HashSalt : ref optional3.ValueRo;
							result = _config.SaveFsCreator.Format(in saveImageStorage2, valueRo2.BlockSize, valueRo2.CountExpandMax, valueRo2.CountDataBlock, valueRo2.CountJournalBlock, _config.BufferManager, _003CSaveDataFileSystemServiceImpl_003EFDCD8F6565F12E11E97235656A078822C30FD522D797E50D03927E5AA2331C337__Anonymous.IsDeviceUniqueMac(spaceId), in hashSalt, _config.GenerateRandomData, SaveDataProperties.IsReconstructible(creationInfo.Attribute.Type, spaceId), GetJournalIntegritySaveDataVersion());
							if (result.IsFailure())
							{
								return result.Miss();
							}
						}
						finally
						{
							((global::System.IDisposable)saveImageStorage2).Dispose();
						}
					}
				}
				SaveDataExtraData extraData = default(SaveDataExtraData);
				extraData.Attribute = creationInfo.Attribute;
				extraData.OwnerId = ownerId;
				if (GetSaveDataCommitTimeStamp(out extraData.TimeStamp).IsFailure())
				{
					extraData.TimeStamp = 0L;
				}
				extraData.CommitId = 0L;
				_config.GenerateRandomData(SpanHelpers.AsByteSpan<long>(ref extraData.CommitId));
				extraData.Flags = flags;
				extraData.DataSize = size;
				extraData.JournalSize = journalSize;
				extraData.FormatType = creationInfo.FormatType;
				result = WriteSaveDataFileSystemExtraData(spaceId, saveDataId, in extraData, ref saveDataRootPath, creationInfo.Attribute.Type, updateTimeStamp: true);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				flag3 = true;
				return Result.Success;
			}
			finally
			{
				if (!flag3)
				{
					if (flag)
					{
						sharedRef.Get.DeleteDirectoryRecursively(ref path).IgnoreResult();
					}
					else
					{
						sharedRef.Get.DeleteFile(ref path).IgnoreResult();
					}
				}
			}
		}
		finally
		{
			path.Dispose();
		}
	}

	public Result DeleteSaveDataFileSystem(SaveDataSpaceId spaceId, ulong saveDataId, bool wipeSaveFile, [In][RequiresLocation] ref Path saveDataRootPath)
	{
		Array18<byte> buffer = default(Array18<byte>);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array18<byte>>(ref buffer);
		_saveFileSystemCacheManager.Unregister(spaceId, saveDataId);
		using SharedRef<IFileSystem> sharedRef = default(SharedRef<IFileSystem>);
		Result result = OpenSaveDataDirectoryFileSystem(ref sharedRef.Ref, spaceId, saveDataId, ref saveDataRootPath, allowEmulatedSave: false);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		Path path = new Path();
		try
		{
			result = PathFunctions.SetUpFixedPathSaveId(ref path.Ref(), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array18<byte>, byte>(ref buffer, 18), saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = sharedRef.Get.GetEntryType(out var entryType, ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (entryType == DirectoryEntryType.Directory)
			{
				result = sharedRef.Get.DeleteDirectoryRecursively(ref path);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			else
			{
				if (wipeSaveFile)
				{
					_003CSaveDataFileSystemServiceImpl_003EFDCD8F6565F12E11E97235656A078822C30FD522D797E50D03927E5AA2331C337__Anonymous.WipeData(sharedRef.Get, ref path, _config.GenerateRandomData).IgnoreResult();
				}
				result = sharedRef.Get.DeleteFile(ref path);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			return Result.Success;
		}
		finally
		{
			path.Dispose();
		}
	}

	public Result ReadSaveDataFileSystemExtraData(out SaveDataExtraData extraData, SaveDataSpaceId spaceId, ulong saveDataId, SaveDataType type, [In][RequiresLocation] ref Path saveDataRootPath)
	{
		UnsafeHelpers.SkipParamInit<SaveDataExtraData>(out extraData);
		if (IsAllowedDirectorySaveData(spaceId, ref saveDataRootPath))
		{
			extraData = default(SaveDataExtraData);
			return Result.Success;
		}
		UniqueLockRef<SdkRecursiveMutexType> scopedLock = _saveFileSystemCacheManager.GetScopedLock();
		try
		{
			UniqueLockRef<SdkRecursiveMutexType> scopedLock2 = _saveExtraDataCacheManager.GetScopedLock();
			try
			{
				using SharedRef<IFileSystem> sharedRef2 = default(SharedRef<IFileSystem>);
				using SharedRef<ISaveDataExtraDataAccessor> sharedRef = default(SharedRef<ISaveDataExtraDataAccessor>);
				Result result;
				if (_saveExtraDataCacheManager.GetCache(ref sharedRef.Ref, spaceId, saveDataId).IsFailure())
				{
					result = OpenSaveDataFileSystem(ref sharedRef2.Ref, spaceId, saveDataId, ref saveDataRootPath, openReadOnly: true, type, cacheExtraData: true);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					result = _saveExtraDataCacheManager.GetCache(ref sharedRef.Ref, spaceId, saveDataId);
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				result = sharedRef.Get.ReadExtraData(out extraData);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			finally
			{
				scopedLock2.Dispose();
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result WriteSaveDataFileSystemExtraData(SaveDataSpaceId spaceId, ulong saveDataId, in SaveDataExtraData extraData, [In][RequiresLocation] ref Path saveDataRootPath, SaveDataType type, bool updateTimeStamp)
	{
		if (IsAllowedDirectorySaveData(spaceId, ref saveDataRootPath))
		{
			return Result.Success;
		}
		UniqueLockRef<SdkRecursiveMutexType> scopedLock = _saveFileSystemCacheManager.GetScopedLock();
		try
		{
			UniqueLockRef<SdkRecursiveMutexType> scopedLock2 = _saveExtraDataCacheManager.GetScopedLock();
			try
			{
				using SharedRef<IFileSystem> sharedRef2 = default(SharedRef<IFileSystem>);
				using SharedRef<ISaveDataExtraDataAccessor> sharedRef = default(SharedRef<ISaveDataExtraDataAccessor>);
				Result result;
				if (_saveExtraDataCacheManager.GetCache(ref sharedRef.Ref, spaceId, saveDataId).IsFailure())
				{
					result = OpenSaveDataFileSystem(ref sharedRef2.Ref, spaceId, saveDataId, ref saveDataRootPath, openReadOnly: false, type, cacheExtraData: true);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					result = _saveExtraDataCacheManager.GetCache(ref sharedRef.Ref, spaceId, saveDataId);
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				result = sharedRef.Get.WriteExtraData(in extraData);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = sharedRef.Get.CommitExtraData(updateTimeStamp);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			finally
			{
				scopedLock2.Dispose();
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result CorruptSaveDataFileSystem(SaveDataSpaceId spaceId, ulong saveDataId, long offset, [In][RequiresLocation] ref Path saveDataRootPath)
	{
		Array18<byte> buffer = default(Array18<byte>);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array18<byte>>(ref buffer);
		_saveFileSystemCacheManager.Unregister(spaceId, saveDataId);
		using SharedRef<IFileSystem> sharedRef = default(SharedRef<IFileSystem>);
		Result result = OpenSaveDataDirectoryFileSystem(ref sharedRef.Ref, spaceId, saveDataId, ref saveDataRootPath, allowEmulatedSave: false);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		Path path = new Path();
		try
		{
			result = PathFunctions.SetUpFixedPathSaveId(ref path.Ref(), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array18<byte>, byte>(ref buffer, 18), saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = sharedRef.Get.GetEntryType(out var entryType, ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (entryType != DirectoryEntryType.File)
			{
				return ResultFs.PreconditionViolation.Log();
			}
			using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
			sharedRef.Get.OpenFile(ref uniqueRef.Ref, ref path, OpenMode.Write);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			global::System.Span<byte> span = stackalloc byte[512];
			span.Fill((byte)170);
			for (int i = 0; i < 16384; i += 512)
			{
				IFile get = uniqueRef.Get;
				long offset2 = offset + i;
				global::System.ReadOnlySpan<byte> source = global::System.Span<byte>.op_Implicit(span);
				WriteOption option = WriteOption.None;
				result = get.Write(offset2, source, in option);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			result = uniqueRef.Get.Flush();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			path.Dispose();
		}
	}

	public Result RecoverSaveDataFileSystemMasterHeader(SaveDataSpaceId spaceId, ulong saveDataId)
	{
		SharedRef<IFileSystem> baseFileSystem = default(SharedRef<IFileSystem>);
		try
		{
			Result result = OpenSaveDataDirectoryFileSystem(ref baseFileSystem.Ref, spaceId, saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_saveFileSystemCacheManager.Unregister(spaceId, saveDataId);
			result = _config.SaveFsCreator.RecoverMasterHeader(ref baseFileSystem, saveDataId, _config.BufferManager, _003CSaveDataFileSystemServiceImpl_003EFDCD8F6565F12E11E97235656A078822C30FD522D797E50D03927E5AA2331C337__Anonymous.IsDeviceUniqueMac(spaceId), isReconstructible: false);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseFileSystem).Dispose();
		}
	}

	public Result UpdateSaveDataFileSystemMac(SaveDataSpaceId spaceId, ulong saveDataId)
	{
		SharedRef<IFileSystem> baseFileSystem = default(SharedRef<IFileSystem>);
		try
		{
			Result result = OpenSaveDataDirectoryFileSystem(ref baseFileSystem.Ref, spaceId, saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_saveFileSystemCacheManager.Unregister(spaceId, saveDataId);
			result = _config.SaveFsCreator.UpdateMac(ref baseFileSystem, saveDataId, _003CSaveDataFileSystemServiceImpl_003EFDCD8F6565F12E11E97235656A078822C30FD522D797E50D03927E5AA2331C337__Anonymous.IsDeviceUniqueMac(spaceId), isReconstructible: false);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseFileSystem).Dispose();
		}
	}

	private bool IsSaveEmulated([In][RequiresLocation] ref Path saveDataRootPath)
	{
		return !saveDataRootPath.IsEmpty();
	}

	public Result OpenSaveDataDirectoryFileSystem(ref SharedRef<IFileSystem> outFileSystem, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		Path saveDataRootPath = new Path();
		try
		{
			return OpenSaveDataDirectoryFileSystem(ref outFileSystem, spaceId, saveDataId, ref saveDataRootPath, allowEmulatedSave: true).Ret();
		}
		finally
		{
			saveDataRootPath.Dispose();
		}
	}

	public Result OpenSaveDataDirectoryFileSystem(ref SharedRef<IFileSystem> outFileSystem, SaveDataSpaceId spaceId, ulong saveDataId, [In][RequiresLocation] ref Path saveDataRootPath, bool allowEmulatedSave)
	{
		if (allowEmulatedSave && IsAllowedDirectorySaveData(spaceId, ref saveDataRootPath))
		{
			if (UseTargetManager)
			{
				using (SharedRef<IFileSystem> sharedRef = default(SharedRef<IFileSystem>))
				{
					Result result = _config.TargetManagerFsCreator.Create(ref sharedRef.Ref, ref saveDataRootPath, openCaseSensitive: false, ensureRootPathExists: true, ResultFs.SaveDataRootPathUnavailable.Value);
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				Path path = new Path();
				try
				{
					Result result = path.Initialize(ref saveDataRootPath);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					result = _config.TargetManagerFsCreator.NormalizeCaseOfPath(out var isSupported, ref path.Ref());
					if (result.IsFailure())
					{
						return result.Miss();
					}
					result = _config.TargetManagerFsCreator.Create(ref outFileSystem, ref path, isSupported, ensureRootPathExists: false, ResultFs.SaveDataRootPathUnavailable.Value);
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				finally
				{
					path.Dispose();
				}
			}
			else
			{
				Result result = _config.LocalFsCreator.Create(ref outFileSystem, ref saveDataRootPath, openCaseSensitive: true, ensureRootPathExists: true, ResultFs.SaveDataRootPathUnavailable.Value);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			return Result.Success;
		}
		Path path2 = new Path();
		try
		{
			global::System.ReadOnlySpan<byte> pathBuffer = (global::System.ReadOnlySpan<byte>)((spaceId == SaveDataSpaceId.Temporary) ? new byte[5] { 47, 116, 101, 109, 112 } : new byte[5] { 47, 115, 97, 118, 101 });
			Result result = PathFunctions.SetUpFixedPath(ref path2.Ref(), pathBuffer);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = OpenSaveDataDirectoryFileSystemImpl(ref outFileSystem, spaceId, saveDataId, ref path2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			path2.Dispose();
		}
	}

	private Result OpenSaveDataDirectoryFileSystemImpl(ref SharedRef<IFileSystem> outFileSystem, SaveDataSpaceId spaceId, ulong saveDataId, [In][RequiresLocation] ref Path directoryPath, bool createIfMissing)
	{
		SharedRef<IFileSystem> baseFileSystem = default(SharedRef<IFileSystem>);
		try
		{
			switch (spaceId)
			{
			case SaveDataSpaceId.System:
			{
				Result result4 = _config.BaseFsService.OpenBisFileSystem(ref baseFileSystem.Ref, BisPartitionId.System, caseSensitive: true);
				if (result4.IsFailure())
				{
					return result4.Miss();
				}
				result4 = LibHac.FsSrv.Impl.Utility.WrapSubDirectory(ref outFileSystem, ref baseFileSystem, ref directoryPath, createIfMissing);
				if (result4.IsFailure())
				{
					return result4.Miss();
				}
				break;
			}
			case SaveDataSpaceId.User:
			case SaveDataSpaceId.Temporary:
			{
				Result result3 = _config.BaseFsService.OpenBisFileSystem(ref baseFileSystem.Ref, BisPartitionId.User, caseSensitive: true);
				if (result3.IsFailure())
				{
					return result3.Miss();
				}
				result3 = LibHac.FsSrv.Impl.Utility.WrapSubDirectory(ref outFileSystem, ref baseFileSystem, ref directoryPath, createIfMissing);
				if (result3.IsFailure())
				{
					return result3.Miss();
				}
				break;
			}
			case SaveDataSpaceId.SdSystem:
			case SaveDataSpaceId.SdUser:
			{
				Result result2 = _config.BaseFsService.OpenSdCardProxyFileSystem(ref baseFileSystem.Ref, openCaseSensitive: true);
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
				Array64<byte> buffer = default(Array64<byte>);
				global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array64<byte>>(ref buffer);
				Path path = new Path();
				try
				{
					result2 = PathFunctions.SetUpFixedPathSingleEntry(ref path.Ref(), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array64<byte>, byte>(ref buffer, 64), CommonDirNames.SdCardNintendoRootDirectoryName);
					if (result2.IsFailure())
					{
						return result2.Miss();
					}
					Path rootPath = new Path();
					try
					{
						result2 = rootPath.Combine(ref path, ref directoryPath);
						if (result2.IsFailure())
						{
							return result2.Miss();
						}
						SharedRef<IFileSystem> baseFileSystem2 = SharedRef<IFileSystem>.CreateMove(ref baseFileSystem.Ref);
						try
						{
							result2 = LibHac.FsSrv.Impl.Utility.WrapSubDirectory(ref baseFileSystem.Ref, ref baseFileSystem2, ref rootPath, createIfMissing);
							if (result2.IsFailure())
							{
								return result2.Miss();
							}
							result2 = _config.EncryptedFsCreator.Create(ref outFileSystem, ref baseFileSystem, IEncryptedFileSystemCreator.KeyId.Save, in _encryptionSeed);
							if (result2.IsFailure())
							{
								return result2.Miss();
							}
						}
						finally
						{
							((global::System.IDisposable)baseFileSystem2).Dispose();
						}
					}
					finally
					{
						rootPath.Dispose();
					}
				}
				finally
				{
					path.Dispose();
				}
				break;
			}
			case SaveDataSpaceId.ProperSystem:
			{
				Result result5 = _config.BaseFsService.OpenBisFileSystem(ref baseFileSystem.Ref, BisPartitionId.SystemProperPartition, caseSensitive: true);
				if (result5.IsFailure())
				{
					return result5.Miss();
				}
				result5 = LibHac.FsSrv.Impl.Utility.WrapSubDirectory(ref outFileSystem, ref baseFileSystem, ref directoryPath, createIfMissing);
				if (result5.IsFailure())
				{
					return result5.Miss();
				}
				break;
			}
			case SaveDataSpaceId.SafeMode:
			{
				Result result = _config.BaseFsService.OpenBisFileSystem(ref baseFileSystem.Ref, BisPartitionId.SafeMode, caseSensitive: true);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = LibHac.FsSrv.Impl.Utility.WrapSubDirectory(ref outFileSystem, ref baseFileSystem, ref directoryPath, createIfMissing);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				break;
			}
			default:
				return ResultFs.InvalidArgument.Log();
			}
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseFileSystem).Dispose();
		}
	}

	private Result OpenSaveDataDirectoryFileSystemImpl(ref SharedRef<IFileSystem> outFileSystem, SaveDataSpaceId spaceId, ulong saveDataId, [In][RequiresLocation] ref Path directoryPath)
	{
		return OpenSaveDataDirectoryFileSystemImpl(ref outFileSystem, spaceId, saveDataId, ref directoryPath, createIfMissing: true).Ret();
	}

	public Result IsProvisionallyCommittedSaveData(out bool isProvisionallyCommitted, in SaveDataInfo saveInfo)
	{
		UnsafeHelpers.SkipParamInit<bool>(out isProvisionallyCommitted);
		SharedRef<IFileSystem> baseFileSystem = default(SharedRef<IFileSystem>);
		try
		{
			Result result = OpenSaveDataDirectoryFileSystem(ref baseFileSystem.Ref, saveInfo.SpaceId, saveInfo.SaveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _config.SaveFsCreator.IsProvisionallyCommittedSaveData(out isProvisionallyCommitted, ref baseFileSystem, in saveInfo, _003CSaveDataFileSystemServiceImpl_003EFDCD8F6565F12E11E97235656A078822C30FD522D797E50D03927E5AA2331C337__Anonymous.IsDeviceUniqueMac(saveInfo.SpaceId), _timeStampGetter, SaveDataProperties.IsReconstructible(saveInfo.Type, saveInfo.SpaceId));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseFileSystem).Dispose();
		}
	}

	/// <summary>
	/// Checks if a save is to be stored on a host device.
	/// </summary>
	public bool IsAllowedDirectorySaveData(SaveDataSpaceId spaceId, [In][RequiresLocation] ref Path saveDataRootPath)
	{
		if (spaceId == SaveDataSpaceId.User)
		{
			return IsSaveEmulated(ref saveDataRootPath);
		}
		return false;
	}

	public Result SetSdCardEncryptionSeed(in EncryptionSeed seed)
	{
		_encryptionSeed = seed;
		_config.SaveFsCreator.SetMacGenerationSeed(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in seed.Value, 16));
		_config.SaveIndexerManager.InvalidateIndexer(SaveDataSpaceId.SdSystem);
		_config.SaveIndexerManager.InvalidateIndexer(SaveDataSpaceId.SdUser);
		return Result.Success;
	}

	public void SetSdCardAccessibility(bool isAccessible)
	{
		_isSdCardAccessible = isAccessible;
	}

	public bool IsSdCardAccessible()
	{
		return _isSdCardAccessible;
	}

	/// <summary>
	/// Gets the program ID of the save data associated with the specified program ID.
	/// </summary>
	/// <remarks>In a standard application the program ID will be the same as the input program ID.
	/// In multi-program applications all sub-programs use the program ID of the main program
	/// for their save data. The main program always has a program index of 0.</remarks>
	/// <param name="programId">The program ID to get the save data program ID for.</param>
	/// <returns>The program ID of the save data.</returns>
	public ProgramId ResolveDefaultSaveDataReferenceProgramId(ProgramId programId)
	{
		Optional<ProgramIndexMapInfo> programIndexMapInfo = _config.ProgramRegistryService.GetProgramIndexMapInfo(programId);
		if (programIndexMapInfo.HasValue)
		{
			return programIndexMapInfo.Value.MainProgramId;
		}
		return programId;
	}

	public SaveDataTransferCryptoConfiguration GetSaveDataTransferCryptoConfiguration()
	{
		return _config.SaveTransferCryptoConfig;
	}

	public SaveDataPorterManager GetSaveDataPorterManager()
	{
		return _saveDataPorterManager;
	}

	public Result GetSaveDataIndexCount(out int count)
	{
		UnsafeHelpers.SkipParamInit<int>(out count);
		using UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>);
		bool isInitialOpen;
		Result result = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, out isInitialOpen, SaveDataSpaceId.User);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		count = uniqueRef.Get.GetInterface().GetIndexCount();
		return Result.Success;
	}

	public Result OpenSaveDataIndexerAccessor(ref UniqueRef<SaveDataIndexerAccessor> outAccessor, out bool isInitialOpen, SaveDataSpaceId spaceId)
	{
		return _config.SaveIndexerManager.OpenSaveDataIndexerAccessor(ref outAccessor, out isInitialOpen, spaceId).Ret();
	}

	public void ResetTemporaryStorageIndexer()
	{
		_config.SaveIndexerManager.ResetIndexer(SaveDataSpaceId.Temporary);
	}
}
