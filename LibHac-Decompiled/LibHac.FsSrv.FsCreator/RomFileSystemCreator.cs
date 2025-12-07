using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Tools.FsSystem.RomFs;

namespace LibHac.FsSrv.FsCreator;

public class RomFileSystemCreator : IRomFileSystemCreator
{
	public Result Create(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref SharedRef<IStorage> romFsStorage)
	{
		outFileSystem.Reset(new RomFsFileSystem(ref romFsStorage));
		return Result.Success;
	}

	Result IRomFileSystemCreator.Create(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref SharedRef<IStorage> romFsStorage)
	{
		return Create(ref outFileSystem, ref romFsStorage);
	}
}
