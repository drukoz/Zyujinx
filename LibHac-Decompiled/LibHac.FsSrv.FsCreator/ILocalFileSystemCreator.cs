using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSrv.FsCreator;

public interface ILocalFileSystemCreator
{
	Result Create(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref Path rootPath, bool openCaseSensitive, bool ensureRootPathExists, Result pathNotFoundResult);

	Result Create(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref Path rootPath, bool openCaseSensitive)
	{
		return Create(ref outFileSystem, ref rootPath, openCaseSensitive, ensureRootPathExists: false, Result.Success).Ret();
	}
}
