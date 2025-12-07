using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSrv.FsCreator;

/// <summary>
/// Configuration for <see cref="T:LibHac.FsSrv.FsCreator.EmulatedBisFileSystemCreator" /> that specifies how each
/// BIS partition is opened.
/// </summary>
public class EmulatedBisFileSystemCreatorConfig
{
	private const int ValidPartitionCount = 4;

	private SharedRef<IFileSystem> _rootFileSystem;

	[field: CompilerGenerated]
	private SharedRef<IFileSystem>[] PartitionFileSystems
	{
		[CompilerGenerated]
		get;
	} = new SharedRef<IFileSystem>[4];


	[field: CompilerGenerated]
	private string[] PartitionPaths
	{
		[CompilerGenerated]
		get;
	} = new string[4];


	public Result SetRootFileSystem([In][RequiresLocation] ref SharedRef<IFileSystem> fileSystem)
	{
		if (!fileSystem.HasValue)
		{
			return ResultFs.NullptrArgument.Log();
		}
		if (_rootFileSystem.HasValue)
		{
			return ResultFs.PreconditionViolation.Log();
		}
		_rootFileSystem.SetByCopy(ref fileSystem);
		return Result.Success;
	}

	public Result SetFileSystem(ref UniqueRef<IFileSystem> fileSystem, BisPartitionId partitionId)
	{
		if (!fileSystem.HasValue)
		{
			return ResultFs.NullptrArgument.Log();
		}
		if (!IsValidPartitionId(partitionId))
		{
			return ResultFs.InvalidArgument.Log();
		}
		PartitionFileSystems[GetArrayIndex(partitionId)].Set(ref fileSystem);
		return Result.Success;
	}

	public Result SetPath(string path, BisPartitionId partitionId)
	{
		if (path == null)
		{
			return ResultFs.NullptrArgument.Log();
		}
		if (!IsValidPartitionId(partitionId))
		{
			return ResultFs.InvalidArgument.Log();
		}
		PartitionPaths[GetArrayIndex(partitionId)] = path;
		return Result.Success;
	}

	public bool TryGetRootFileSystem(ref SharedRef<IFileSystem> outFileSystem)
	{
		outFileSystem.SetByCopy(ref _rootFileSystem);
		return outFileSystem.HasValue;
	}

	public bool TryGetFileSystem(ref SharedRef<IFileSystem> outFileSystem, BisPartitionId partitionId)
	{
		if (!IsValidPartitionId(partitionId))
		{
			return false;
		}
		outFileSystem.SetByCopy(ref PartitionFileSystems[GetArrayIndex(partitionId)]);
		return outFileSystem.HasValue;
	}

	public bool TryGetPartitionPath(out string path, BisPartitionId partitionId)
	{
		if (!IsValidPartitionId(partitionId))
		{
			UnsafeHelpers.SkipParamInit<string>(out path);
			return false;
		}
		path = PartitionPaths[GetArrayIndex(partitionId)];
		return path != null;
	}

	private int GetArrayIndex(BisPartitionId id)
	{
		return (int)(id - 28);
	}

	private bool IsValidPartitionId(BisPartitionId id)
	{
		if (id >= BisPartitionId.CalibrationFile)
		{
			return id <= BisPartitionId.System;
		}
		return false;
	}
}
