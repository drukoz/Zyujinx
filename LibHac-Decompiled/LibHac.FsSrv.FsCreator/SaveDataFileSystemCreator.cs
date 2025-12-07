using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Diag;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Fs.Shim;
using LibHac.FsSrv.Impl;
using LibHac.FsSystem;
using LibHac.FsSystem.Save;
using LibHac.Util;

namespace LibHac.FsSrv.FsCreator;

/// <summary>
/// Used by <see cref="T:LibHac.FsSrv.SaveDataFileSystemServiceImpl" /> for opening, formatting, and working with save data.
/// This class directly operates on save data <see cref="T:LibHac.Fs.IStorage" />s and the directories containing the save data,
/// whereas <see cref="T:LibHac.FsSrv.SaveDataFileSystemServiceImpl" /> handles higher level tasks such as opening or creating
/// the save data images on the file system, managing caches, etc.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class SaveDataFileSystemCreator : ISaveDataFileSystemCreator, global::System.IDisposable
{
	private class MacGenerationSeed
	{
		public const uint Size = 16u;

		public Array16<byte> Value;
	}

	[StructLayout(0, Size = 1)]
	private struct DeviceUniqueMacTypeNormal : IConstant<DeviceUniqueMacType>
	{
		public static DeviceUniqueMacType Value => DeviceUniqueMacType.Normal;
	}

	[StructLayout(0, Size = 1)]
	private struct DeviceUniqueMacTypeTemporary : IConstant<DeviceUniqueMacType>
	{
		public static DeviceUniqueMacType Value => DeviceUniqueMacType.Temporary;
	}

	private class DeviceUniqueMacGenerator<TMacType> : IMacGenerator where TMacType : IConstant<DeviceUniqueMacType>
	{
		private GenerateDeviceUniqueMac _generatorFunction;

		public DeviceUniqueMacGenerator(GenerateDeviceUniqueMac generatorFunction)
		{
			_generatorFunction = generatorFunction;
		}

		public Result Generate(global::System.Span<byte> macDestBuffer, global::System.ReadOnlySpan<byte> data)
		{
			return _generatorFunction(macDestBuffer, data, TMacType.Value).Ret();
		}
	}

	private class SeedUniqueMacGenerator : IMacGenerator
	{
		private GenerateSeedUniqueMac _generatorFunction;

		private MacGenerationSeed _seed;

		public SeedUniqueMacGenerator(GenerateSeedUniqueMac generatorFunction, MacGenerationSeed seed)
		{
			_generatorFunction = generatorFunction;
			_seed = seed;
		}

		public Result Generate(global::System.Span<byte> macDestBuffer, global::System.ReadOnlySpan<byte> data)
		{
			return _generatorFunction(macDestBuffer, data, _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in _seed.Value, 16)).Ret();
		}
	}

	private static readonly bool EnforceSaveTypeRestrictions;

	private IBufferManager _bufferManager;

	private DeviceUniqueMacGenerator<DeviceUniqueMacTypeNormal> _deviceUniqueMacGeneratorNormal;

	private DeviceUniqueMacGenerator<DeviceUniqueMacTypeTemporary> _deviceUniqueMacGeneratorTemporary;

	private SeedUniqueMacGenerator _seedUniqueMacGenerator;

	private MacGenerationSeed _macGenerationSeed;

	private IHash256GeneratorFactorySelector _hashGeneratorFactorySelector;

	private uint _saveDataMinimumVersion;

	private RandomDataGenerator _randomDataGenerator;

	private Func<DebugOptionKey, long, long> _debugValueGetter;

	private FileSystemServer _fsServer;

	public SaveDataFileSystemCreator(FileSystemServer fsServer, IBufferManager bufferManager, GenerateDeviceUniqueMac deviceUniqueMacGenerator, GenerateSeedUniqueMac seedUniqueMacGenerator, RandomDataGenerator randomDataGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, uint minimumVersion, Func<DebugOptionKey, long, long> debugValueGetter)
	{
		_fsServer = fsServer;
		_macGenerationSeed = new MacGenerationSeed();
		_bufferManager = bufferManager;
		_deviceUniqueMacGeneratorNormal = new DeviceUniqueMacGenerator<DeviceUniqueMacTypeNormal>(deviceUniqueMacGenerator);
		_deviceUniqueMacGeneratorTemporary = new DeviceUniqueMacGenerator<DeviceUniqueMacTypeTemporary>(deviceUniqueMacGenerator);
		_seedUniqueMacGenerator = new SeedUniqueMacGenerator(seedUniqueMacGenerator, _macGenerationSeed);
		_hashGeneratorFactorySelector = hashGeneratorFactorySelector;
		_saveDataMinimumVersion = minimumVersion;
		_randomDataGenerator = randomDataGenerator;
		_debugValueGetter = debugValueGetter;
		JournalIntegritySaveDataFileSystem.SetGenerateRandomFunction(fsServer, randomDataGenerator);
	}

	public SaveDataFileSystemCreator(FileSystemServer fsServer, IBufferManager bufferManager, RandomDataGenerator randomDataGenerator)
	{
		_bufferManager = bufferManager;
		_randomDataGenerator = randomDataGenerator;
		_fsServer = fsServer;
	}

	public void Dispose()
	{
	}

	private IMacGenerator GetDeviceUniqueMacGenerator(DeviceUniqueMacType macType)
	{
		switch (macType)
		{
		case DeviceUniqueMacType.Normal:
			return _deviceUniqueMacGeneratorNormal;
		case DeviceUniqueMacType.Temporary:
			return _deviceUniqueMacGeneratorTemporary;
		default:
			Abort.UnexpectedDefault("GetDeviceUniqueMacGenerator");
			return null;
		}
	}

	private IMacGenerator GetMacGenerator(bool isDeviceUnique, DeviceUniqueMacType macType)
	{
		if (!isDeviceUnique)
		{
			return _seedUniqueMacGenerator;
		}
		return GetDeviceUniqueMacGenerator(macType);
	}

	public Result Format(in ValueSubStorage saveImageStorage, long blockSize, int countExpandMax, uint blockCount, uint journalBlockCount, IBufferManager bufferManager, bool isDeviceUniqueMac, in HashSalt hashSalt, RandomDataGenerator encryptionKeyGenerator, bool isReconstructible, uint version)
	{
		Result result = JournalIntegritySaveDataFileSystemDriver.Format(in saveImageStorage, blockSize, blockCount, journalBlockCount, countExpandMax, bufferManager, GetMacGenerator(isDeviceUniqueMac, DeviceUniqueMacType.Normal), _hashGeneratorFactorySelector, hashSalt, encryptionKeyGenerator, version);
		result = SaveDataResultConverter.ConvertSaveDataFsResult(result, isReconstructible);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result FormatAsIntegritySaveData(in ValueSubStorage saveImageStorage, long blockSize, uint blockCount, IBufferManager bufferManager, bool isDeviceUniqueMac, RandomDataGenerator encryptionKeyGenerator, bool isReconstructible, uint version)
	{
		Result result = IntegritySaveDataFileSystemDriver.Format(in saveImageStorage, blockSize, blockCount, bufferManager, GetMacGenerator(isDeviceUniqueMac, DeviceUniqueMacType.Normal), _hashGeneratorFactorySelector, encryptionKeyGenerator, version);
		result = SaveDataResultConverter.ConvertSaveDataFsResult(result, isReconstructible);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result ExtractSaveDataParameters(out JournalIntegritySaveDataParameters outParams, IStorage saveFileStorage, bool isDeviceUniqueMac, bool isReconstructible)
	{
		Result result = SaveDataFileSystem.ExtractParameters(out outParams, saveFileStorage, _bufferManager, GetMacGenerator(isDeviceUniqueMac, DeviceUniqueMacType.Normal), _hashGeneratorFactorySelector, _saveDataMinimumVersion);
		result = SaveDataResultConverter.ConvertSaveDataFsResult(result, isReconstructible);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result ExtendSaveData(SaveDataExtender extender, in ValueSubStorage baseStorage, in ValueSubStorage logStorage, bool isDeviceUniqueMac, bool isReconstructible)
	{
		Result result = extender.Extend(in baseStorage, in logStorage, _bufferManager, GetMacGenerator(isDeviceUniqueMac, DeviceUniqueMacType.Normal), _hashGeneratorFactorySelector, _saveDataMinimumVersion);
		result = SaveDataResultConverter.ConvertSaveDataFsResult(result, isReconstructible);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public void SetMacGenerationSeed(global::System.ReadOnlySpan<byte> seed)
	{
		seed.CopyTo(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _macGenerationSeed.Value, 16));
	}

	public Result CreateRaw(ref SharedRef<IFile> outFile, [In][RequiresLocation] ref SharedRef<IFileSystem> fileSystem, ulong saveDataId, OpenMode openMode)
	{
		Array18<byte> buffer = default(Array18<byte>);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array18<byte>>(ref buffer);
		Path path = new Path();
		try
		{
			Result result = PathFunctions.SetUpFixedPathSaveId(ref path.Ref(), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array18<byte>, byte>(ref buffer, 18), saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = fileSystem.Get.GetEntryType(out var entryType, ref path);
			if (result.IsFailure())
			{
				if (ResultFs.PathNotFound.Includes(result))
				{
					return ResultFs.TargetNotFound.LogConverted(result);
				}
				return result.Miss();
			}
			if (entryType == DirectoryEntryType.Directory)
			{
				return ResultFs.TargetNotFound.Log();
			}
			using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
			result = fileSystem.Get.OpenFile(ref uniqueRef.Ref, ref path, openMode);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			outFile.Set(ref uniqueRef.Ref);
			return Result.Success;
		}
		finally
		{
			path.Dispose();
		}
	}

	public Result Create(ref SharedRef<ISaveDataFileSystem> outFileSystem, [In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, SaveDataSpaceId spaceId, ulong saveDataId, bool allowDirectorySaveData, bool isDeviceUniqueMac, bool isJournalingSupported, bool isMultiCommitSupported, bool openReadOnly, bool openShared, ISaveDataCommitTimeStampGetter timeStampGetter, bool isReconstructible)
	{
		Array18<byte> buffer = default(Array18<byte>);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array18<byte>>(ref buffer);
		Path path = new Path();
		try
		{
			Result result = PathFunctions.SetUpFixedPathSaveId(ref path.Ref(), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array18<byte>, byte>(ref buffer, 18), saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = baseFileSystem.Get.GetEntryType(out var entryType, ref path);
			if (result.IsFailure())
			{
				if (ResultFs.PathNotFound.Includes(result))
				{
					return ResultFs.TargetNotFound.LogConverted(result);
				}
				return result.Miss();
			}
			SharedRef<ISaveDataFileSystem> baseFileSystem2 = default(SharedRef<ISaveDataFileSystem>);
			try
			{
				if (entryType == DirectoryEntryType.Directory)
				{
					if (EnforceSaveTypeRestrictions && !allowDirectorySaveData)
					{
						return ResultFs.InvalidSaveDataEntryType.Log();
					}
					using UniqueRef<SubdirectoryFileSystem> uniqueRef = new UniqueRef<SubdirectoryFileSystem>(new SubdirectoryFileSystem(ref baseFileSystem));
					if (!uniqueRef.HasValue)
					{
						return ResultFs.AllocationMemoryFailedInSaveDataFileSystemCreatorA.Log();
					}
					result = uniqueRef.Get.Initialize(ref path);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					using UniqueRef<IFileSystem> uniqueRef2 = UniqueRef<IFileSystem>.Create(ref uniqueRef.Ref);
					using SharedRef<DirectorySaveDataFileSystem> sharedRef = new SharedRef<DirectorySaveDataFileSystem>(new DirectorySaveDataFileSystem(ref uniqueRef2.Ref, _fsServer.Hos.Fs));
					if (!sharedRef.HasValue)
					{
						return ResultFs.AllocationMemoryFailedInSaveDataFileSystemCreatorB.Log();
					}
					result = sharedRef.Get.Initialize(isJournalingSupported, isMultiCommitSupported, !openReadOnly, timeStampGetter, _randomDataGenerator);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					baseFileSystem2.SetByMove(ref sharedRef.Ref);
				}
				else
				{
					SharedRef<IStorage> baseStorage = default(SharedRef<IStorage>);
					try
					{
						Optional<SaveDataOpenTypeSetFileStorage.OpenType> type = (openShared ? new Optional<SaveDataOpenTypeSetFileStorage.OpenType>(SaveDataOpenTypeSetFileStorage.OpenType.Normal) : default(Optional<SaveDataOpenTypeSetFileStorage.OpenType>));
						result = _fsServer.OpenSaveDataStorage(ref baseStorage.Ref, ref baseFileSystem, spaceId, saveDataId, OpenMode.ReadWrite, type);
						if (result.IsFailure())
						{
							return result.Miss();
						}
						result = _003CSaveDataFileSystemCreator_003EF0149D3DF763F530D67FED1EA81670EAD73AE7D9420EDB8E9000E5F2D1F2C26E3__Anonymous.GetSaveDataFormatType(out var outFormatType, baseStorage.Get, _bufferManager, GetMacGenerator(isDeviceUniqueMac, DeviceUniqueMacType.Normal), _hashGeneratorFactorySelector, _saveDataMinimumVersion);
						if (result.IsFailure())
						{
							return result.Miss();
						}
						if (!SaveDataProperties.IsJournalingSupported(outFormatType))
						{
							using SharedRef<ApplicationTemporaryFileSystem> sharedRef2 = new SharedRef<ApplicationTemporaryFileSystem>(new ApplicationTemporaryFileSystem());
							result = sharedRef2.Get.Initialize(ref baseStorage, _bufferManager, GetMacGenerator(isDeviceUniqueMac, DeviceUniqueMacType.Normal), _hashGeneratorFactorySelector);
							result = SaveDataResultConverter.ConvertSaveDataFsResult(result, isReconstructible);
							if (result.IsFailure())
							{
								return result.Miss();
							}
							baseFileSystem2.SetByMove(ref sharedRef2.Ref);
						}
						else
						{
							using SharedRef<SaveDataFileSystem> sharedRef3 = new SharedRef<SaveDataFileSystem>(new SaveDataFileSystem());
							if (!sharedRef3.HasValue)
							{
								return ResultFs.AllocationMemoryFailedInSaveDataFileSystemCreatorD.Log();
							}
							result = sharedRef3.Get.Initialize(ref baseStorage, _bufferManager, GetMacGenerator(isDeviceUniqueMac, DeviceUniqueMacType.Normal), _hashGeneratorFactorySelector, timeStampGetter, _randomDataGenerator, _saveDataMinimumVersion, isMultiCommitSupported);
							result = SaveDataResultConverter.ConvertSaveDataFsResult(result, isReconstructible);
							if (result.IsFailure())
							{
								return result.Miss();
							}
							baseFileSystem2.SetByMove(ref sharedRef3.Ref);
						}
					}
					finally
					{
						((global::System.IDisposable)baseStorage).Dispose();
					}
				}
				using SharedRef<SaveDataResultConvertFileSystem> sharedRef4 = new SharedRef<SaveDataResultConvertFileSystem>(new SaveDataResultConvertFileSystem(ref baseFileSystem2, isReconstructible));
				outFileSystem.SetByMove(ref sharedRef4.Ref);
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)baseFileSystem2).Dispose();
			}
		}
		finally
		{
			path.Dispose();
		}
	}

	public Result CreateExtraDataAccessor(ref SharedRef<ISaveDataExtraDataAccessor> outExtraDataAccessor, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, bool isDeviceUniqueMac, bool isIntegritySaveData, bool isReconstructible)
	{
		SharedRef<ISaveDataFileSystem> baseFileSystem = default(SharedRef<ISaveDataFileSystem>);
		try
		{
			if (!isIntegritySaveData)
			{
				using SharedRef<ApplicationTemporaryFileSystem> sharedRef = new SharedRef<ApplicationTemporaryFileSystem>(new ApplicationTemporaryFileSystem());
				Result result = sharedRef.Get.Initialize(ref baseStorage, _bufferManager, GetMacGenerator(isDeviceUniqueMac, DeviceUniqueMacType.Normal), _hashGeneratorFactorySelector);
				result = SaveDataResultConverter.ConvertSaveDataFsResult(result, isReconstructible);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				baseFileSystem.SetByMove(ref sharedRef.Ref);
			}
			else
			{
				using SharedRef<SaveDataFileSystem> sharedRef2 = new SharedRef<SaveDataFileSystem>(new SaveDataFileSystem());
				Result result2 = sharedRef2.Get.Initialize(ref baseStorage, _bufferManager, GetMacGenerator(isDeviceUniqueMac, DeviceUniqueMacType.Normal), _hashGeneratorFactorySelector, _saveDataMinimumVersion, canCommitProvisionally: false);
				result2 = SaveDataResultConverter.ConvertSaveDataFsResult(result2, isReconstructible);
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
				baseFileSystem.SetByMove(ref sharedRef2.Ref);
			}
			using SharedRef<SaveDataResultConvertFileSystem> sharedRef3 = new SharedRef<SaveDataResultConvertFileSystem>(new SaveDataResultConvertFileSystem(ref baseFileSystem, isReconstructible));
			outExtraDataAccessor.SetByMove(ref sharedRef3.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseFileSystem).Dispose();
		}
	}

	public Result CreateInternalStorage(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, SaveDataSpaceId spaceId, ulong saveDataId, bool isDeviceUniqueMac, bool useUniqueKey1, ISaveDataCommitTimeStampGetter timeStampGetter, bool isReconstructible)
	{
		Array18<byte> buffer = default(Array18<byte>);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array18<byte>>(ref buffer);
		Path path = new Path();
		try
		{
			Result result = PathFunctions.SetUpFixedPathSaveId(ref path.Ref(), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array18<byte>, byte>(ref buffer, 18), saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = baseFileSystem.Get.GetEntryType(out var entryType, ref path);
			if (result.IsFailure())
			{
				if (ResultFs.PathNotFound.Includes(result))
				{
					return ResultFs.TargetNotFound.LogConverted(result);
				}
				return result.Miss();
			}
			if (entryType == DirectoryEntryType.Directory)
			{
				return ResultFs.InvalidSaveDataEntryType.Log();
			}
		}
		finally
		{
			path.Dispose();
		}
		IMacGenerator macGenerator = GetMacGenerator(isDeviceUniqueMac, DeviceUniqueMacType.Normal);
		IMacGenerator macGenerator2 = GetMacGenerator(isDeviceUniqueMac, DeviceUniqueMacType.Temporary);
		IMacGenerator macGenerator3 = (useUniqueKey1 ? macGenerator2 : macGenerator);
		SharedRef<IStorage> baseStorage = default(SharedRef<IStorage>);
		try
		{
			FileSystemServer fsServer = _fsServer;
			ref SharedRef<IStorage> @ref = ref baseStorage.Ref;
			SaveDataOpenTypeSetFileStorage.OpenType value = SaveDataOpenTypeSetFileStorage.OpenType.Internal;
			Result result = fsServer.OpenSaveDataStorage(ref @ref, ref baseFileSystem, spaceId, saveDataId, OpenMode.ReadWrite, value);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			SharedRef<SaveDataFileSystem> saveDataFileSystem = new SharedRef<SaveDataFileSystem>(new SaveDataFileSystem());
			try
			{
				result = saveDataFileSystem.Get.Initialize(ref baseStorage, _bufferManager, macGenerator3, _hashGeneratorFactorySelector, timeStampGetter, _randomDataGenerator, _saveDataMinimumVersion, canCommitProvisionally: false);
				result = SaveDataResultConverter.ConvertSaveDataFsResult(result, isReconstructible);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				using SharedRef<_003CSaveDataFileSystemCreator_003EF0149D3DF763F530D67FED1EA81670EAD73AE7D9420EDB8E9000E5F2D1F2C26E3__SaveDataInternalStorageFileSystem> sharedRef = new SharedRef<_003CSaveDataFileSystemCreator_003EF0149D3DF763F530D67FED1EA81670EAD73AE7D9420EDB8E9000E5F2D1F2C26E3__SaveDataInternalStorageFileSystem>(new _003CSaveDataFileSystemCreator_003EF0149D3DF763F530D67FED1EA81670EAD73AE7D9420EDB8E9000E5F2D1F2C26E3__SaveDataInternalStorageFileSystem());
				result = sharedRef.Get.Initialize(ref saveDataFileSystem, macGenerator, macGenerator2, _hashGeneratorFactorySelector);
				result = SaveDataResultConverter.ConvertSaveDataFsResult(result, isReconstructible);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				SharedRef<ISaveDataFileSystem> baseFileSystem2 = SharedRef<ISaveDataFileSystem>.CreateMove(ref saveDataFileSystem.Ref);
				try
				{
					using SharedRef<SaveDataResultConvertFileSystem> sharedRef2 = new SharedRef<SaveDataResultConvertFileSystem>(new SaveDataResultConvertFileSystem(ref baseFileSystem2, isReconstructible));
					outFileSystem.SetByMove(ref sharedRef2.Ref);
					return Result.Success;
				}
				finally
				{
					((global::System.IDisposable)baseFileSystem2).Dispose();
				}
			}
			finally
			{
				((global::System.IDisposable)saveDataFileSystem).Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)baseStorage).Dispose();
		}
	}

	public Result RecoverMasterHeader([In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, ulong saveDataId, IBufferManager bufferManager, bool isDeviceUniqueMac, bool isReconstructible)
	{
		Array18<byte> buffer = default(Array18<byte>);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array18<byte>>(ref buffer);
		Path path = new Path();
		try
		{
			Result result = PathFunctions.SetUpFixedPathSaveId(ref path.Ref(), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array18<byte>, byte>(ref buffer, 18), saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = baseFileSystem.Get.GetEntryType(out var entryType, ref path);
			if (result.IsFailure())
			{
				if (ResultFs.PathNotFound.Includes(result))
				{
					return ResultFs.TargetNotFound.LogConverted(result);
				}
				return result.Miss();
			}
			if (entryType == DirectoryEntryType.Directory)
			{
				return Result.Success;
			}
			using SharedRef<FileStorageBasedFileSystem> sharedRef = default(SharedRef<FileStorageBasedFileSystem>);
			result = sharedRef.Get.Initialize(ref baseFileSystem, ref path, OpenMode.ReadWrite);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = sharedRef.Get.GetSize(out var size);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			ValueSubStorage saveImageStorage = new ValueSubStorage(sharedRef.Get, 0L, size);
			try
			{
				IMacGenerator macGenerator = GetMacGenerator(isDeviceUniqueMac, DeviceUniqueMacType.Normal);
				result = JournalIntegritySaveDataFileSystem.RecoverMasterHeader(in saveImageStorage, bufferManager, macGenerator, _hashGeneratorFactorySelector, _saveDataMinimumVersion);
				result = SaveDataResultConverter.ConvertSaveDataFsResult(result, isReconstructible);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)saveImageStorage).Dispose();
			}
		}
		finally
		{
			path.Dispose();
		}
	}

	public Result UpdateMac([In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, ulong saveDataId, bool isDeviceUniqueMac, bool isReconstructible)
	{
		Array18<byte> buffer = default(Array18<byte>);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array18<byte>>(ref buffer);
		Path path = new Path();
		try
		{
			Result result = PathFunctions.SetUpFixedPathSaveId(ref path.Ref(), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array18<byte>, byte>(ref buffer, 18), saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = baseFileSystem.Get.GetEntryType(out var entryType, ref path);
			if (result.IsFailure())
			{
				if (ResultFs.PathNotFound.Includes(result))
				{
					return ResultFs.TargetNotFound.LogConverted(result);
				}
				return result.Miss();
			}
			if (entryType == DirectoryEntryType.Directory)
			{
				return Result.Success;
			}
			using SharedRef<FileStorageBasedFileSystem> sharedRef = default(SharedRef<FileStorageBasedFileSystem>);
			result = sharedRef.Get.Initialize(ref baseFileSystem, ref path, OpenMode.ReadWrite);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = sharedRef.Get.GetSize(out var size);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			ValueSubStorage saveImageStorage = new ValueSubStorage(sharedRef.Get, 0L, size);
			try
			{
				IMacGenerator macGenerator = GetMacGenerator(isDeviceUniqueMac, DeviceUniqueMacType.Normal);
				result = JournalIntegritySaveDataFileSystem.UpdateMac(in saveImageStorage, macGenerator, _hashGeneratorFactorySelector, _saveDataMinimumVersion);
				result = SaveDataResultConverter.ConvertSaveDataFsResult(result, isReconstructible);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)saveImageStorage).Dispose();
			}
		}
		finally
		{
			path.Dispose();
		}
	}

	public Result IsProvisionallyCommittedSaveData(out bool outIsProvisionallyCommitted, [In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, in SaveDataInfo info, bool isDeviceUniqueMac, ISaveDataCommitTimeStampGetter timeStampGetter, bool isReconstructible)
	{
		UnsafeHelpers.SkipParamInit<bool>(out outIsProvisionallyCommitted);
		Array18<byte> buffer = default(Array18<byte>);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array18<byte>>(ref buffer);
		Path path = new Path();
		try
		{
			Result result = PathFunctions.SetUpFixedPathSaveId(ref path.Ref(), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array18<byte>, byte>(ref buffer, 18), info.SaveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = baseFileSystem.Get.GetEntryType(out var entryType, ref path);
			if (result.IsFailure())
			{
				if (ResultFs.PathNotFound.Includes(result))
				{
					return ResultFs.TargetNotFound.LogConverted(result);
				}
				return result.Miss();
			}
			if (entryType == DirectoryEntryType.Directory)
			{
				return ResultFs.InvalidSaveDataEntryType.Log();
			}
			SharedRef<IStorage> baseStorage = default(SharedRef<IStorage>);
			try
			{
				FileSystemServer fsServer = _fsServer;
				ref SharedRef<IStorage> @ref = ref baseStorage.Ref;
				SaveDataSpaceId spaceId = info.SpaceId;
				ulong saveDataId = info.SaveDataId;
				SaveDataOpenTypeSetFileStorage.OpenType value = SaveDataOpenTypeSetFileStorage.OpenType.Internal;
				result = fsServer.OpenSaveDataStorage(ref @ref, ref baseFileSystem, spaceId, saveDataId, OpenMode.ReadWrite, value);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				using SharedRef<SaveDataFileSystem> sharedRef = new SharedRef<SaveDataFileSystem>(new SaveDataFileSystem());
				result = sharedRef.Get.Initialize(ref baseStorage, _bufferManager, GetMacGenerator(isDeviceUniqueMac, DeviceUniqueMacType.Normal), _hashGeneratorFactorySelector, timeStampGetter, _randomDataGenerator, _saveDataMinimumVersion, canCommitProvisionally: false);
				result = SaveDataResultConverter.ConvertSaveDataFsResult(result, isReconstructible);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				outIsProvisionallyCommitted = sharedRef.Get.GetCounterForBundledCommit() != 0;
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)baseStorage).Dispose();
			}
		}
		finally
		{
			path.Dispose();
		}
	}

	public IMacGenerator GetMacGenerator(bool isDeviceUniqueMac, bool isTemporaryTransferSave)
	{
		DeviceUniqueMacType macType = (isTemporaryTransferSave ? DeviceUniqueMacType.Temporary : DeviceUniqueMacType.Normal);
		return GetMacGenerator(isDeviceUniqueMac, macType);
	}

	Result ISaveDataFileSystemCreator.CreateRaw(ref SharedRef<IFile> outFile, [In][RequiresLocation] ref SharedRef<IFileSystem> fileSystem, ulong saveDataId, OpenMode openMode)
	{
		return CreateRaw(ref outFile, ref fileSystem, saveDataId, openMode);
	}

	Result ISaveDataFileSystemCreator.Create(ref SharedRef<ISaveDataFileSystem> outFileSystem, [In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, SaveDataSpaceId spaceId, ulong saveDataId, bool allowDirectorySaveData, bool isDeviceUniqueMac, bool isJournalingSupported, bool isMultiCommitSupported, bool openReadOnly, bool openShared, ISaveDataCommitTimeStampGetter timeStampGetter, bool isReconstructible)
	{
		return Create(ref outFileSystem, ref baseFileSystem, spaceId, saveDataId, allowDirectorySaveData, isDeviceUniqueMac, isJournalingSupported, isMultiCommitSupported, openReadOnly, openShared, timeStampGetter, isReconstructible);
	}

	Result ISaveDataFileSystemCreator.CreateExtraDataAccessor(ref SharedRef<ISaveDataExtraDataAccessor> outExtraDataAccessor, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, bool isDeviceUniqueMac, bool isIntegritySaveData, bool isReconstructible)
	{
		return CreateExtraDataAccessor(ref outExtraDataAccessor, ref baseStorage, isDeviceUniqueMac, isIntegritySaveData, isReconstructible);
	}

	Result ISaveDataFileSystemCreator.CreateInternalStorage(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, SaveDataSpaceId spaceId, ulong saveDataId, bool isDeviceUniqueMac, bool useUniqueKey1, ISaveDataCommitTimeStampGetter timeStampGetter, bool isReconstructible)
	{
		return CreateInternalStorage(ref outFileSystem, ref baseFileSystem, spaceId, saveDataId, isDeviceUniqueMac, useUniqueKey1, timeStampGetter, isReconstructible);
	}

	Result ISaveDataFileSystemCreator.RecoverMasterHeader([In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, ulong saveDataId, IBufferManager bufferManager, bool isDeviceUniqueMac, bool isReconstructible)
	{
		return RecoverMasterHeader(ref baseFileSystem, saveDataId, bufferManager, isDeviceUniqueMac, isReconstructible);
	}

	Result ISaveDataFileSystemCreator.UpdateMac([In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, ulong saveDataId, bool isDeviceUniqueMac, bool isReconstructible)
	{
		return UpdateMac(ref baseFileSystem, saveDataId, isDeviceUniqueMac, isReconstructible);
	}

	Result ISaveDataFileSystemCreator.Format(in ValueSubStorage saveImageStorage, long blockSize, int countExpandMax, uint blockCount, uint journalBlockCount, IBufferManager bufferManager, bool isDeviceUniqueMac, in HashSalt hashSalt, RandomDataGenerator encryptionKeyGenerator, bool isReconstructible, uint version)
	{
		return Format(in saveImageStorage, blockSize, countExpandMax, blockCount, journalBlockCount, bufferManager, isDeviceUniqueMac, in hashSalt, encryptionKeyGenerator, isReconstructible, version);
	}

	Result ISaveDataFileSystemCreator.FormatAsIntegritySaveData(in ValueSubStorage saveImageStorage, long blockSize, uint blockCount, IBufferManager bufferManager, bool isDeviceUniqueMac, RandomDataGenerator encryptionKeyGenerator, bool isReconstructible, uint version)
	{
		return FormatAsIntegritySaveData(in saveImageStorage, blockSize, blockCount, bufferManager, isDeviceUniqueMac, encryptionKeyGenerator, isReconstructible, version);
	}

	Result ISaveDataFileSystemCreator.ExtendSaveData(SaveDataExtender extender, in ValueSubStorage baseStorage, in ValueSubStorage logStorage, bool isDeviceUniqueMac, bool isReconstructible)
	{
		return ExtendSaveData(extender, in baseStorage, in logStorage, isDeviceUniqueMac, isReconstructible);
	}

	Result ISaveDataFileSystemCreator.IsProvisionallyCommittedSaveData(out bool outIsProvisionallyCommitted, [In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, in SaveDataInfo info, bool isDeviceUniqueMac, ISaveDataCommitTimeStampGetter timeStampGetter, bool isReconstructible)
	{
		return IsProvisionallyCommittedSaveData(out outIsProvisionallyCommitted, ref baseFileSystem, in info, isDeviceUniqueMac, timeStampGetter, isReconstructible);
	}
}
