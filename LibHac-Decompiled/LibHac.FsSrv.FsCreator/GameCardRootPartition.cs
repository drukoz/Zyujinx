using System;
using System.Buffers;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSrv.Storage;
using LibHac.FsSystem;
using LibHac.FsSystem.Impl;
using LibHac.Os;

namespace LibHac.FsSrv.FsCreator;

/// <summary>
/// Reads the root partition of a game card and handles opening the various partitions it contains.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
public class GameCardRootPartition : global::System.IDisposable
{
	private const int LogoPartitionSizeMax = 73728;

	private UniqueRef<Sha256PartitionFileSystemMeta> _partitionFsMeta;

	private SharedRef<IStorage> _alignedRootStorage;

	private uint _gcHandle;

	private long _metaDataSize;

	private IGameCardStorageCreator _gameCardStorageCreator;

	private byte[] _logoPartitionData;

	private SharedRef<IStorage> _logoPartitionStorage;

	private SdkMutexType _mutex;

	private readonly FileSystemServer _fsServer;

	private static global::System.ReadOnlySpan<byte> UpdatePartitionName => (global::System.ReadOnlySpan<byte>)new byte[6] { 117, 112, 100, 97, 116, 101 };

	private static global::System.ReadOnlySpan<byte> NormalPartitionName => (global::System.ReadOnlySpan<byte>)new byte[6] { 110, 111, 114, 109, 97, 108 };

	private static global::System.ReadOnlySpan<byte> SecurePartitionName => (global::System.ReadOnlySpan<byte>)new byte[6] { 115, 101, 99, 117, 114, 101 };

	private static global::System.ReadOnlySpan<byte> LogoPartitionName => (global::System.ReadOnlySpan<byte>)new byte[4] { 108, 111, 103, 111 };

	private static global::System.ReadOnlySpan<byte> LogoPartitionPath => (global::System.ReadOnlySpan<byte>)new byte[5] { 47, 108, 111, 103, 111 };

	public GameCardRootPartition(uint handle, [In][RequiresLocation] ref SharedRef<IStorage> rootStorage, IGameCardStorageCreator storageCreator, ref UniqueRef<Sha256PartitionFileSystemMeta> partitionFsMeta, FileSystemServer fsServer)
	{
		_partitionFsMeta = new UniqueRef<Sha256PartitionFileSystemMeta>(ref partitionFsMeta);
		_alignedRootStorage = SharedRef<IStorage>.CreateCopy(ref rootStorage);
		_gcHandle = handle;
		_gameCardStorageCreator = storageCreator;
		_logoPartitionStorage = default(SharedRef<IStorage>);
		_mutex = new SdkMutexType();
		_metaDataSize = _partitionFsMeta.Get.GetMetaDataSize();
		_fsServer = fsServer;
	}

	public void Dispose()
	{
		_logoPartitionStorage.Destroy();
		_alignedRootStorage.Destroy();
		_partitionFsMeta.Destroy();
		if (_logoPartitionData != null)
		{
			ArrayPool<byte>.Shared.Return(_logoPartitionData, false);
			_logoPartitionData = null;
		}
	}

	private static U8Span GetPartitionPath(GameCardPartition partitionType)
	{
		switch (partitionType)
		{
		case GameCardPartition.Update:
			return UpdatePartitionName;
		case GameCardPartition.Normal:
			return NormalPartitionName;
		case GameCardPartition.Secure:
			return SecurePartitionName;
		case GameCardPartition.Logo:
			return LogoPartitionName;
		default:
			Abort.UnexpectedDefault("GetPartitionPath");
			return default(U8Span);
		}
	}

	public bool IsValid()
	{
		return _fsServer.Storage.IsGameCardActivationValid(_gcHandle);
	}

