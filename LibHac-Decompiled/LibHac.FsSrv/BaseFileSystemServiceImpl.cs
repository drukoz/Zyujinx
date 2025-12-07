using System;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSrv.FsCreator;
using LibHac.FsSrv.Impl;
using LibHac.FsSrv.Sf;
using LibHac.Sf;

namespace LibHac.FsSrv;

public class BaseFileSystemServiceImpl
{
	public delegate Result BisWiperCreator(ref UniqueRef<IWiper> outWiper, NativeHandle transferMemoryHandle, ulong transferMemorySize);

	public struct Configuration
	{
		public IBuiltInStorageFileSystemCreator BisFileSystemCreator;

		public IGameCardFileSystemCreator GameCardFileSystemCreator;

		public ISdCardProxyFileSystemCreator SdCardFileSystemCreator;

		public BisWiperCreator BisWiperCreator;

		public FileSystemServer FsServer;
	}

	private Configuration _config;

	public BaseFileSystemServiceImpl(in Configuration configuration)
	{
		_config = configuration;
	}

	public Result OpenBaseFileSystem(ref SharedRef<LibHac.Fs.Fsa.IFileSystem> outFileSystem, BaseFileSystemId fileSystemId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result FormatBaseFileSystem(BaseFileSystemId fileSystemId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenBisFileSystem(ref SharedRef<LibHac.Fs.Fsa.IFileSystem> outFileSystem, BisPartitionId partitionId)
	{
		return OpenBisFileSystem(ref outFileSystem, partitionId, caseSensitive: false);
	}

	public Result OpenBisFileSystem(ref SharedRef<LibHac.Fs.Fsa.IFileSystem> outFileSystem, BisPartitionId partitionId, bool caseSensitive)
	{
		Result result = _config.BisFileSystemCreator.Create(ref outFileSystem, partitionId, caseSensitive);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result CreatePaddingFile(long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result DeleteAllPaddingFiles()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenGameCardFileSystem(ref SharedRef<LibHac.Fs.Fsa.IFileSystem> outFileSystem, uint handle, GameCardPartition partitionId)
	{
		Result result = Result.Success;
		for (int i = 0; i < 2; i++)
		{
			result = _config.GameCardFileSystemCreator.Create(ref outFileSystem, handle, partitionId);
			if (!ResultFs.DataCorrupted.Includes(result))
			{
				break;
			}
		}
		return result;
	}

	public Result OpenSdCardProxyFileSystem(ref SharedRef<LibHac.Fs.Fsa.IFileSystem> outFileSystem)
	{
		return OpenSdCardProxyFileSystem(ref outFileSystem, openCaseSensitive: false);
	}

	public Result OpenSdCardProxyFileSystem(ref SharedRef<LibHac.Fs.Fsa.IFileSystem> outFileSystem, bool openCaseSensitive)
	{
		return _config.SdCardFileSystemCreator.Create(ref outFileSystem, openCaseSensitive);
	}

	public Result FormatSdCardProxyFileSystem()
	{
		return _config.SdCardFileSystemCreator.Format();
	}

	public Result FormatSdCardDryRun()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public bool IsExFatSupported()
	{
		return false;
	}

	public Result OpenBisWiper(ref UniqueRef<IWiper> outBisWiper, NativeHandle transferMemoryHandle, ulong transferMemorySize)
	{
		return _config.BisWiperCreator(ref outBisWiper, transferMemoryHandle, transferMemorySize);
	}

	internal Result GetProgramInfo(out ProgramInfo programInfo, ulong processId)
	{
		return new ProgramRegistryImpl(_config.FsServer).GetProgramInfo(out programInfo, processId);
	}
}
