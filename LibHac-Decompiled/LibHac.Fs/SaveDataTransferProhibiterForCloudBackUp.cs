using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.FsSrv.Sf;

namespace LibHac.Fs;

/// <summary>
/// An adapter that automatically closes a given <see cref="T:LibHac.FsSrv.Sf.ISaveDataTransferProhibiter" />
/// IPC service object when disposed.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
public class SaveDataTransferProhibiterForCloudBackUp : global::System.IDisposable
{
	private SharedRef<ISaveDataTransferProhibiter> _prohibiter;

	public SaveDataTransferProhibiterForCloudBackUp([In][RequiresLocation] ref SharedRef<ISaveDataTransferProhibiter> prohibiter)
	{
		_prohibiter = SharedRef<ISaveDataTransferProhibiter>.CreateCopy(ref prohibiter);
	}

	public void Dispose()
	{
		_prohibiter.Destroy();
	}
}
