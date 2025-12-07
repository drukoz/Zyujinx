using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSrv.FsCreator;

public class TargetManagerFileSystemCreator : ITargetManagerFileSystemCreator
{
	public Result Create(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref Path rootPath, bool openCaseSensitive, bool ensureRootPathExists, Result pathNotFoundResult)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result NormalizeCaseOfPath(out bool isSupported, ref Path path)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	Result ITargetManagerFileSystemCreator.Create(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref Path rootPath, bool openCaseSensitive, bool ensureRootPathExists, Result pathNotFoundResult)
	{
		return Create(ref outFileSystem, ref rootPath, openCaseSensitive, ensureRootPathExists, pathNotFoundResult);
	}
}
