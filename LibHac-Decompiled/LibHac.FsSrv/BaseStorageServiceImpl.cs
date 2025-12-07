using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.FsCreator;
using LibHac.FsSrv.Impl;

namespace LibHac.FsSrv;

public class BaseStorageServiceImpl
{
	public struct Configuration
	{
		public IBuiltInStorageCreator BisStorageCreator;

		public IGameCardStorageCreator GameCardStorageCreator;

		public FileSystemServer FsServer;
	}

	private Configuration _config;

	internal FileSystemServer FsServer => _config.FsServer;

	public BaseStorageServiceImpl(in Configuration configuration)
	{
		_config = configuration;
	}

	internal Result GetProgramInfo(out ProgramInfo programInfo, ulong processId)
	{
		return new ProgramRegistryImpl(_config.FsServer).GetProgramInfo(out programInfo, processId);
	}

	public Result OpenBisStorage(ref SharedRef<IStorage> outStorage, BisPartitionId partitionId)
	{
		return _config.BisStorageCreator.Create(ref outStorage, partitionId);
	}

	public Result InvalidateBisCache()
	{
		return _config.BisStorageCreator.InvalidateCache();
	}

	public Result OpenGameCardPartition(ref SharedRef<IStorage> outStorage, uint handle, GameCardPartitionRaw partitionId)
	{
		return partitionId switch
		{
			GameCardPartitionRaw.NormalReadOnly => _config.GameCardStorageCreator.CreateReadOnly(handle, ref outStorage), 
			GameCardPartitionRaw.SecureReadOnly => _config.GameCardStorageCreator.CreateSecureReadOnly(handle, ref outStorage), 
			GameCardPartitionRaw.RootWriteOnly => _config.GameCardStorageCreator.CreateWriteOnly(handle, ref outStorage), 
			_ => ResultFs.InvalidArgument.Log(), 
		};
	}
}
