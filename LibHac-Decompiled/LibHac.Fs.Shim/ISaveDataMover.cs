using System;

namespace LibHac.Fs.Shim;

public interface ISaveDataMover : global::System.IDisposable
{
	Result Register(ulong saveDataId);

	Result Process(out long outRemainingSize, long sizeToProcess);

	Result Cancel();
}
