using System;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSrv.Storage;
using LibHac.FsSystem;
using LibHac.FsSystem.Impl;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.FsSrv.FsCreator;

/// <summary>
/// Creates <see cref="T:LibHac.Fs.Fsa.IFileSystem" />s of the various partitions contained by the currently mounted game card.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
public class GameCardFileSystemCreator : IGameCardFileSystemCreator, global::System.IDisposable
{
	private MemoryResource _allocator;

	private GameCardStorageCreator _gameCardStorageCreator;

	private UniqueRef<GameCardRootPartition> _rootPartition;

	private SdkMutexType _mutex;

	private readonly FileSystemServer _fsServer;

	public GameCardFileSystemCreator(MemoryResource allocator, GameCardStorageCreator gameCardStorageCreator, FileSystemServer fsServer)
	{
		_allocator = allocator;
		_gameCardStorageCreator = gameCardStorageCreator;
		_rootPartition = default(UniqueRef<GameCardRootPartition>);
		_mutex = new SdkMutexType();
		_fsServer = fsServer;
	}

	public void Dispose()
	{
		_rootPartition.Destroy();
	}

	public Result Create(ref SharedRef<IFileSystem> outFileSystem, uint handle, GameCardPartition partitionType)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (!_rootPartition.HasValue || !_rootPartition.Get.IsValid())
			{
				SharedRef<IStorage> baseStorage = default(SharedRef<IStorage>);
				try
				{
					Result result = _gameCardStorageCreator.CreateReadOnly(handle, ref baseStorage.Ref);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					SharedRef<IStorage> baseStorage2 = new SharedRef<IStorage>(new AlignmentMatchingStorageInBulkRead<AlignmentMatchingStorageSize1>(ref baseStorage, 512));
					try
					{
						if (!baseStorage2.HasValue)
						{
							return ResultFs.AllocationMemoryFailedInGameCardFileSystemCreatorC.Log();
						}
						result = _fsServer.Storage.GetGameCardStatus(out var outGameCardStatus, handle);
						if (result.IsFailure())
						{
							return result.Miss();
						}
						long size = outGameCardStatus.NormalAreaSize - outGameCardStatus.PartitionFsHeaderAddress;
						SharedRef<IStorage> rootStorage = new SharedRef<IStorage>(new SubStorage(ref baseStorage2, outGameCardStatus.PartitionFsHeaderAddress, size));
						try
						{
							if (!rootStorage.HasValue)
							{
								return ResultFs.AllocationMemoryFailedInGameCardFileSystemCreatorD.Log();
							}
							using UniqueRef<Sha256PartitionFileSystemMeta> uniqueRef = new UniqueRef<Sha256PartitionFileSystemMeta>(new Sha256PartitionFileSystemMeta());
							if (!uniqueRef.HasValue)
							{
								return ResultFs.AllocationMemoryFailedInGameCardFileSystemCreatorG.Log();
							}
							result = GetSaltFromCompatibilityType(out var outSalt, outGameCardStatus.CompatibilityType);
							if (result.IsFailure())
							{
								return result.Miss();
							}
							result = uniqueRef.Get.Initialize(rootStorage.Get, _allocator, _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array32<byte>, byte>(in outGameCardStatus.PartitionFsHeaderHash, 32), outSalt);
							if (result.IsFailure())
							{
								return result.Miss();
							}
							_rootPartition.Reset(new GameCardRootPartition(handle, ref rootStorage, _gameCardStorageCreator, ref uniqueRef.Ref, _fsServer));
							if (!_rootPartition.HasValue)
							{
								return ResultFs.AllocationMemoryFailedInGameCardFileSystemCreatorE.Log();
							}
						}
						finally
						{
							((global::System.IDisposable)rootStorage).Dispose();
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
		}
		finally
		{
			scopedLock.Dispose();
		}
		SharedRef<IStorage> baseStorage3 = default(SharedRef<IStorage>);
		try
		{
			Result result = _rootPartition.Get.OpenPartition(ref baseStorage3.Ref, out var outEntry, handle, partitionType);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using UniqueRef<Sha256PartitionFileSystemMeta> uniqueRef2 = new UniqueRef<Sha256PartitionFileSystemMeta>(new Sha256PartitionFileSystemMeta());
			if (!uniqueRef2.HasValue)
			{
				return ResultFs.AllocationMemoryFailedInGameCardFileSystemCreatorH.Log();
			}
			if (partitionType == GameCardPartition.Logo)
			{
				result = uniqueRef2.Get.Initialize(baseStorage3.Get, _allocator);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			else
			{
				result = uniqueRef2.Get.Initialize(baseStorage3.Get, _allocator, _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array32<byte>, byte>(in outEntry.Value.Hash, 32));
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			result = PartitionFileSystemMetaCore<Sha256PartitionFileSystemFormat, PartitionFileSystemFormat.PartitionFileSystemHeaderImpl, Sha256PartitionFileSystemFormat.PartitionEntry>.QueryMetaDataSize(out var _, baseStorage3.Get);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using SharedRef<Sha256PartitionFileSystem> sharedRef = new SharedRef<Sha256PartitionFileSystem>(new Sha256PartitionFileSystem());
			if (!sharedRef.HasValue)
			{
				return ResultFs.AllocationMemoryFailedInGameCardFileSystemCreatorF.Log();
			}
			result = sharedRef.Get.Initialize(ref uniqueRef2.Ref, ref baseStorage3);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			outFileSystem.SetByMove(ref sharedRef.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseStorage3).Dispose();
		}
	}

	private Result GetSaltFromCompatibilityType(out Optional<byte> outSalt, byte compatibilityType)
	{
		switch ((GameCardCompatibilityType)compatibilityType)
		{
		case GameCardCompatibilityType.Normal:
			outSalt = default(Optional<byte>);
			break;
		case GameCardCompatibilityType.Terra:
			outSalt = new Optional<byte>(compatibilityType);
			break;
		default:
			outSalt = default(Optional<byte>);
			return ResultFs.GameCardFsInvalidCompatibilityType.Log();
		}
		return Result.Success;
	}
}
