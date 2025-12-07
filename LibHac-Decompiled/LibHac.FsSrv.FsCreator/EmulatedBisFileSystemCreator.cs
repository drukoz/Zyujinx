using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSrv.Impl;

namespace LibHac.FsSrv.FsCreator;

/// <summary>
/// Provides <see cref="T:LibHac.Fs.Fsa.IFileSystem" /> objects for the built-in storage (BIS) partitions.
/// </summary>
/// <remarks>
/// An <see cref="T:LibHac.FsSrv.FsCreator.EmulatedBisFileSystemCreator" /> provides <see cref="T:LibHac.Fs.Fsa.IFileSystem" />s of the
/// four BIS partitions: <c>CalibrationFile</c>, <c>SafeMode</c>, <c>User</c> and <c>System</c>.
/// The source of each partition is determined by the (optionally) provided
/// <see cref="T:LibHac.FsSrv.FsCreator.EmulatedBisFileSystemCreatorConfig" />.<br />
/// There are multiple ways the source of a partition can be specified in the configuration. In order of precedence:
/// <list type="number">
/// <item><description>Set an <see cref="T:LibHac.Fs.Fsa.IFileSystem" /> object with <see cref="M:LibHac.FsSrv.FsCreator.EmulatedBisFileSystemCreatorConfig.SetFileSystem(LibHac.Common.UniqueRef{LibHac.Fs.Fsa.IFileSystem}@,LibHac.Fs.BisPartitionId)" />.<br />
/// The IFileSystem will directly be used for the specified partition.</description></item>
/// <item><description>Set a path with <see cref="M:LibHac.FsSrv.FsCreator.EmulatedBisFileSystemCreatorConfig.SetPath(System.String,LibHac.Fs.BisPartitionId)" />.<br />
/// The source for the partition will be the provided path in the root file system. e.g. at <c>/my/path</c> in the root FS.
/// The root file system must be set in the configuration when using this option.</description></item>
/// <item><description>Only set the root file system in the configuration.<br />
/// The source of the partition will be at its default path in the root file system.</description></item></list>
/// Default paths for each partition:<br />
/// <see cref="F:LibHac.Fs.BisPartitionId.CalibrationFile" />: <c>/bis/cal</c><br />
/// <see cref="F:LibHac.Fs.BisPartitionId.SafeMode" />: <c>/bis/safe</c><br />
/// <see cref="F:LibHac.Fs.BisPartitionId.User" />: <c>/bis/user</c><br />
/// <see cref="F:LibHac.Fs.BisPartitionId.System" />: <c>/bis/system</c><br />
/// </remarks>
public class EmulatedBisFileSystemCreator : IBuiltInStorageFileSystemCreator
{
	[field: CompilerGenerated]
	private EmulatedBisFileSystemCreatorConfig Config
	{
		[CompilerGenerated]
		get;
	}

	/// <summary>
	/// Initializes an <see cref="T:LibHac.FsSrv.FsCreator.EmulatedBisFileSystemCreator" /> with the default
	/// <see cref="T:LibHac.FsSrv.FsCreator.EmulatedBisFileSystemCreatorConfig" /> using the provided <see cref="T:LibHac.Fs.Fsa.IFileSystem" />.
	/// Each partition will be located at their default paths in this IFileSystem.
	/// </summary>
	/// <param name="rootFileSystem">The <see cref="T:LibHac.Fs.Fsa.IFileSystem" /> to use as the root file system.</param>
	public EmulatedBisFileSystemCreator([In][RequiresLocation] ref SharedRef<IFileSystem> rootFileSystem)
	{
		Config = new EmulatedBisFileSystemCreatorConfig();
		Config.SetRootFileSystem(ref rootFileSystem).ThrowIfFailure();
	}

	/// <summary>
	/// Initializes an <see cref="T:LibHac.FsSrv.FsCreator.EmulatedBisFileSystemCreator" /> with the provided configuration.
	/// </summary>
	/// <param name="config">The configuration to use.</param>
	public EmulatedBisFileSystemCreator(EmulatedBisFileSystemCreatorConfig config)
	{
		Config = config;
	}

	public Result Create(ref SharedRef<IFileSystem> outFileSystem, BisPartitionId partitionId, bool caseSensitive)
	{
		if (!IsValidPartitionId(partitionId))
		{
			return ResultFs.InvalidArgument.Log();
		}
		using SharedRef<IFileSystem> sharedRef = default(SharedRef<IFileSystem>);
		if (Config.TryGetFileSystem(ref sharedRef.Ref, partitionId))
		{
			outFileSystem.SetByMove(ref sharedRef.Ref);
			return Result.Success;
		}
		SharedRef<IFileSystem> baseFileSystem = default(SharedRef<IFileSystem>);
		try
		{
			if (!Config.TryGetRootFileSystem(ref baseFileSystem.Ref))
			{
				return ResultFs.PreconditionViolation.Log();
			}
			Path rootPath = new Path();
			try
			{
				U8Span value = GetPartitionPath(partitionId).ToU8Span();
				Result result = rootPath.Initialize(value);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				PathFlags flags = default(PathFlags);
				flags.AllowEmptyPath();
				result = rootPath.Normalize(flags);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				using SharedRef<IFileSystem> sharedRef2 = default(SharedRef<IFileSystem>);
				result = LibHac.FsSrv.Impl.Utility.WrapSubDirectory(ref sharedRef2.Ref, ref baseFileSystem, ref rootPath, createIfMissing: true);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				outFileSystem.SetByMove(ref sharedRef2.Ref);
				return Result.Success;
			}
			finally
			{
				rootPath.Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)baseFileSystem).Dispose();
		}
	}

	public Result SetBisRoot(BisPartitionId partitionId, string rootPath)
	{
		return Config.SetPath(rootPath, partitionId);
	}

	private bool IsValidPartitionId(BisPartitionId id)
	{
		if (id >= BisPartitionId.CalibrationFile)
		{
			return id <= BisPartitionId.System;
		}
		return false;
	}

	private string GetPartitionPath(BisPartitionId id)
	{
		if (Config.TryGetPartitionPath(out var path, id))
		{
			return path;
		}
		return GetDefaultPartitionPath(id);
	}

	/// <summary>
	/// Gets the default path for the specified partition.
	/// </summary>
	/// <param name="id">The partition ID of the path to get.</param>
	/// <returns>The default path for the specified partition.</returns>
	/// <remarks>These paths are the same paths that Nintendo uses on Windows.</remarks>
	private string GetDefaultPartitionPath(BisPartitionId id)
	{
		return id switch
		{
			BisPartitionId.CalibrationFile => "/bis/cal", 
			BisPartitionId.SafeMode => "/bis/safe", 
			BisPartitionId.User => "/bis/user", 
			BisPartitionId.System => "/bis/system", 
			_ => string.Empty, 
		};
	}
}
