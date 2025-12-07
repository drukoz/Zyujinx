using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSrv.FsCreator;

public interface IPartitionFileSystemCreator
{
	Result Create(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage);
}
