using System;

namespace LibHac.FsSrv.Impl;

public interface ISink : global::System.IDisposable
{
	Result Push(global::System.ReadOnlySpan<byte> data);

	Result FinalizeObject();
}
