using System;
using LibHac.Common;
using LibHac.Sf;

namespace LibHac.Fs.Shim;

public static class SaveDataMover
{
	public static Result OpenSaveDataMover(this FileSystemClient fs, ref UniqueRef<ISaveDataMover> outMover, SaveDataSpaceId sourceSpaceId, SaveDataSpaceId destinationSpaceId, NativeHandle workBufferHandle, ulong workBufferSize)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
