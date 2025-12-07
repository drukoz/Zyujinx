using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSrv.Impl;
using LibHac.FsSrv.Sf;
using LibHac.FsSystem;
using LibHac.Sf;

namespace LibHac.FsSrv;

public readonly struct BaseFileSystemService
{
	private readonly BaseFileSystemServiceImpl _serviceImpl;

	private readonly ulong _processId;

	public BaseFileSystemService(BaseFileSystemServiceImpl serviceImpl, ulong processId)
	{
		_serviceImpl = serviceImpl;
		_processId = processId;
	}

	private Result GetProgramInfo(out ProgramInfo programInfo)
	{
		return GetProgramInfo(out programInfo, _processId);
	}

	private Result GetProgramInfo(out ProgramInfo programInfo, ulong processId)
	{
		return _serviceImpl.GetProgramInfo(out programInfo, processId);
	}

	private Result CheckCapabilityById(BaseFileSystemId id, ulong processId)
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo, processId);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (id == BaseFileSystemId.TemporaryDirectory)
		{
			Accessibility accessibilityFor = programInfo.AccessControl.GetAccessibilityFor(AccessibilityType.MountTemporaryDirectory);
			if (!accessibilityFor.CanRead || !accessibilityFor.CanWrite)
			{
				return ResultFs.PermissionDenied.Log();
			}
		}
		else
		{
			Accessibility accessibilityFor2 = programInfo.AccessControl.GetAccessibilityFor(AccessibilityType.MountAllBaseFileSystem);
			if (!accessibilityFor2.CanRead || !accessibilityFor2.CanWrite)
			{
				return ResultFs.PermissionDenied.Log();
			}
		}
		return Result.Success;
	}

	public Result OpenBaseFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, BaseFileSystemId fileSystemId)
	{
		Result result = CheckCapabilityById(fileSystemId, _processId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
		try
		{
			result = _serviceImpl.OpenBaseFileSystem(ref baseFileSystem.Ref, fileSystemId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using SharedRef<LibHac.FsSrv.Sf.IFileSystem> sharedRef = FileSystemInterfaceAdapter.CreateShared(ref baseFileSystem, allowAllOperations: false);
			outFileSystem.SetByMove(ref sharedRef.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseFileSystem).Dispose();
		}
	}

	public Result FormatBaseFileSystem(BaseFileSystemId fileSystemId)
	{
		Result result = CheckCapabilityById(fileSystemId, _processId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return _serviceImpl.FormatBaseFileSystem(fileSystemId);
	}

	public Result OpenBisFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, [In][RequiresLocation] ref FspPath rootPath, BisPartitionId partitionId)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		AccessibilityType accessibilityType = partitionId switch
		{
			BisPartitionId.CalibrationFile => AccessibilityType.MountBisCalibrationFile, 
			BisPartitionId.SafeMode => AccessibilityType.MountBisSafeMode, 
			BisPartitionId.User => AccessibilityType.MountBisUser, 
			BisPartitionId.System => AccessibilityType.MountBisSystem, 
			BisPartitionId.SystemProperPartition => AccessibilityType.MountBisSystemProperPartition, 
			_ => AccessibilityType.NotMount, 
		};
		if (accessibilityType == AccessibilityType.NotMount)
		{
			return ResultFs.InvalidArgument.Log();
		}
		Accessibility accessibilityFor = programInfo.AccessControl.GetAccessibilityFor(accessibilityType);
		if (!accessibilityFor.CanRead || !accessibilityFor.CanWrite)
		{
			return ResultFs.PermissionDenied.Log();
		}
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.Bis))
		{
			LibHac.Fs.Path rootPath2 = new LibHac.Fs.Path();
			try
			{
				programInfo2 = rootPath2.Initialize(rootPath.Str);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				PathFlags flags = default(PathFlags);
				flags.AllowEmptyPath();
				programInfo2 = rootPath2.Normalize(flags);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
				try
				{
					programInfo2 = _serviceImpl.OpenBisFileSystem(ref baseFileSystem.Ref, partitionId, caseSensitive: false);
					if (programInfo2.IsFailure())
					{
						return programInfo2.Miss();
					}
					SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem2 = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
					try
					{
						programInfo2 = LibHac.FsSrv.Impl.Utility.CreateSubDirectoryFileSystem(ref baseFileSystem2.Ref, ref baseFileSystem, ref rootPath2);
						if (programInfo2.IsFailure())
						{
							return programInfo2.Miss();
						}
						SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem3 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new StorageLayoutTypeSetFileSystem(ref baseFileSystem2, StorageLayoutType.Bis));
						try
						{
							SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem4 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new AsynchronousAccessFileSystem(ref baseFileSystem3));
							try
							{
								using SharedRef<LibHac.FsSrv.Sf.IFileSystem> sharedRef = FileSystemInterfaceAdapter.CreateShared(ref baseFileSystem4, allowAllOperations: false);
								outFileSystem.SetByMove(ref sharedRef.Ref);
								return Result.Success;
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
						((global::System.IDisposable)baseFileSystem2).Dispose();
					}
				}
				finally
				{
					((global::System.IDisposable)baseFileSystem).Dispose();
				}
			}
			finally
			{
				rootPath2.Dispose();
			}
		}
	}

	public Result CreatePaddingFile(long size)
	{
		if (size < 0)
		{
			return ResultFs.InvalidSize.Log();
		}
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.FillBis))
		{
			return ResultFs.PermissionDenied.Log();
		}
		return _serviceImpl.CreatePaddingFile(size);
	}

	public Result DeleteAllPaddingFiles()
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.FillBis))
		{
			return ResultFs.PermissionDenied.Log();
		}
		return _serviceImpl.DeleteAllPaddingFiles();
	}

	public Result OpenGameCardFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, uint handle, GameCardPartition partitionId)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.GetAccessibilityFor(AccessibilityType.MountGameCard).CanRead)
		{
			return ResultFs.PermissionDenied.Log();
		}
		SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
		try
		{
			programInfo2 = _serviceImpl.OpenGameCardFileSystem(ref baseFileSystem.Ref, handle, partitionId);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem2 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new AsynchronousAccessFileSystem(ref baseFileSystem));
			try
			{
				using SharedRef<LibHac.FsSrv.Sf.IFileSystem> sharedRef = FileSystemInterfaceAdapter.CreateShared(ref baseFileSystem2, allowAllOperations: false);
				outFileSystem.SetByMove(ref sharedRef.Ref);
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)baseFileSystem2).Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)baseFileSystem).Dispose();
		}
	}

	public Result OpenSdCardFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		Accessibility accessibilityFor = programInfo.AccessControl.GetAccessibilityFor(AccessibilityType.MountSdCard);
		if (!accessibilityFor.CanRead || !accessibilityFor.CanWrite)
		{
			return ResultFs.PermissionDenied.Log();
		}
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.Bis))
		{
			SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
			try
			{
				programInfo2 = _serviceImpl.OpenSdCardProxyFileSystem(ref baseFileSystem.Ref);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem2 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new StorageLayoutTypeSetFileSystem(ref baseFileSystem, StorageLayoutType.Bis));
				try
				{
					SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem3 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new AsynchronousAccessFileSystem(ref baseFileSystem2));
					try
					{
						using SharedRef<LibHac.FsSrv.Sf.IFileSystem> sharedRef = FileSystemInterfaceAdapter.CreateShared(ref baseFileSystem3, allowAllOperations: false);
						outFileSystem.SetByMove(ref sharedRef.Ref);
						return Result.Success;
					}
					finally
					{
						((global::System.IDisposable)baseFileSystem3).Dispose();
					}
				}
				finally
				{
					((global::System.IDisposable)baseFileSystem2).Dispose();
				}
			}
			finally
			{
				((global::System.IDisposable)baseFileSystem).Dispose();
			}
		}
	}

	public Result FormatSdCardFileSystem()
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.FormatSdCard))
		{
			return ResultFs.PermissionDenied.Log();
		}
		return _serviceImpl.FormatSdCardProxyFileSystem();
	}

	public Result FormatSdCardDryRun()
	{
		return _serviceImpl.FormatSdCardProxyFileSystem();
	}

	public Result IsExFatSupported(out bool isSupported)
	{
		isSupported = _serviceImpl.IsExFatSupported();
		return Result.Success;
	}

	public Result OpenImageDirectoryFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, ImageDirectoryId directoryId)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		Accessibility accessibilityFor = programInfo.AccessControl.GetAccessibilityFor(AccessibilityType.MountImageAndVideoStorage);
		if (!accessibilityFor.CanRead || !accessibilityFor.CanWrite)
		{
			return ResultFs.PermissionDenied.Log();
		}
		BaseFileSystemId fileSystemId;
		switch (directoryId)
		{
		case ImageDirectoryId.Nand:
			fileSystemId = BaseFileSystemId.ImageDirectoryNand;
			break;
		case ImageDirectoryId.SdCard:
			fileSystemId = BaseFileSystemId.ImageDirectorySdCard;
			break;
		default:
			return ResultFs.InvalidArgument.Log();
		}
		SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
		try
		{
			programInfo2 = _serviceImpl.OpenBaseFileSystem(ref baseFileSystem.Ref, fileSystemId);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			using SharedRef<LibHac.FsSrv.Sf.IFileSystem> sharedRef = FileSystemInterfaceAdapter.CreateShared(ref baseFileSystem, allowAllOperations: false);
			outFileSystem.SetByMove(ref sharedRef.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseFileSystem).Dispose();
		}
	}

	public Result OpenBisWiper(ref SharedRef<IWiper> outBisWiper, NativeHandle transferMemoryHandle, ulong transferMemorySize)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.OpenBisWiper))
		{
			return ResultFs.PermissionDenied.Log();
		}
		using UniqueRef<IWiper> uniqueRef = default(UniqueRef<IWiper>);
		programInfo2 = _serviceImpl.OpenBisWiper(ref uniqueRef.Ref, transferMemoryHandle, transferMemorySize);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		outBisWiper.Set(ref uniqueRef.Ref);
		return Result.Success;
	}
}