	public Result OpenPartition(ref SharedRef<IStorage> outStorage, out ReadOnlyRef<Sha256PartitionFileSystemFormat.PartitionEntry> outEntry, uint handle, GameCardPartition partitionType)
	{
		outEntry = default(ReadOnlyRef<Sha256PartitionFileSystemFormat.PartitionEntry>);
		if ((uint)partitionType > 3u)
		{
			return ResultFs.InvalidArgument.Log();
		}
		int entryIndex = _partitionFsMeta.Get.GetEntryIndex(GetPartitionPath(partitionType));
		if (entryIndex < 0)
		{
			return ResultFs.PartitionNotFound.Log();
		}
		ref readonly Sha256PartitionFileSystemFormat.PartitionEntry entry = ref _partitionFsMeta.Get.GetEntry(entryIndex);
		outEntry = new ReadOnlyRef<Sha256PartitionFileSystemFormat.PartitionEntry>(ref entry);
		switch (partitionType)
		{
		case GameCardPartition.Update:
		case GameCardPartition.Normal:
			outStorage.Reset(new SubStorage(ref _alignedRootStorage, _metaDataSize + entry.Offset, entry.Size));
			if (!outStorage.HasValue)
			{
				return ResultFs.AllocationMemoryFailedInGameCardFileSystemCreatorA.Log();
			}
			return Result.Success;
		case GameCardPartition.Secure:
		{
			Result result2 = EnsureLogoDataCached();
			if (result2.IsFailure() && !ResultFs.PartitionNotFound.Includes(result2))
			{
				return result2.Miss();
			}
			SharedRef<IStorage> baseStorage = default(SharedRef<IStorage>);
			try
			{
				result2 = _gameCardStorageCreator.CreateSecureReadOnly(handle, ref baseStorage.Ref);
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
				using SharedRef<IStorage> sharedRef = new SharedRef<IStorage>(new AlignmentMatchingStorageInBulkRead<AlignmentMatchingStorageSize1>(ref baseStorage, 512));
				if (!sharedRef.HasValue)
				{
					return ResultFs.AllocationMemoryFailedInGameCardFileSystemCreatorB.Log();
				}
				outStorage.SetByMove(ref sharedRef.Ref);
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)baseStorage).Dispose();
			}
		}
		case GameCardPartition.Logo:
		{
			Result result = EnsureLogoDataCached();
			if (result.IsFailure() && !ResultFs.PartitionNotFound.Includes(result))
			{
				return result.Miss();
			}
			outStorage.SetByCopy(ref _logoPartitionStorage);
			return Result.Success;
		}
		default:
			return ResultFs.PartitionNotFound.Log();
		}
	}

	public Result EnsureLogoDataCached()
	{
		int entryIndex = _partitionFsMeta.Get.GetEntryIndex(GetPartitionPath(GameCardPartition.Logo));
		if (entryIndex < 0)
		{
			return ResultFs.PartitionNotFound.Log();
		}
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (_logoPartitionStorage.HasValue)
			{
				return Result.Success;
			}
			ref readonly Sha256PartitionFileSystemFormat.PartitionEntry entry = ref _partitionFsMeta.Get.GetEntry(entryIndex);
			if (entry.Size > 73728)
			{
				return ResultFs.GameCardLogoDataTooLarge.Log();
			}
			using Sha256PartitionFileSystem sha256PartitionFileSystem = new Sha256PartitionFileSystem();
			Result result = sha256PartitionFileSystem.Initialize(_partitionFsMeta.Get, ref _alignedRootStorage);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
			Path path = new Path();
			try
			{
				result = PathFunctions.SetUpFixedPath(ref path.Ref(), LogoPartitionPath);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = sha256PartitionFileSystem.OpenFile(ref uniqueRef.Ref, ref path, OpenMode.Read);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				_logoPartitionData = ArrayPool<byte>.Shared.Rent(73728);
				IFile get = uniqueRef.Get;
				long offset = 0L;
				global::System.Span<byte> destination = MemoryExtensions.AsSpan<byte>(_logoPartitionData, 0, 73728);
				ReadOption option = ReadOption.None;
				result = get.Read(out var bytesRead, offset, destination, in option);
				if (ResultFs.DataCorrupted.Includes(result))
				{
					return ResultFs.GameCardLogoDataCorrupted.LogConverted(result);
				}
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (bytesRead != entry.Size)
				{
					return ResultFs.GameCardLogoDataSizeInvalid.Log();
				}
				_logoPartitionStorage.Reset(new MemoryStorage(_logoPartitionData, (int)entry.Size));
				return Result.Success;
			}
			finally
			{
				path.Dispose();
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}
}
