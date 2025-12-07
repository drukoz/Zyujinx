using System;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Storage;
using LibHac.GcSrv;

namespace LibHac.FsSrv.FsCreator;

/// <summary>
/// Creates <see cref="T:LibHac.Fs.IStorage" />s to the currently mounted game card.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
public class GameCardStorageCreator : IGameCardStorageCreator, global::System.IDisposable
{
	private readonly FileSystemServer _fsServer;

	public GameCardStorageCreator(FileSystemServer fsServer)
	{
		_fsServer = fsServer;
	}

	public void Dispose()
	{
	}

	public Result CreateReadOnly(uint handle, ref SharedRef<IStorage> outStorage)
	{
		return _fsServer.Storage.OpenGameCardStorage(ref outStorage, OpenGameCardAttribute.ReadOnly, handle).Ret();
	}

	public Result CreateSecureReadOnly(uint handle, ref SharedRef<IStorage> outStorage)
	{
		return _fsServer.Storage.OpenGameCardStorage(ref outStorage, OpenGameCardAttribute.SecureReadOnly, handle).Ret();
	}

	public Result CreateWriteOnly(uint handle, ref SharedRef<IStorage> outStorage)
	{
		return _fsServer.Storage.OpenGameCardStorage(ref outStorage, OpenGameCardAttribute.WriteOnly, handle).Ret();
	}
}
