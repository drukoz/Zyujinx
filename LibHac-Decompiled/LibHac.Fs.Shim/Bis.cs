using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs.Fsa;
using LibHac.Fs.Impl;
using LibHac.FsSrv.Sf;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains functions for mounting built-in-storage partition file systems
/// and opening the raw partitions as <see cref="T:LibHac.Fs.IStorage" />s.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
[SkipLocalsInit]
public static class Bis
{
	private class BisCommonMountNameGenerator : ICommonMountNameGenerator, global::System.IDisposable
	{
		private BisPartitionId _partitionId;

		public BisCommonMountNameGenerator(BisPartitionId partitionId)
		{
			_partitionId = partitionId;
		}

		public void Dispose()
		{
		}

		public Result GenerateCommonMountName(global::System.Span<byte> nameBuffer)
		{
			global::System.ReadOnlySpan<byte> bisMountName = GetBisMountName(_partitionId);
			StringUtils.GetLength(bisMountName, 15);
			U8StringBuilder sb = new U8StringBuilder(nameBuffer);
			_ = ref sb.Append(bisMountName).Append(58);
			return Result.Success;
		}
	}

	private static Result MountBis(this FileSystemClientImpl fs, U8Span mountName, BisPartitionId partitionId, U8Span rootPath)
	{
		Result result;
		if (fs.IsEnabledAccessLog(AccessLogTarget.System))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = Mount(fs, mountName, partitionId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			global::System.Span<byte> buffer = stackalloc byte[768];
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogBisPartitionId)
				.Append(idString.ToString(partitionId))
				.Append(AccessLogStrings.LogPath)
				.Append(rootPath)
				.Append(AccessLogStrings.LogQuote);
			fs.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "MountBis");
		}
		else
		{
			result = Mount(fs, mountName, partitionId);
		}
		fs.AbortIfNeeded(result, "MountBis");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.IsEnabledAccessLog(AccessLogTarget.System))
		{
			fs.EnableFileSystemAccessorAccessLog(mountName);
		}
		return Result.Success;
		[CompilerGenerated]
		static Result Mount(FileSystemClientImpl fs, U8Span mountName, BisPartitionId partitionId)
		{
			Result result2 = fs.CheckMountNameAcceptingReservedMountName(mountName);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
			FspPath.CreateEmpty(out var fspPath);
			SharedRef<LibHac.FsSrv.Sf.IFileSystem> baseFileSystem = default(SharedRef<LibHac.FsSrv.Sf.IFileSystem>);
			try
			{
				result2 = sharedRef.Get.OpenBisFileSystem(ref baseFileSystem.Ref, ref fspPath, partitionId);
				if (!result2.IsFailure())
				{
					using UniqueRef<ICommonMountNameGenerator> uniqueRef = new UniqueRef<ICommonMountNameGenerator>(new BisCommonMountNameGenerator(partitionId));
					if (uniqueRef.HasValue)
					{
						using UniqueRef<LibHac.Fs.Fsa.IFileSystem> uniqueRef2 = new UniqueRef<LibHac.Fs.Fsa.IFileSystem>(new FileSystemServiceObjectAdapter(ref baseFileSystem));
						if (!uniqueRef2.HasValue)
						{
							return ResultFs.AllocationMemoryFailedInBisB.Log();
						}
						result2 = fs.Fs.Register(mountName, ref uniqueRef2.Ref, ref uniqueRef.Ref);
						if (result2.IsFailure())
						{
							return result2.Miss();
						}
						return Result.Success;
					}
					return ResultFs.AllocationMemoryFailedInBisA.Log();
				}
				return result2.Miss();
			}
			finally
			{
				((global::System.IDisposable)baseFileSystem).Dispose();
			}
		}
	}

	public static Result MountBis(this FileSystemClient fs, U8Span mountName, BisPartitionId partitionId)
	{
		return fs.Impl.MountBis(mountName, partitionId, U8Span.Empty);
	}

	public static Result MountBis(this FileSystemClient fs, BisPartitionId partitionId, U8Span rootPath)
	{
		return fs.Impl.MountBis(new U8Span(GetBisMountName(partitionId)), partitionId, rootPath);
	}

	public static global::System.ReadOnlySpan<byte> GetBisMountName(BisPartitionId partitionId)
	{
		switch (partitionId)
		{
		case BisPartitionId.BootPartition1Root:
		case BisPartitionId.BootPartition2Root:
		case BisPartitionId.UserDataRoot:
		case BisPartitionId.BootConfigAndPackage2Part1:
		case BisPartitionId.BootConfigAndPackage2Part2:
		case BisPartitionId.BootConfigAndPackage2Part3:
		case BisPartitionId.BootConfigAndPackage2Part4:
		case BisPartitionId.BootConfigAndPackage2Part5:
		case BisPartitionId.BootConfigAndPackage2Part6:
		case BisPartitionId.CalibrationBinary:
			Abort.DoAbort("The partition specified is not mountable.");
			break;
		case BisPartitionId.CalibrationFile:
			return CommonMountNames.BisCalibrationFilePartitionMountName;
		case BisPartitionId.SafeMode:
			return CommonMountNames.BisSafeModePartitionMountName;
		case BisPartitionId.User:
			return CommonMountNames.BisUserPartitionMountName;
		case BisPartitionId.System:
			return CommonMountNames.BisSystemPartitionMountName;
		default:
			Abort.UnexpectedDefault("GetBisMountName");
			break;
		}
		return global::System.ReadOnlySpan<byte>.Empty;
	}

	public static Result OpenBisPartition(this FileSystemClient fs, ref UniqueRef<IStorage> outPartitionStorage, BisPartitionId partitionId)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		SharedRef<LibHac.FsSrv.Sf.IStorage> baseStorage = default(SharedRef<LibHac.FsSrv.Sf.IStorage>);
		try
		{
			Result result = sharedRef.Get.OpenBisStorage(ref baseStorage.Ref, partitionId);
			fs.Impl.AbortIfNeeded(result, "OpenBisPartition");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using UniqueRef<IStorage> uniqueRef = new UniqueRef<IStorage>(new StorageServiceObjectAdapter(ref baseStorage));
			if (!uniqueRef.HasValue)
			{
				result = ResultFs.AllocationMemoryFailedInBisC.Value;
				fs.Impl.AbortIfNeeded(result, "OpenBisPartition");
				if (result.IsFailure())
				{
					return result.Log();
				}
			}
			outPartitionStorage.Set(ref uniqueRef.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseStorage).Dispose();
		}
	}

	public static Result InvalidateBisCache(this FileSystemClient fs)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.InvalidateBisCache();
		fs.Impl.AbortIfNeeded(result, "InvalidateBisCache");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}
}
