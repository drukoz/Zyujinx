using System;

namespace LibHac.FsSrv.Impl;

public interface ISource : global::System.IDisposable
{
	Result Pull(out ulong outBytesRead, global::System.Span<byte> destination);

	Result GetRestRawDataSize(out long outSize);

	bool IsEnd();
}
