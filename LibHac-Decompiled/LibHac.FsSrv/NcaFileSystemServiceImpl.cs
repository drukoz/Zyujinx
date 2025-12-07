using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Crypto;
using LibHac.Diag;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Fs.Impl;
using LibHac.FsSrv.FsCreator;
using LibHac.FsSrv.Impl;
using LibHac.FsSystem;
using LibHac.Lr;
using LibHac.Ncm;
using LibHac.Os;
using LibHac.Spl;
using LibHac.Util;

namespace LibHac.FsSrv;

/// <summary>
/// Handles locating and opening NCA content files.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class NcaFileSystemServiceImpl : global::System.IDisposable
{
	public struct Configuration
	{
		public BaseFileSystemServiceImpl BaseFsService;

		public ILocalFileSystemCreator LocalFsCreator;

		public ITargetManagerFileSystemCreator TargetManagerFsCreator;

		public IPartitionFileSystemCreator PartitionFsCreator;

		public IRomFileSystemCreator RomFsCreator;

		public IStorageOnNcaCreator StorageOnNcaCreator;

		public ISubDirectoryFileSystemCreator SubDirectoryFsCreator;

		public IEncryptedFileSystemCreator EncryptedFsCreator;

		public INspRootFileSystemCreator NspRootFileSystemCreator;

		public LocationResolverSet LocationResolverSet;

		public ProgramRegistryServiceImpl ProgramRegistryService;

		public AccessFailureManagementServiceImpl AccessFailureManagementService;

		public InternalProgramIdRangeForSpeedEmulation SpeedEmulationRange;

		public long AddOnContentDivisionSize;

		public long RomDivisionSize;

		public FileSystemServer FsServer;
	}

	private struct MountInfo
	{
		public enum FileSystemType
		{
			None,
			GameCard,
			HostFs,
			LocalFs
		}

		public FileSystemType FsType;

		public uint GcHandle;

		public bool CanMountNca;

		public MountInfo()
		{
			FsType = FileSystemType.None;
			GcHandle = 0u;
			CanMountNca = false;
		}

		public readonly bool IsGameCard()
		{
			return FsType == FileSystemType.GameCard;
		}

		public readonly bool IsHostOrLocalFs()
		{
			if (FsType != FileSystemType.HostFs)
			{
				return FsType == FileSystemType.LocalFs;
			}
			return true;
		}
	}

	private readonly Configuration _config;

	private readonly UpdatePartitionPath _updatePartitionPath;

	private readonly ExternalKeyManager _externalKeyManager;

	private readonly SystemDataUpdateEventManager _systemDataUpdateEventManager;

	private EncryptionSeed _encryptionSeed;

	private uint _romFsDeepRetryStartCount;

	private uint _romFsRemountForDataCorruptionCount;

	private uint _romfsUnrecoverableDataCorruptionByRemountCount;

	private uint _romFsRecoveredByInvalidateCacheCount;

	private uint _romFsUnrecoverableByGameCardAccessFailedCount;

	private SdkMutexType _romfsCountMutex;

	public FileSystemServer FsServer => _config.FsServer;

	public NcaFileSystemServiceImpl(in Configuration configuration)
	{
		_config = configuration;
		_updatePartitionPath = new UpdatePartitionPath();
		_externalKeyManager = new ExternalKeyManager();
		_systemDataUpdateEventManager = new SystemDataUpdateEventManager();
		_romFsDeepRetryStartCount = 0u;
		_romFsRemountForDataCorruptionCount = 0u;
		_romfsUnrecoverableDataCorruptionByRemountCount = 0u;
		_romFsRecoveredByInvalidateCacheCount = 0u;
		_romFsUnrecoverableByGameCardAccessFailedCount = 0u;
		_romfsCountMutex = new SdkMutexType();
	}

	public void Dispose()
	{
		_updatePartitionPath.Dispose();
	}

	public long GetAddOnContentDivisionSize()
	{
		return _config.AddOnContentDivisionSize;
	}

	public long GetRomDivisionSize()
	{
		return _config.RomDivisionSize;
	}

	public Result OpenFileSystem(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref LibHac.Fs.Path path, ContentAttributes attributes, FileSystemProxyType type, bool canMountSystemDataPrivate, ulong id, bool isDirectory)
	{
		return OpenFileSystem(ref outFileSystem, ref global::System.Runtime.CompilerServices.Unsafe.NullRef<CodeVerificationData>(), ref path, attributes, type, canMountSystemDataPrivate, id, isDirectory).Ret();
	}

	public Result OpenFileSystem(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref LibHac.Fs.Path path, ContentAttributes attributes, FileSystemProxyType type, ulong id, bool isDirectory)
	{
		return OpenFileSystem(ref outFileSystem, ref global::System.Runtime.CompilerServices.Unsafe.NullRef<CodeVerificationData>(), ref path, attributes, type, canMountSystemDataPrivate: false, id, isDirectory).Ret();
	}

	public Result OpenFileSystem(ref SharedRef<IFileSystem> outFileSystem, ref CodeVerificationData outVerificationData, [In][RequiresLocation] ref LibHac.Fs.Path path, ContentAttributes attributes, FileSystemProxyType type, bool canMountSystemDataPrivate, ulong id, bool isDirectory)
	{
		U8Span path2 = new U8Span(path.GetString());
		MountInfo outMountInfo = new MountInfo();
		if (!global::System.Runtime.CompilerServices.Unsafe.IsNullRef<CodeVerificationData>(ref outVerificationData))
		{
			outVerificationData.HasData = false;
		}
		SharedRef<IFileSystem> baseFileSystem = default(SharedRef<IFileSystem>);
		try
		{
			Result result = ParseMountName(ref path2, ref baseFileSystem.Ref, ref outMountInfo);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (outMountInfo.IsGameCard() && type == FileSystemProxyType.Logo)
			{
				result = _config.BaseFsService.OpenGameCardFileSystem(ref outFileSystem, outMountInfo.GcHandle, GameCardPartition.Logo);
				if (result.IsSuccess())
				{
					return Result.Success;
				}
				if (!ResultFs.PartitionNotFound.Includes(result))
				{
					return result.Miss();
				}
			}
			if (isDirectory)
			{
				if (!outMountInfo.IsHostOrLocalFs())
				{
					return ResultFs.PermissionDenied.Log();
				}
				LibHac.Fs.Path path3 = new LibHac.Fs.Path();
				try
				{
					result = path3.InitializeWithNormalization(path2.Value);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					if (type == FileSystemProxyType.Manual)
					{
						SharedRef<IFileSystem> baseFileSystem2 = default(SharedRef<IFileSystem>);
						try
						{
							result = ParseDirWithPathCaseNormalizationOnCaseSensitiveHostOrLocalFs(ref baseFileSystem2.Ref, ref path3, outMountInfo.FsType);
							if (result.IsFailure())
							{
								return result.Miss();
							}
							using SharedRef<IFileSystem> sharedRef = new SharedRef<IFileSystem>(new ReadOnlyFileSystem(ref baseFileSystem2));
							outFileSystem.SetByMove(ref sharedRef.Ref);
							return Result.Success;
						}
						finally
						{
							((global::System.IDisposable)baseFileSystem2).Dispose();
						}
					}
					SharedRef<IFileSystem> baseFileSystem3 = default(SharedRef<IFileSystem>);
					try
					{
						result = _config.SubDirectoryFsCreator.Create(ref baseFileSystem3.Ref, ref baseFileSystem, ref path3);
						if (result.IsFailure())
						{
							return result.Miss();
						}
						SharedRef<IFileSystem> baseFileSystem4 = default(SharedRef<IFileSystem>);
						try
						{
							result = ParseContentTypeForDirectory(ref baseFileSystem4.Ref, ref baseFileSystem3, type);
							if (result.IsFailure())
							{
								return result.Miss();
							}
							if (type == FileSystemProxyType.Code)
							{
								if (global::System.Runtime.CompilerServices.Unsafe.IsNullRef<CodeVerificationData>(ref outVerificationData))
								{
									return ResultFs.NullptrArgument.Log();
								}
								result = _003CNcaFileSystemServiceImpl_003EF9E483907DDEEA4B1BD93CDA0465C4958249EBF3676761FBF6EBECAFBADFDDBD4__Anonymous.LoadNspdVerificationData(ref outVerificationData, baseFileSystem3.Get);
								if (!result.IsSuccess())
								{
									if (ResultFs.MissingNspdVerificationData.Includes(result))
									{
										outVerificationData.HasData = false;
										outFileSystem.SetByMove(ref baseFileSystem4.Ref);
										return Result.Success;
									}
									return result.Miss();
								}
								NpdmHash buffer = default(NpdmHash);
								_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<byte>, byte>(ref outVerificationData.Hash, 32).CopyTo(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<NpdmHash, byte>(ref buffer, 32));
								using SharedRef<NpdmVerificationFileSystem> sharedRef2 = new SharedRef<NpdmVerificationFileSystem>(new NpdmVerificationFileSystem(ref baseFileSystem4, buffer));
								outFileSystem.SetByMove(ref sharedRef2.Ref);
								return Result.Success;
							}
						}
						finally
						{
							((global::System.IDisposable)baseFileSystem4).Dispose();
						}
					}
					finally
					{
						((global::System.IDisposable)baseFileSystem3).Dispose();
					}
				}
				finally
				{
					path3.Dispose();
				}
			}
			result = CheckNcaOrNsp(ref path2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			SharedRef<IFileSystem> baseFileSystem5 = SharedRef<IFileSystem>.CreateCopy(ref baseFileSystem);
			bool outFoundNspPath;
			try
			{
				result = ParseNsp(out outFoundNspPath, ref path2, ref baseFileSystem.Ref, ref baseFileSystem5);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			finally
			{
				((global::System.IDisposable)baseFileSystem5).Dispose();
			}
			if (outFoundNspPath)
			{
				global::System.ReadOnlySpan<byte> span = path2.Value;
				if (span.At(0) == 0)
				{
					if (type != FileSystemProxyType.Package)
					{
						return ResultFs.InvalidArgument.Log();
					}
					outFileSystem.SetByMove(ref baseFileSystem.Ref);
					return Result.Success;
				}
			}
			if (!outMountInfo.CanMountNca)
			{
				return ResultFs.UnexpectedInNcaFileSystemServiceImplA.Log();
			}
			SharedRef<NcaReader> ncaReader = default(SharedRef<NcaReader>);
			try
			{
				ulong programId = (outMountInfo.IsHostOrLocalFs() ? 18446744073709551615uL : id);
				result = ParseNca(ref ncaReader.Ref, ref baseFileSystem, path2, attributes, programId);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				SharedRef<IStorage> baseStorage = default(SharedRef<IStorage>);
				try
				{
					using SharedRef<IAsynchronousAccessSplitter> sharedRef3 = default(SharedRef<IAsynchronousAccessSplitter>);
					result = OpenStorageByContentType(ref baseStorage.Ref, ref sharedRef3.Ref, ref ncaReader, out var outFsType, type, outMountInfo.IsGameCard(), canMountSystemDataPrivate);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					switch (outFsType)
					{
					case NcaFsHeader.FsType.RomFs:
						return _config.RomFsCreator.Create(ref outFileSystem.Ref, ref baseStorage).Ret();
					case NcaFsHeader.FsType.PartitionFs:
						if (type == FileSystemProxyType.Code)
						{
							if (global::System.Runtime.CompilerServices.Unsafe.IsNullRef<CodeVerificationData>(ref outVerificationData))
							{
								return ResultFs.NullptrArgument.Log();
							}
							ncaReader.Get.GetHeaderSign2(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array256<byte>, byte>(ref outVerificationData.Signature, 256));
							ncaReader.Get.GetHeaderSign2TargetHash(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<byte>, byte>(ref outVerificationData.Hash, 32));
							outVerificationData.HasData = true;
						}
						return _config.PartitionFsCreator.Create(ref outFileSystem.Ref, ref baseStorage).Ret();
					default:
						return ResultFs.InvalidNcaFileSystemType.Log();
					}
				}
				finally
				{
					((global::System.IDisposable)baseStorage).Dispose();
				}
			}
			finally
			{
				((global::System.IDisposable)ncaReader).Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)baseFileSystem).Dispose();
		}
	}

	public Result OpenDataFileSystem(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref LibHac.Fs.Path path, ContentAttributes attributes, FileSystemProxyType type, ulong programId, bool isDirectory)
	{
		U8Span path2 = path.GetString();
		MountInfo outMountInfo = new MountInfo();
		if (type != FileSystemProxyType.Rom && !(type == FileSystemProxyType.Data && isDirectory))
		{
			return ResultFs.PreconditionViolation.Log();
		}
		SharedRef<IFileSystem> other = default(SharedRef<IFileSystem>);
		try
		{
			Result result = ParseMountName(ref path2, ref other.Ref, ref outMountInfo);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (isDirectory)
			{
				if (!outMountInfo.IsHostOrLocalFs())
				{
					return ResultFs.PreconditionViolation.Log();
				}
				SharedRef<IFileSystem> baseFileSystem = default(SharedRef<IFileSystem>);
				try
				{
					LibHac.Fs.Path path3 = new LibHac.Fs.Path();
					try
					{
						result = path3.InitializeWithNormalization(path2);
						if (result.IsFailure())
						{
							return result.Miss();
						}
						result = ParseDirWithPathCaseNormalizationOnCaseSensitiveHostOrLocalFs(ref baseFileSystem.Ref, ref path3, outMountInfo.FsType);
						if (result.IsFailure())
						{
							return result.Miss();
						}
						using SharedRef<ReadOnlyFileSystem> sharedRef = new SharedRef<ReadOnlyFileSystem>(new ReadOnlyFileSystem(ref baseFileSystem));
						outFileSystem.SetByMove(ref sharedRef.Ref);
						return Result.Success;
					}
					finally
					{
						path3.Dispose();
					}
				}
				finally
				{
					((global::System.IDisposable)baseFileSystem).Dispose();
				}
			}
			result = CheckNcaOrNsp(ref path2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			SharedRef<IFileSystem> baseFileSystem2 = SharedRef<IFileSystem>.CreateCopy(ref other);
			bool outFoundNspPath;
			try
			{
				result = ParseNsp(out outFoundNspPath, ref path2, ref other.Ref, ref baseFileSystem2);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			finally
			{
				((global::System.IDisposable)baseFileSystem2).Dispose();
			}
			if (outFoundNspPath && (path2.Length == 0 || path2[0] == 0))
			{
				return ResultFs.TargetNotFound.Log();
			}
			if (!outMountInfo.CanMountNca)
			{
				return ResultFs.UnexpectedInNcaFileSystemServiceImplA.Log();
			}
			SharedRef<NcaReader> ncaReader = default(SharedRef<NcaReader>);
			try
			{
				result = ParseNca(ref ncaReader.Ref, ref other, path2, attributes, programId);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				SharedRef<IStorage> romFsStorage = default(SharedRef<IStorage>);
				try
				{
					using SharedRef<IAsynchronousAccessSplitter> sharedRef2 = default(SharedRef<IAsynchronousAccessSplitter>);
					result = OpenStorageByContentType(ref romFsStorage.Ref, ref sharedRef2.Ref, ref ncaReader, out var outFsType, type, outMountInfo.IsGameCard(), canMountSystemDataPrivate: false);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					if (outFsType != 0)
					{
						return ResultFs.PreconditionViolation.Log();
					}
					return _config.RomFsCreator.Create(ref outFileSystem, ref romFsStorage).Ret();
				}
				finally
				{
					((global::System.IDisposable)romFsStorage).Dispose();
				}
			}
			finally
			{
				((global::System.IDisposable)ncaReader).Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)other).Dispose();
		}
	}

	public Result OpenDataStorage(ref SharedRef<IStorage> outStorage, ref SharedRef<IAsynchronousAccessSplitter> outStorageAccessSplitter, ref Hash outNcaDigest, [In][RequiresLocation] ref LibHac.Fs.Path path, ContentAttributes attributes, FileSystemProxyType type, ulong id)
	{
		return OpenDataStorage(ref outStorage, ref outStorageAccessSplitter, ref outNcaDigest, ref path, attributes, type, id, canMountSystemDataPrivate: false).Ret();
	}

	public Result OpenDataStorage(ref SharedRef<IStorage> outStorage, ref SharedRef<IAsynchronousAccessSplitter> outStorageAccessSplitter, ref Hash outNcaDigest, [In][RequiresLocation] ref LibHac.Fs.Path path, ContentAttributes attributes, FileSystemProxyType type, ulong id, bool canMountSystemDataPrivate)
	{
		SharedRef<NcaReader> ncaReader = default(SharedRef<NcaReader>);
		try
		{
			Result result = ParseNca(ref ncaReader.Ref, out var outIsGameCard, path.GetString(), attributes, id);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (!global::System.Runtime.CompilerServices.Unsafe.IsNullRef<Hash>(ref outNcaDigest))
			{
				_003CNcaFileSystemServiceImpl_003EF9E483907DDEEA4B1BD93CDA0465C4958249EBF3676761FBF6EBECAFBADFDDBD4__Anonymous.GenerateNcaDigest(out outNcaDigest, ncaReader.Get, null);
			}
			result = OpenStorageByContentType(ref outStorage, ref outStorageAccessSplitter, ref ncaReader, out var outFsType, type, outIsGameCard, canMountSystemDataPrivate);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (outFsType != 0)
			{
				return ResultFs.PreconditionViolation.Log();
			}
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)ncaReader).Dispose();
		}
	}

	public Result OpenStorageWithPatch(ref SharedRef<IStorage> outStorage, ref SharedRef<IAsynchronousAccessSplitter> outStorageAccessSplitter, ref Hash outNcaDigest, [In][RequiresLocation] ref LibHac.Fs.Path originalNcaPath, ContentAttributes originalAttributes, [In][RequiresLocation] ref LibHac.Fs.Path currentNcaPath, ContentAttributes currentAttributes, FileSystemProxyType type, ulong originalId, ulong currentId)
	{
		return OpenStorageWithPatch(ref outStorage, ref outStorageAccessSplitter, ref outNcaDigest, ref originalNcaPath, originalAttributes, ref currentNcaPath, currentAttributes, type, originalId, currentId, canMountSystemDataPrivate: false).Ret();
	}

	public Result OpenStorageWithPatch(ref SharedRef<IStorage> outStorage, ref SharedRef<IAsynchronousAccessSplitter> outStorageAccessSplitter, ref Hash outNcaDigest, [In][RequiresLocation] ref LibHac.Fs.Path originalNcaPath, ContentAttributes originalAttributes, [In][RequiresLocation] ref LibHac.Fs.Path currentNcaPath, ContentAttributes currentAttributes, FileSystemProxyType type, ulong originalId, ulong currentId, bool canMountSystemDataPrivate)
	{
		bool outIsGameCard = false;
		SharedRef<NcaReader> originalNcaReader = default(SharedRef<NcaReader>);
		try
		{
			if (!PathExtensions.IsNullRef(ref originalNcaPath))
			{
				Result result = ParseNca(ref originalNcaReader.Ref, out outIsGameCard, originalNcaPath.GetString(), originalAttributes, originalId);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (originalNcaReader.Get.GetDistributionType() == NcaHeader.DistributionType.GameCard && !outIsGameCard)
				{
					return ResultFs.PermissionDenied.Log();
				}
			}
			if (outIsGameCard)
			{
				originalNcaReader.Get.PrioritizeSwAes();
			}
			SharedRef<NcaReader> currentNcaReader = default(SharedRef<NcaReader>);
			try
			{
				Result result = ParseNca(ref currentNcaReader.Ref, out var outIsGameCard2, currentNcaPath.GetString(), currentAttributes, currentId);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (currentNcaReader.Get.GetDistributionType() == NcaHeader.DistributionType.GameCard && !outIsGameCard2)
				{
					return ResultFs.PermissionDenied.Log();
				}
				if (outIsGameCard2)
				{
					currentNcaReader.Get.PrioritizeSwAes();
				}
				if (!global::System.Runtime.CompilerServices.Unsafe.IsNullRef<Hash>(ref outNcaDigest))
				{
					_003CNcaFileSystemServiceImpl_003EF9E483907DDEEA4B1BD93CDA0465C4958249EBF3676761FBF6EBECAFBADFDDBD4__Anonymous.GenerateNcaDigest(out outNcaDigest, originalNcaReader.Get, currentNcaReader.Get);
				}
				result = OpenStorageWithPatchByContentType(ref outStorage, ref outStorageAccessSplitter, ref originalNcaReader, ref currentNcaReader, out var outFsType, type, canMountSystemDataPrivate);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (outFsType != 0)
				{
					return ResultFs.PreconditionViolation.Log();
				}
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)currentNcaReader).Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)originalNcaReader).Dispose();
		}
	}

	public Result OpenFileSystemWithPatch(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref LibHac.Fs.Path originalNcaPath, ContentAttributes originalAttributes, [In][RequiresLocation] ref LibHac.Fs.Path currentNcaPath, ContentAttributes currentAttributes, FileSystemProxyType type, ulong originalId, ulong currentId)
	{
		SharedRef<IStorage> romFsStorage = default(SharedRef<IStorage>);
		try
		{
			using SharedRef<IAsynchronousAccessSplitter> sharedRef = default(SharedRef<IAsynchronousAccessSplitter>);
			using SharedRef<IFileSystem> sharedRef2 = default(SharedRef<IFileSystem>);
			Result result = OpenStorageWithPatch(ref romFsStorage.Ref, ref sharedRef.Ref, ref global::System.Runtime.CompilerServices.Unsafe.NullRef<Hash>(), ref originalNcaPath, originalAttributes, ref currentNcaPath, currentAttributes, type, originalId, currentId, canMountSystemDataPrivate: false);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _config.RomFsCreator.Create(ref sharedRef2.Ref, ref romFsStorage);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			outFileSystem.SetByMove(ref sharedRef2.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)romFsStorage).Dispose();
		}
	}

	public Result OpenContentStorageFileSystem(ref SharedRef<IFileSystem> outFileSystem, ContentStorageId contentStorageId)
	{
		SharedRef<IFileSystem> baseFileSystem = default(SharedRef<IFileSystem>);
		try
		{
			switch (contentStorageId)
			{
			case ContentStorageId.System:
			{
				Result result = _config.BaseFsService.OpenBisFileSystem(ref baseFileSystem.Ref, BisPartitionId.System);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				break;
			}
			case ContentStorageId.User:
			{
				Result result = _config.BaseFsService.OpenBisFileSystem(ref baseFileSystem.Ref, BisPartitionId.User);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				break;
			}
			case ContentStorageId.SdCard:
			{
				Result result = _config.BaseFsService.OpenSdCardProxyFileSystem(ref baseFileSystem.Ref);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				break;
			}
			case ContentStorageId.System0:
			{
				Result result = _config.BaseFsService.OpenBisFileSystem(ref baseFileSystem.Ref, BisPartitionId.System0);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				break;
			}
			default:
				return ResultFs.InvalidArgument.Log();
			}
			global::System.Span<byte> span = stackalloc byte[64];
			if (contentStorageId == ContentStorageId.SdCard)
			{
				U8StringBuilder sb = new U8StringBuilder(span);
				_ = ref sb.Append(47).Append(CommonDirNames.SdCardNintendoRootDirectoryName);
				_ = ref sb.Append(47).Append(CommonDirNames.ContentStorageDirectoryName);
			}
			else
			{
				U8StringBuilder sb2 = new U8StringBuilder(span);
				_ = ref sb2.Append(47).Append(CommonDirNames.ContentStorageDirectoryName);
			}
			LibHac.Fs.Path path = new LibHac.Fs.Path();
			try
			{
				Result result = PathFunctions.SetUpFixedPath(ref path.Ref(), global::System.Span<byte>.op_Implicit(span));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = LibHac.FsSystem.Utility.EnsureDirectory(baseFileSystem.Get, ref path);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				using SharedRef<IFileSystem> sharedRef = default(SharedRef<IFileSystem>);
				result = _config.SubDirectoryFsCreator.Create(ref sharedRef.Ref, ref baseFileSystem, ref path);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (contentStorageId == ContentStorageId.SdCard)
				{
					SharedRef<IFileSystem> baseFileSystem2 = SharedRef<IFileSystem>.CreateMove(ref sharedRef.Ref);
					try
					{
						result = _config.EncryptedFsCreator.Create(ref sharedRef.Ref, ref baseFileSystem2, IEncryptedFileSystemCreator.KeyId.Content, in _encryptionSeed);
						if (result.IsFailure())
						{
							return result.Miss();
						}
					}
					finally
					{
						((global::System.IDisposable)baseFileSystem2).Dispose();
					}
				}
				outFileSystem.SetByMove(ref sharedRef.Ref);
				return Result.Success;
			}
			finally
			{
				path.Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)baseFileSystem).Dispose();
		}
	}

	public Result GetRightsId(out RightsId outRightsId, out byte outKeyGeneration, [In][RequiresLocation] ref LibHac.Fs.Path path, ContentAttributes attributes, ProgramId programId)
	{
		UnsafeHelpers.SkipParamInit<RightsId, byte>(out outRightsId, out outKeyGeneration);
		using SharedRef<NcaReader> sharedRef = default(SharedRef<NcaReader>);
		bool outIsGameCard;
		Result result = ParseNca(ref sharedRef.Ref, out outIsGameCard, path.GetString(), attributes, programId.Value);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		sharedRef.Get.GetRightsId(SpanHelpers.AsByteSpan(ref outRightsId));
		outKeyGeneration = sharedRef.Get.GetKeyGeneration();
		return Result.Success;
	}

	public Result GetProgramId(out ProgramId outProgramId, [In][RequiresLocation] ref LibHac.Fs.Path path, ContentAttributes attributes)
	{
		UnsafeHelpers.SkipParamInit<ProgramId>(out outProgramId);
		using SharedRef<NcaReader> sharedRef = default(SharedRef<NcaReader>);
		bool outIsGameCard;
		Result result = ParseNca(ref sharedRef.Ref, out outIsGameCard, path.GetString(), attributes, 18446744073709551615uL);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outProgramId = new ProgramId(sharedRef.Get.GetProgramId());
		return Result.Success;
	}

	public Result RegisterExternalKey(in RightsId rightsId, in AccessKey accessKey)
	{
		return _externalKeyManager.Register(in rightsId, in accessKey).Ret();
	}

	public Result UnregisterExternalKey(in RightsId rightsId)
	{
		return _externalKeyManager.Unregister(in rightsId).Ret();
	}

	public Result UnregisterAllExternalKey()
	{
		return _externalKeyManager.UnregisterAll().Ret();
	}

	public Result RegisterUpdatePartition(ulong programId, [In][RequiresLocation] ref LibHac.Fs.Path path, ContentAttributes attributes)
	{
		return _updatePartitionPath.Set(programId, ref path, attributes).Ret();
	}

	public Result OpenRegisteredUpdatePartition(ref SharedRef<IFileSystem> outFileSystem)
	{
		LibHac.Fs.Path path = new LibHac.Fs.Path();
		try
		{
			ContentAttributes outContentAttributes;
			ulong outUpdaterProgramId;
			Result result = _updatePartitionPath.Get(ref path.Ref(), out outContentAttributes, out outUpdaterProgramId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return OpenFileSystem(ref outFileSystem, ref path, outContentAttributes, FileSystemProxyType.RegisteredUpdate, outUpdaterProgramId, isDirectory: false).Ret();
		}
		finally
		{
			path.Dispose();
		}
	}

	private Result ParseMountName(ref U8Span path, ref SharedRef<IFileSystem> outFileSystem, ref MountInfo outMountInfo)
	{
		outMountInfo.FsType = MountInfo.FileSystemType.None;
		outMountInfo.CanMountNca = false;
		if (StringUtils.Compare(path, CommonMountNames.GameCardFileSystemMountName, CommonMountNames.GameCardFileSystemMountName.Length) == 0)
		{
			path = path.Slice(CommonMountNames.GameCardFileSystemMountName.Length);
			Result gameCardPartitionByMountName = _003CNcaFileSystemServiceImpl_003EF9E483907DDEEA4B1BD93CDA0465C4958249EBF3676761FBF6EBECAFBADFDDBD4__Anonymous.GetGameCardPartitionByMountName(out var outPartition, path);
			if (gameCardPartitionByMountName.IsFailure())
			{
				return gameCardPartitionByMountName.Miss();
			}
			path = path.Slice(1);
			gameCardPartitionByMountName = _003CNcaFileSystemServiceImpl_003EF9E483907DDEEA4B1BD93CDA0465C4958249EBF3676761FBF6EBECAFBADFDDBD4__Anonymous.GetDeviceHandleByMountName(out var outHandle, path);
			if (gameCardPartitionByMountName.IsFailure())
			{
				return gameCardPartitionByMountName.Miss();
			}
			path = path.Slice(8);
			gameCardPartitionByMountName = _config.BaseFsService.OpenGameCardFileSystem(ref outFileSystem, outHandle, outPartition);
			if (gameCardPartitionByMountName.IsFailure())
			{
				return gameCardPartitionByMountName.Miss();
			}
			outMountInfo.GcHandle = outHandle;
			outMountInfo.FsType = MountInfo.FileSystemType.GameCard;
			outMountInfo.CanMountNca = true;
		}
		else if (StringUtils.Compare(path, CommonMountNames.ContentStorageSystemMountName, CommonMountNames.ContentStorageSystemMountName.Length) == 0)
		{
			path = path.Slice(CommonMountNames.ContentStorageSystemMountName.Length);
			Result result = OpenContentStorageFileSystem(ref outFileSystem, ContentStorageId.System);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			outMountInfo.CanMountNca = true;
		}
		else if (StringUtils.Compare(path, CommonMountNames.ContentStorageUserMountName, CommonMountNames.ContentStorageUserMountName.Length) == 0)
		{
			path = path.Slice(CommonMountNames.ContentStorageUserMountName.Length);
			Result result2 = OpenContentStorageFileSystem(ref outFileSystem, ContentStorageId.User);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			outMountInfo.CanMountNca = true;
		}
		else if (StringUtils.Compare(path, CommonMountNames.ContentStorageSdCardMountName, CommonMountNames.ContentStorageSdCardMountName.Length) == 0)
		{
			path = path.Slice(CommonMountNames.ContentStorageSdCardMountName.Length);
			Result result3 = OpenContentStorageFileSystem(ref outFileSystem, ContentStorageId.SdCard);
			if (result3.IsFailure())
			{
				return result3.Miss();
			}
			outMountInfo.CanMountNca = true;
		}
		else if (StringUtils.Compare(path, CommonMountNames.BisCalibrationFilePartitionMountName, CommonMountNames.BisCalibrationFilePartitionMountName.Length) == 0)
		{
			path = path.Slice(CommonMountNames.BisCalibrationFilePartitionMountName.Length);
			Result result4 = _config.BaseFsService.OpenBisFileSystem(ref outFileSystem, BisPartitionId.CalibrationFile);
			if (result4.IsFailure())
			{
				return result4.Miss();
			}
		}
		else if (StringUtils.Compare(path, CommonMountNames.BisSafeModePartitionMountName, CommonMountNames.BisSafeModePartitionMountName.Length) == 0)
		{
			path = path.Slice(CommonMountNames.BisSafeModePartitionMountName.Length);
			Result result5 = _config.BaseFsService.OpenBisFileSystem(ref outFileSystem, BisPartitionId.SafeMode);
			if (result5.IsFailure())
			{
				return result5.Miss();
			}
		}
		else if (StringUtils.Compare(path, CommonMountNames.BisUserPartitionMountName, CommonMountNames.BisUserPartitionMountName.Length) == 0)
		{
			path = path.Slice(CommonMountNames.BisUserPartitionMountName.Length);
			Result result6 = _config.BaseFsService.OpenBisFileSystem(ref outFileSystem, BisPartitionId.User);
			if (result6.IsFailure())
			{
				return result6.Miss();
			}
		}
		else if (StringUtils.Compare(path, CommonMountNames.BisSystemPartition0MountName, CommonMountNames.BisSystemPartition0MountName.Length) == 0)
		{
			path = path.Slice(CommonMountNames.BisSystemPartition0MountName.Length);
			Result result7 = _config.BaseFsService.OpenBisFileSystem(ref outFileSystem, BisPartitionId.System0);
			if (result7.IsFailure())
			{
				return result7.Miss();
			}
		}
		else if (StringUtils.Compare(path, CommonMountNames.BisSystemPartitionMountName, CommonMountNames.BisSystemPartitionMountName.Length) == 0)
		{
			path = path.Slice(CommonMountNames.BisSystemPartitionMountName.Length);
			Result result8 = _config.BaseFsService.OpenBisFileSystem(ref outFileSystem, BisPartitionId.System);
			if (result8.IsFailure())
			{
				return result8.Miss();
			}
		}
		else if (StringUtils.Compare(path, CommonMountNames.SdCardFileSystemMountName, CommonMountNames.SdCardFileSystemMountName.Length) == 0)
		{
			path = path.Slice(CommonMountNames.SdCardFileSystemMountName.Length);
			Result result9 = _config.BaseFsService.OpenSdCardProxyFileSystem(ref outFileSystem);
			if (result9.IsFailure())
			{
				return result9.Miss();
			}
		}
		else if (StringUtils.Compare(path, CommonMountNames.HostRootFileSystemMountName, CommonMountNames.HostRootFileSystemMountName.Length) == 0)
		{
			path = path.Slice(CommonMountNames.HostRootFileSystemMountName.Length);
			LibHac.Fs.Path rootPath = new LibHac.Fs.Path();
			try
			{
				Result result10 = rootPath.InitializeAsEmpty();
				if (result10.IsFailure())
				{
					return result10.Miss();
				}
				result10 = OpenHostFileSystem(ref outFileSystem, ref rootPath, openCaseSensitive: false);
				if (result10.IsFailure())
				{
					return result10.Miss();
				}
				outMountInfo.FsType = MountInfo.FileSystemType.HostFs;
				outMountInfo.CanMountNca = true;
			}
			finally
			{
				rootPath.Dispose();
			}
		}
		else if (StringUtils.Compare(path, CommonMountNames.LocalRootFileSystemMountName, CommonMountNames.LocalRootFileSystemMountName.Length) == 0)
		{
			path = path.Slice(CommonMountNames.LocalRootFileSystemMountName.Length);
			LibHac.Fs.Path rootPath2 = new LibHac.Fs.Path();
			try
			{
				Result result11 = rootPath2.InitializeAsEmpty();
				if (result11.IsFailure())
				{
					return result11.Miss();
				}
				result11 = _config.LocalFsCreator.Create(ref outFileSystem, ref rootPath2, openCaseSensitive: false);
				if (result11.IsFailure())
				{
					return result11.Miss();
				}
				outMountInfo.FsType = MountInfo.FileSystemType.LocalFs;
				outMountInfo.CanMountNca = true;
			}
			finally
			{
				rootPath2.Dispose();
			}
		}
		else
		{
			if (StringUtils.Compare(path, CommonMountNames.RegisteredUpdatePartitionMountName, CommonMountNames.RegisteredUpdatePartitionMountName.Length) != 0)
			{
				return ResultFs.PathNotFound.Log();
			}
			path = path.Slice(CommonMountNames.RegisteredUpdatePartitionMountName.Length);
			Result result12 = OpenRegisteredUpdatePartition(ref outFileSystem);
			if (result12.IsFailure())
			{
				return result12.Miss();
			}
			outMountInfo.CanMountNca = true;
		}
		if (StringUtils.GetLength(path, 768) == 0)
		{
			return ResultFs.PathNotFound.Log();
		}
		if (path[0] == 58)
		{
			path = path.Slice(1);
		}
		return Result.Success;
	}

	private Result CheckNcaOrNsp(ref U8Span path)
	{
		global::System.ReadOnlySpan<byte> s = (global::System.ReadOnlySpan<byte>)new byte[4] { 46, 110, 99, 97 };
		global::System.ReadOnlySpan<byte> s2 = (global::System.ReadOnlySpan<byte>)new byte[4] { 46, 110, 115, 112 };
		int length = StringUtils.GetLength(path);
		if (length <= 4)
		{
			return ResultFs.PathNotFound.Log();
		}
		global::System.ReadOnlySpan<byte> s3 = path.Value.Slice(length - 4);
		if (StringUtils.CompareCaseInsensitive(s3, s) == 0)
		{
			return Result.Success;
		}
		if (StringUtils.CompareCaseInsensitive(s3, s2) == 0)
		{
			return Result.Success;
		}
		return ResultFs.PathNotFound.Log();
	}

	private Result ParseDirWithPathCaseNormalizationOnCaseSensitiveHostOrLocalFs(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref LibHac.Fs.Path path, MountInfo.FileSystemType fsType)
	{
		LibHac.Fs.Path rootPath = new LibHac.Fs.Path();
		try
		{
			LibHac.Fs.Path path2 = new LibHac.Fs.Path();
			try
			{
				Result result = PathFunctions.SetUpFixedPath(ref path2.Ref(), (global::System.ReadOnlySpan<byte>)new byte[5] { 47, 100, 97, 116, 97 });
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = rootPath.Combine(ref path, ref path2);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				switch (fsType)
				{
				case MountInfo.FileSystemType.HostFs:
					result = OpenHostFileSystem(ref outFileSystem, ref rootPath, openCaseSensitive: true);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					break;
				case MountInfo.FileSystemType.LocalFs:
					result = _config.LocalFsCreator.Create(ref outFileSystem, ref rootPath, openCaseSensitive: true);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					break;
				default:
					Abort.UnexpectedDefault("ParseDirWithPathCaseNormalizationOnCaseSensitiveHostOrLocalFs");
					break;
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
			rootPath.Dispose();
		}
	}

	private Result ParseNsp(out bool outFoundNspPath, ref U8Span path, ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem)
	{
		UnsafeHelpers.SkipParamInit<bool>(out outFoundNspPath);
		global::System.ReadOnlySpan<byte> s = (global::System.ReadOnlySpan<byte>)new byte[4] { 46, 110, 115, 112 };
		int num = 0;
		while (true)
		{
			U8Span value = path.Slice(num);
			if (StringUtils.CompareCaseInsensitive(value, s, 4) == 0)
			{
				if (value.Length <= 4 || value[4] == 0 || value[4] == 47)
				{
					break;
				}
				num += 4;
				continue;
			}
			if (value.Length == 0 || value[0] == 0)
			{
				outFoundNspPath = false;
				return Result.Success;
			}
			num++;
		}
		num += 4;
		LibHac.Fs.Path path2 = new LibHac.Fs.Path();
		try
		{
			Result result = path2.InitializeWithNormalization(path, num);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using SharedRef<FileStorageBasedFileSystem> sharedRef = new SharedRef<FileStorageBasedFileSystem>(new FileStorageBasedFileSystem());
			result = sharedRef.Get.Initialize(ref baseFileSystem, ref path2, OpenMode.Read);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			SharedRef<IStorage> baseStorage = SharedRef<IStorage>.CreateMove(ref sharedRef.Ref);
			try
			{
				result = _config.NspRootFileSystemCreator.Create(ref outFileSystem, ref baseStorage);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				path = path.Slice(num);
				outFoundNspPath = true;
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)baseStorage).Dispose();
			}
		}
		finally
		{
			path2.Dispose();
		}
	}

	private Result ParseNca(ref SharedRef<NcaReader> outNcaReader, [In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, U8Span path, ContentAttributes attributes, ulong programId)
	{
		using SharedRef<FileStorageBasedFileSystem> sharedRef = new SharedRef<FileStorageBasedFileSystem>(new FileStorageBasedFileSystem());
		LibHac.Fs.Path path2 = new LibHac.Fs.Path();
		try
		{
			Result result = path2.InitializeWithNormalization(path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = sharedRef.Get.Initialize(ref baseFileSystem, ref path2, OpenMode.Read);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using SharedRef<NcaReader> sharedRef2 = default(SharedRef<NcaReader>);
			SharedRef<IStorage> baseStorage = SharedRef<IStorage>.CreateMove(ref sharedRef.Ref);
			try
			{
				result = _config.StorageOnNcaCreator.CreateNcaReader(ref sharedRef2.Ref, ref baseStorage, attributes);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (programId != 18446744073709551615uL)
				{
					ulong programId2 = sharedRef2.Get.GetProgramId();
					if (programId2 != 18446744073709551615uL && programId != programId2)
					{
						return ResultFs.InvalidNcaId.Log();
					}
				}
				outNcaReader.SetByMove(ref sharedRef2.Ref);
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)baseStorage).Dispose();
			}
		}
		finally
		{
			path2.Dispose();
		}
	}

	private Result ParseNca(ref SharedRef<NcaReader> outNcaReader, out bool outIsGameCard, U8Span path, ContentAttributes attributes, ulong programId)
	{
		UnsafeHelpers.SkipParamInit<bool>(out outIsGameCard);
		U8Span path2 = path;
		MountInfo outMountInfo = new MountInfo();
		SharedRef<IFileSystem> other = default(SharedRef<IFileSystem>);
		try
		{
			Result result = ParseMountName(ref path2, ref other.Ref, ref outMountInfo);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			outIsGameCard = outMountInfo.IsGameCard();
			result = CheckNcaOrNsp(ref path2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			SharedRef<IFileSystem> baseFileSystem = SharedRef<IFileSystem>.CreateCopy(ref other);
			bool outFoundNspPath;
			try
			{
				result = ParseNsp(out outFoundNspPath, ref path2, ref other.Ref, ref baseFileSystem);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			finally
			{
				((global::System.IDisposable)baseFileSystem).Dispose();
			}
			if (outFoundNspPath && (path2.Length == 0 || path2[0] == 0))
			{
				return ResultFs.TargetNotFound.Log();
			}
			if (!outMountInfo.CanMountNca)
			{
				return ResultFs.UnexpectedInNcaFileSystemServiceImplA.Log();
			}
			result = ParseNca(ref outNcaReader, ref other, path2, attributes, programId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)other).Dispose();
		}
	}

	private Result ParseContentTypeForDirectory(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, FileSystemProxyType type)
	{
		global::System.Span<byte> span = stackalloc byte[16];
		switch (type)
		{
		case FileSystemProxyType.Code:
			StringUtils.Strlcpy(span, (global::System.ReadOnlySpan<byte>)new byte[5] { 47, 99, 111, 100, 101 }, 16);
			break;
		case FileSystemProxyType.Logo:
			StringUtils.Strlcpy(span, (global::System.ReadOnlySpan<byte>)new byte[5] { 47, 108, 111, 103, 111 }, 16);
			break;
		case FileSystemProxyType.Rom:
		case FileSystemProxyType.Control:
		case FileSystemProxyType.Manual:
		case FileSystemProxyType.Meta:
		case FileSystemProxyType.RegisteredUpdate:
			StringUtils.Strlcpy(span, (global::System.ReadOnlySpan<byte>)new byte[5] { 47, 100, 97, 116, 97 }, 16);
			break;
		case FileSystemProxyType.Package:
			outFileSystem.SetByCopy(ref baseFileSystem);
			return Result.Success;
		default:
			return ResultFs.InvalidArgument.Log();
		}
		LibHac.Fs.Path path = new LibHac.Fs.Path();
		try
		{
			Result result = PathFunctions.SetUpFixedPath(ref path.Ref(), global::System.Span<byte>.op_Implicit(span));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (path.IsEmpty())
			{
				return ResultFs.InvalidArgument.Log();
			}
			using SharedRef<IFileSystem> sharedRef = default(SharedRef<IFileSystem>);
			result = _config.SubDirectoryFsCreator.Create(ref sharedRef.Ref, ref baseFileSystem, ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			outFileSystem.SetByMove(ref sharedRef.Ref);
			return Result.Success;
		}
		finally
		{
			path.Dispose();
		}
	}

	public Result SetExternalKeyForRightsId(NcaReader ncaReader)
	{
		global::System.Span<byte> span = stackalloc byte[global::System.Runtime.CompilerServices.Unsafe.SizeOf<RightsId>()];
		global::System.Span<byte> span2 = stackalloc byte[global::System.Runtime.CompilerServices.Unsafe.SizeOf<RightsId>()];
		span.Clear();
		ncaReader.GetRightsId(span2);
		if (!CryptoUtil.IsSameBytes(global::System.Span<byte>.op_Implicit(span2), global::System.Span<byte>.op_Implicit(span), global::System.Runtime.CompilerServices.Unsafe.SizeOf<RightsId>()))
		{
			AccessKey outAccessKey;
			Result result = _externalKeyManager.Find(out outAccessKey, SpanHelpers.AsStruct<RightsId>(span2));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			ncaReader.SetExternalDecryptionKey(in outAccessKey);
		}
		return Result.Success;
	}

	public bool IsAvailableKeySource(global::System.ReadOnlySpan<byte> keySource)
	{
		return _externalKeyManager.IsAvailableKeySource(keySource);
	}

	public Result OpenStorageByContentType(ref SharedRef<IStorage> outNcaStorage, ref SharedRef<IAsynchronousAccessSplitter> outStorageAccessSplitter, [In][RequiresLocation] ref SharedRef<NcaReader> ncaReader, out NcaFsHeader.FsType outFsType, FileSystemProxyType fsProxyType, bool isGameCard, bool canMountSystemDataPrivate)
	{
		UnsafeHelpers.SkipParamInit<NcaFsHeader.FsType>(out outFsType);
		NcaHeader.ContentType contentType = ncaReader.Get.GetContentType();
		switch (fsProxyType)
		{
		case FileSystemProxyType.Code:
			if (contentType != 0)
			{
				return ResultFs.PreconditionViolation.Log();
			}
			break;
		case FileSystemProxyType.Rom:
			if (contentType != 0)
			{
				return ResultFs.PreconditionViolation.Log();
			}
			break;
		case FileSystemProxyType.Logo:
			if (contentType != 0)
			{
				return ResultFs.PreconditionViolation.Log();
			}
			break;
		case FileSystemProxyType.Control:
			if (contentType != NcaHeader.ContentType.Control)
			{
				return ResultFs.PreconditionViolation.Log();
			}
			break;
		case FileSystemProxyType.Manual:
			if (contentType != NcaHeader.ContentType.Manual)
			{
				return ResultFs.PreconditionViolation.Log();
			}
			break;
		case FileSystemProxyType.Meta:
			if (contentType != NcaHeader.ContentType.Meta)
			{
				return ResultFs.PreconditionViolation.Log();
			}
			break;
		case FileSystemProxyType.Data:
			if (contentType != NcaHeader.ContentType.Data && contentType != NcaHeader.ContentType.PublicData)
			{
				return ResultFs.PreconditionViolation.Log();
			}
			break;
		case FileSystemProxyType.RegisteredUpdate:
			if (contentType != 0)
			{
				return ResultFs.PreconditionViolation.Log();
			}
			break;
		default:
			return ResultFs.InvalidArgument.Log();
		}
		if (contentType == NcaHeader.ContentType.Data && !canMountSystemDataPrivate)
		{
			return ResultFs.PermissionDenied.Log();
		}
		if (ncaReader.Get.GetDistributionType() == NcaHeader.DistributionType.GameCard && !isGameCard)
		{
			return ResultFs.PermissionDenied.Log();
		}
		if (isGameCard)
		{
			ncaReader.Get.PrioritizeSwAes();
		}
		Result result = SetExternalKeyForRightsId(ncaReader.Get);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _003CNcaFileSystemServiceImpl_003EF9E483907DDEEA4B1BD93CDA0465C4958249EBF3676761FBF6EBECAFBADFDDBD4__Anonymous.GetPartitionIndex(out var outIndex, fsProxyType);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		NcaFsHeaderReader outHeaderReader = new NcaFsHeaderReader();
		result = _config.StorageOnNcaCreator.Create(ref outNcaStorage, ref outStorageAccessSplitter, ref outHeaderReader, ref ncaReader, outIndex);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outFsType = outHeaderReader.GetFsType();
		return Result.Success;
	}

	public Result OpenStorageWithPatchByContentType(ref SharedRef<IStorage> outNcaStorage, ref SharedRef<IAsynchronousAccessSplitter> outStorageAccessSplitter, [In][RequiresLocation] ref SharedRef<NcaReader> originalNcaReader, [In][RequiresLocation] ref SharedRef<NcaReader> currentNcaReader, out NcaFsHeader.FsType outFsType, FileSystemProxyType fsProxyType, bool canMountSystemDataPrivate)
	{
		UnsafeHelpers.SkipParamInit<NcaFsHeader.FsType>(out outFsType);
		NcaHeader.ContentType contentType = currentNcaReader.Get.GetContentType();
		switch (fsProxyType)
		{
		case FileSystemProxyType.Rom:
			if (contentType != 0)
			{
				return ResultFs.PreconditionViolation.Log();
			}
			break;
		case FileSystemProxyType.Manual:
			if (contentType != NcaHeader.ContentType.Manual)
			{
				return ResultFs.PreconditionViolation.Log();
			}
			break;
		case FileSystemProxyType.Data:
			if (contentType != NcaHeader.ContentType.Data && contentType != NcaHeader.ContentType.PublicData)
			{
				return ResultFs.PreconditionViolation.Log();
			}
			break;
		default:
			return ResultFs.InvalidArgument.Log();
		}
		if (contentType == NcaHeader.ContentType.Data && !canMountSystemDataPrivate)
		{
			return ResultFs.PermissionDenied.Log();
		}
		Result result = SetExternalKeyForRightsId(currentNcaReader.Get);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (originalNcaReader.HasValue)
		{
			if (originalNcaReader.Get.GetContentType() != contentType)
			{
				return ResultFs.PreconditionViolation.Log();
			}
			result = SetExternalKeyForRightsId(originalNcaReader.Get);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		result = _003CNcaFileSystemServiceImpl_003EF9E483907DDEEA4B1BD93CDA0465C4958249EBF3676761FBF6EBECAFBADFDDBD4__Anonymous.GetPartitionIndex(out var outIndex, fsProxyType);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		NcaFsHeaderReader outHeaderReader = new NcaFsHeaderReader();
		result = _config.StorageOnNcaCreator.CreateWithPatch(ref outNcaStorage, ref outStorageAccessSplitter, ref outHeaderReader, ref originalNcaReader, ref currentNcaReader, outIndex);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outFsType = outHeaderReader.GetFsType();
		return Result.Success;
	}

	public Result SetSdCardEncryptionSeed(in EncryptionSeed encryptionSeed)
	{
		_encryptionSeed = encryptionSeed;
		return Result.Success;
	}

	public Result ResolveRomReferenceProgramId(out ProgramId outTargetProgramId, ProgramId programId, byte programIndex)
	{
		UnsafeHelpers.SkipParamInit<ProgramId>(out outTargetProgramId);
		ProgramId programIdByIndex = _config.ProgramRegistryService.GetProgramIdByIndex(programId, programIndex);
		if (programIdByIndex == ProgramId.InvalidId)
		{
			return ResultFs.ProgramIndexNotFound.Log();
		}
		outTargetProgramId = programIdByIndex;
		return Result.Success;
	}

	public Result ResolveProgramPath(out bool outIsDirectory, ref LibHac.Fs.Path outPath, out ContentAttributes outContentAttributes, ProgramId programId, StorageId storageId)
	{
		if (_config.LocationResolverSet.ResolveProgramPath(out outIsDirectory, ref outPath, out outContentAttributes, programId.Value, storageId).IsSuccess())
		{
			return Result.Success;
		}
		outIsDirectory = false;
		if (_config.LocationResolverSet.ResolveDataPath(ref outPath, out outContentAttributes, new DataId(programId.Value), storageId).IsSuccess())
		{
			return Result.Success;
		}
		return ResultFs.TargetNotFound.Log();
	}

	public Result ResolveApplicationControlPath(ref LibHac.Fs.Path outPath, out ContentAttributes outContentAttributes, LibHac.Ncm.ApplicationId applicationId, StorageId storageId)
	{
		return _config.LocationResolverSet.ResolveApplicationControlPath(ref outPath, out outContentAttributes, applicationId, storageId).Ret();
	}

	public Result ResolveRomPath(out bool outIsDirectory, ref LibHac.Fs.Path outPath, out ContentAttributes outContentAttributes, out ulong outOriginalProgramId, ulong programId, StorageId storageId)
	{
		UnsafeHelpers.SkipParamInit<ulong>(out outOriginalProgramId);
		Result result = _config.LocationResolverSet.ResolveRomPath(out outIsDirectory, ref outPath, out outContentAttributes, programId, storageId);
		if (!result.IsSuccess())
		{
			if (ResultLr.DebugProgramNotFound.Includes(result))
			{
				ProgramId applicationProgramProgramIdByPatchProgramProgramId = _config.ProgramRegistryService.GetApplicationProgramProgramIdByPatchProgramProgramId(new ProgramId(programId));
				if (applicationProgramProgramIdByPatchProgramProgramId == ProgramId.InvalidId)
				{
					return result.Rethrow();
				}
				result = _config.LocationResolverSet.ResolveRomPath(out outIsDirectory, ref outPath, out outContentAttributes, applicationProgramProgramIdByPatchProgramProgramId.Value, storageId);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				outOriginalProgramId = applicationProgramProgramIdByPatchProgramProgramId.Value;
			}
			return result.Miss();
		}
		outOriginalProgramId = programId;
		return Result.Success;
	}

	public Result ResolveApplicationHtmlDocumentPath(out bool outIsDirectory, ref LibHac.Fs.Path outPath, out ContentAttributes outContentAttributes, out ulong outOriginalProgramId, ulong programId, StorageId storageId)
	{
		UnsafeHelpers.SkipParamInit<ulong>(out outOriginalProgramId);
		Result result = _config.LocationResolverSet.ResolveApplicationHtmlDocumentPath(out outIsDirectory, ref outPath, out outContentAttributes, programId, storageId);
		if (!result.IsSuccess())
		{
			if (ResultLr.HtmlDocumentNotFound.Includes(result))
			{
				ProgramId applicationHtmlDocumentProgramIdByPatchProgramProgramId = _config.ProgramRegistryService.GetApplicationHtmlDocumentProgramIdByPatchProgramProgramId(new ProgramId(programId));
				if (applicationHtmlDocumentProgramIdByPatchProgramProgramId == ProgramId.InvalidId)
				{
					return result.Rethrow();
				}
				result = _config.LocationResolverSet.ResolveApplicationHtmlDocumentPath(out outIsDirectory, ref outPath, out outContentAttributes, applicationHtmlDocumentProgramIdByPatchProgramProgramId.Value, storageId);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				outOriginalProgramId = applicationHtmlDocumentProgramIdByPatchProgramProgramId.Value;
			}
			return result.Miss();
		}
		outOriginalProgramId = programId;
		return Result.Success;
	}

	public Result ResolveDataPath(ref LibHac.Fs.Path outPath, out ContentAttributes outContentAttributes, DataId dataId, StorageId storageId)
	{
		return _config.LocationResolverSet.ResolveDataPath(ref outPath, out outContentAttributes, dataId, storageId).Ret();
	}

	public Result ResolveAddOnContentPath(ref LibHac.Fs.Path outPath, out ContentAttributes outContentAttributes, ref LibHac.Fs.Path outPatchPath, out ContentAttributes outPatchContentAttributes, DataId dataId)
	{
		return _config.LocationResolverSet.ResolveAddOnContentPath(ref outPath, out outContentAttributes, ref outPatchPath, out outPatchContentAttributes, dataId).Ret();
	}

	public Result ResolveRegisteredProgramPath(ref LibHac.Fs.Path outPath, out ContentAttributes outContentAttributes, ulong programId)
	{
		return _config.LocationResolverSet.ResolveRegisteredProgramPath(ref outPath, out outContentAttributes, programId).Ret();
	}

	public Result ResolveRegisteredHtmlDocumentPath(ref LibHac.Fs.Path outPath, out ContentAttributes outContentAttributes, ulong programId)
	{
		return _config.LocationResolverSet.ResolveRegisteredHtmlDocumentPath(ref outPath, out outContentAttributes, programId).Ret();
	}

	internal StorageLayoutType GetStorageFlag(ulong programId)
	{
		ulong num = LibHac.FsSrv.Impl.Utility.ClearPlatformIdInProgramId(programId);
		if (num >= _config.SpeedEmulationRange.ProgramIdWithoutPlatformIdMin && num <= _config.SpeedEmulationRange.ProgramIdWithoutPlatformIdMax)
		{
			return StorageLayoutType.Bis;
		}
		return StorageLayoutType.All;
	}

	public Result HandleResolubleAccessFailure(out bool wasDeferred, Result nonDeferredResult, ulong processId)
	{
		return _config.AccessFailureManagementService.HandleResolubleAccessFailure(out wasDeferred, nonDeferredResult, processId).Ret();
	}

	public void IncrementRomFsDeepRetryStartCount()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _romfsCountMutex);
		try
		{
			_romFsDeepRetryStartCount++;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void IncrementRomFsRemountForDataCorruptionCount()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _romfsCountMutex);
		try
		{
			_romFsRemountForDataCorruptionCount++;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void IncrementRomFsUnrecoverableDataCorruptionByRemountCount()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _romfsCountMutex);
		try
		{
			_romfsUnrecoverableDataCorruptionByRemountCount++;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void IncrementRomFsRecoveredByInvalidateCacheCount()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _romfsCountMutex);
		try
		{
			_romFsRecoveredByInvalidateCacheCount++;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void IncrementRomFsUnrecoverableByGameCardAccessFailedCount()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _romfsCountMutex);
		try
		{
			_romFsUnrecoverableByGameCardAccessFailedCount++;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void GetAndClearRomFsErrorInfo(out uint outDeepRetryStartCount, out uint outRemountForDataCorruptionCount, out uint outUnrecoverableDataCorruptionByRemountCount, out uint outRecoveredByInvalidateCacheCount, out uint outUnrecoverableByGameCardAccessFailedCount)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _romfsCountMutex);
		try
		{
			outDeepRetryStartCount = _romFsDeepRetryStartCount;
			outRemountForDataCorruptionCount = _romFsRemountForDataCorruptionCount;
			outUnrecoverableDataCorruptionByRemountCount = _romfsUnrecoverableDataCorruptionByRemountCount;
			outRecoveredByInvalidateCacheCount = _romFsRecoveredByInvalidateCacheCount;
			outUnrecoverableByGameCardAccessFailedCount = _romFsUnrecoverableByGameCardAccessFailedCount;
			_romFsDeepRetryStartCount = 0u;
			_romFsRemountForDataCorruptionCount = 0u;
			_romfsUnrecoverableDataCorruptionByRemountCount = 0u;
			_romFsRecoveredByInvalidateCacheCount = 0u;
			_romFsUnrecoverableByGameCardAccessFailedCount = 0u;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result CreateNotifier(ref UniqueRef<SystemDataUpdateEventNotifier> outNotifier)
	{
		return _systemDataUpdateEventManager.CreateNotifier(ref outNotifier).Ret();
	}

	public Result NotifySystemDataUpdateEvent()
	{
		return _systemDataUpdateEventManager.NotifySystemDataUpdateEvent().Ret();
	}

	public Result OpenHostFileSystem(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref LibHac.Fs.Path rootPath, bool openCaseSensitive)
	{
		return _config.TargetManagerFsCreator.Create(ref outFileSystem, ref rootPath, openCaseSensitive, ensureRootPathExists: false, Result.Success).Ret();
	}
}
