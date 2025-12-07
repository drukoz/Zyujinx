using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSystem;

namespace LibHac.FsSrv.FsCreator;

public class SubDirectoryFileSystemCreator : ISubDirectoryFileSystemCreator
{
	public Result Create(ref SharedRef<IFileSystem> outSubDirFileSystem, [In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, [In][RequiresLocation] ref Path path)
	{
		using UniqueRef<IDirectory> uniqueRef = default(UniqueRef<IDirectory>);
		Result result = baseFileSystem.Get.OpenDirectory(ref uniqueRef.Ref, ref path, OpenDirectoryMode.Directory);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		uniqueRef.Reset();
		using SharedRef<SubdirectoryFileSystem> sharedRef = new SharedRef<SubdirectoryFileSystem>(new SubdirectoryFileSystem(ref baseFileSystem));
		if (!sharedRef.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInSubDirectoryFileSystemCreatorA.Log();
		}
		result = sharedRef.Get.Initialize(ref path);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outSubDirFileSystem.SetByMove(ref sharedRef.Ref);
		return Result.Success;
	}

	Result ISubDirectoryFileSystemCreator.Create(ref SharedRef<IFileSystem> outSubDirFileSystem, [In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, [In][RequiresLocation] ref Path path)
	{
		return Create(ref outSubDirFileSystem, ref baseFileSystem, ref path);
	}
}
