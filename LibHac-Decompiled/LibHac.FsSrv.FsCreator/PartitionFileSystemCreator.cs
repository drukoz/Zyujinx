using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSystem;

namespace LibHac.FsSrv.FsCreator;

public class PartitionFileSystemCreator : IPartitionFileSystemCreator
{
	public Result Create(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage)
	{
		using SharedRef<PartitionFileSystem> sharedRef = new SharedRef<PartitionFileSystem>(new PartitionFileSystem());
		Result result = sharedRef.Get.Initialize(ref baseStorage);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outFileSystem.SetByMove(ref sharedRef.Ref);
		return Result.Success;
	}

	Result IPartitionFileSystemCreator.Create(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage)
	{
		return Create(ref outFileSystem, ref baseStorage);
	}
}
