using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSrv.FsCreator;

public interface ISubDirectoryFileSystemCreator
{
	Result Create(ref SharedRef<IFileSystem> outSubDirFileSystem, [In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, [In][RequiresLocation] ref Path path);
}
