using System;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSrv.FsCreator;

public interface IGameCardFileSystemCreator : global::System.IDisposable
{
	Result Create(ref SharedRef<IFileSystem> outFileSystem, uint handle, GameCardPartition partitionType);
}
