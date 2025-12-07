using System;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSrv.FsCreator;

public interface IGameCardStorageCreator : global::System.IDisposable
{
	Result CreateReadOnly(uint handle, ref SharedRef<IStorage> outStorage);

	Result CreateSecureReadOnly(uint handle, ref SharedRef<IStorage> outStorage);

	Result CreateWriteOnly(uint handle, ref SharedRef<IStorage> outStorage);
}
