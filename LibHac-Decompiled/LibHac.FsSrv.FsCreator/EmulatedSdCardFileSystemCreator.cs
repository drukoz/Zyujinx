using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSrv.Impl;
using LibHac.Sdmmc;
using LibHac.Util;

namespace LibHac.FsSrv.FsCreator;

public class EmulatedSdCardFileSystemCreator : ISdCardProxyFileSystemCreator, global::System.IDisposable
{
	private const string DefaultPath = "/sdcard";

	private SdmmcApi _sdmmc;

	private SharedRef<IFileSystem> _rootFileSystem;

	private SharedRef<IFileSystem> _sdCardFileSystem;

	private string _path;

	public EmulatedSdCardFileSystemCreator(SdmmcApi sdmmc, [In][RequiresLocation] ref SharedRef<IFileSystem> rootFileSystem)
	{
		_sdmmc = sdmmc;
		_rootFileSystem = SharedRef<IFileSystem>.CreateCopy(ref rootFileSystem);
	}

	public EmulatedSdCardFileSystemCreator(SdmmcApi sdmmc, [In][RequiresLocation] ref SharedRef<IFileSystem> rootFileSystem, string path)
	{
		_sdmmc = sdmmc;
		_rootFileSystem = SharedRef<IFileSystem>.CreateCopy(ref rootFileSystem);
		_path = path;
	}

	public void Dispose()
	{
		_rootFileSystem.Destroy();
		_sdCardFileSystem.Destroy();
	}

	public Result Create(ref SharedRef<IFileSystem> outFileSystem, bool openCaseSensitive)
	{
		if (!_sdmmc.IsSdCardInserted(Port.SdCard0))
		{
			return ResultFs.PortSdCardNoDevice.Log();
		}
		if (_sdCardFileSystem.HasValue)
		{
			outFileSystem.SetByCopy(ref _sdCardFileSystem);
			return Result.Success;
		}
		if (!_rootFileSystem.HasValue)
		{
			return ResultFs.PreconditionViolation.Log();
		}
		string value = _path ?? "/sdcard";
		Path rootPath = new Path();
		try
		{
			Result result = rootPath.Initialize(StringUtils.StringToUtf8(value));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			PathFlags flags = default(PathFlags);
			flags.AllowEmptyPath();
			result = rootPath.Normalize(flags);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			SharedRef<IFileSystem> baseFileSystem = SharedRef<IFileSystem>.CreateCopy(ref _rootFileSystem);
			try
			{
				result = LibHac.FsSrv.Impl.Utility.WrapSubDirectory(ref _sdCardFileSystem, ref baseFileSystem, ref rootPath, createIfMissing: true);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				outFileSystem.SetByCopy(ref _sdCardFileSystem);
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)baseFileSystem).Dispose();
			}
		}
		finally
		{
			rootPath.Dispose();
		}
	}

	public Result Format(bool removeFromFatFsCache)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Format()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
