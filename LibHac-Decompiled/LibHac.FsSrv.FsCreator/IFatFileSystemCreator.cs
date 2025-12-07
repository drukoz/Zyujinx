using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fat;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSrv.FsCreator;

public interface IFatFileSystemCreator
{
	Result Create(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, FatAttribute attribute, int driveId, Result invalidFatFormatResult, Result usableSpaceNotEnoughResult);

	Result Format([In][RequiresLocation] ref SharedRef<IStorage> partitionStorage, FatAttribute attribute, FatFormatParam formatParam, int driveId, Result invalidFatFormatResult, Result usableSpaceNotEnoughResult);
}
