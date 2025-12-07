using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSrv.FsCreator;

public interface ITargetManagerFileSystemCreator
{
	Result Create(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref Path rootPath, bool openCaseSensitive, bool ensureRootPathExists, Result pathNotFoundResult);

	Result NormalizeCaseOfPath(out bool isSupported, ref Path path);
}
