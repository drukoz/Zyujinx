using System;

namespace LibHac.FsSrv.Sf;

public interface ISaveDataChunkIterator : global::System.IDisposable
{
	Result Next();

	Result IsEnd(out bool isEnd);

	Result GetId(out uint chunkId);
}
