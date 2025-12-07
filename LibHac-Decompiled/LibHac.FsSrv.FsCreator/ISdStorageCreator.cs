using System;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSrv.FsCreator;

public interface ISdStorageCreator : global::System.IDisposable
{
	Result Create(ref SharedRef<IStorage> outStorage);
}
