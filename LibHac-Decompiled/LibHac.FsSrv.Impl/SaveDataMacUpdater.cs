using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs.Fsa;

namespace LibHac.FsSrv.Impl;

public class SaveDataMacUpdater : global::System.IDisposable
{
	private SharedRef<IFileSystem> _fileSystem;

	public SaveDataMacUpdater([In][RequiresLocation] ref SharedRef<IFileSystem> fileSystem)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result UpdateMac()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
