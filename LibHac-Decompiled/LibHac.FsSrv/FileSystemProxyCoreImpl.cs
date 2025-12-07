using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Fs.Shim;
using LibHac.FsSrv.FsCreator;
using LibHac.FsSrv.Impl;

namespace LibHac.FsSrv;

public class FileSystemProxyCoreImpl
{
	private FileSystemCreatorInterfaces _fsCreators;

	private BaseFileSystemServiceImpl _baseFileSystemService;

	private EncryptionSeed _sdEncryptionSeed;

	public FileSystemProxyCoreImpl(FileSystemCreatorInterfaces fsCreators, BaseFileSystemServiceImpl baseFsService)
	{
		_fsCreators = fsCreators;
		_baseFileSystemService = baseFsService;
	}

	public Result OpenCloudBackupWorkStorageFileSystem(ref SharedRef<IFileSystem> outFileSystem, CloudBackupWorkStorageId storageId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenCustomStorageFileSystem(ref SharedRef<IFileSystem> outFileSystem, CustomStorageId storageId)
	{
		Array64<byte> buffer = default(Array64<byte>);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array64<byte>>(ref buffer);
		using SharedRef<IFileSystem> sharedRef = default(SharedRef<IFileSystem>);
		switch (storageId)
		{
		case CustomStorageId.System:
		{
			Result result2 = _baseFileSystemService.OpenBisFileSystem(ref sharedRef.Ref, BisPartitionId.User);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			Path path2 = new Path();
			try
			{
				result2 = PathFunctions.SetUpFixedPathSingleEntry(ref path2.Ref(), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array64<byte>, byte>(ref buffer, 64), CustomStorage.GetCustomStorageDirectoryName(CustomStorageId.System));
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
				SharedRef<IFileSystem> baseFileSystem2 = SharedRef<IFileSystem>.CreateMove(ref sharedRef.Ref);
				try
				{
					result2 = LibHac.FsSrv.Impl.Utility.WrapSubDirectory(ref sharedRef.Ref, ref baseFileSystem2, ref path2, createIfMissing: true);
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
				path2.Dispose();
			}
			break;
		}
		case CustomStorageId.SdCard:
		{
			Result result = _baseFileSystemService.OpenSdCardProxyFileSystem(ref sharedRef.Ref);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			Path path = new Path();
			try
			{
				result = PathFunctions.SetUpFixedPathDoubleEntry(ref path.Ref(), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array64<byte>, byte>(ref buffer, 64), CommonDirNames.SdCardNintendoRootDirectoryName, CustomStorage.GetCustomStorageDirectoryName(CustomStorageId.System));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				SharedRef<IFileSystem> baseFileSystem = SharedRef<IFileSystem>.CreateMove(ref sharedRef.Ref);
				try
				{
					result = LibHac.FsSrv.Impl.Utility.WrapSubDirectory(ref sharedRef.Ref, ref baseFileSystem, ref path, createIfMissing: true);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					baseFileSystem.SetByMove(ref sharedRef.Ref);
					result = _fsCreators.EncryptedFileSystemCreator.Create(ref sharedRef.Ref, ref baseFileSystem, IEncryptedFileSystemCreator.KeyId.CustomStorage, in _sdEncryptionSeed);
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				finally
				{
					((global::System.IDisposable)baseFileSystem).Dispose();
				}
			}
			finally
			{
				path.Dispose();
			}
			break;
		}
		default:
			return ResultFs.InvalidArgument.Log();
		}
		outFileSystem.SetByMove(ref sharedRef.Ref);
		return Result.Success;
	}

	private Result OpenHostFileSystem(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref Path path)
	{
		Path path2 = new Path();
		try
		{
			Result result = path2.Initialize(ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _fsCreators.TargetManagerFileSystemCreator.NormalizeCaseOfPath(out var isSupported, ref path2.Ref());
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _fsCreators.TargetManagerFileSystemCreator.Create(ref outFileSystem, ref path2, isSupported, ensureRootPathExists: false, Result.Success);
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

	public Result OpenHostFileSystem(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref Path path, bool openCaseSensitive)
	{
		if (!path.IsEmpty() && openCaseSensitive)
		{
			Result result = OpenHostFileSystem(ref outFileSystem, ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		else
		{
			Result result2 = _fsCreators.TargetManagerFileSystemCreator.Create(ref outFileSystem, ref path, openCaseSensitive, ensureRootPathExists: false, Result.Success);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
		}
		return Result.Success;
	}

	public Result SetSdCardEncryptionSeed(in EncryptionSeed seed)
	{
		_sdEncryptionSeed = seed;
		return Result.Success;
	}
}
