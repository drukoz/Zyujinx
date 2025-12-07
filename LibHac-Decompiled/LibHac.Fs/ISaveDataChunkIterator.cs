using System;

namespace LibHac.Fs;

public interface ISaveDataChunkIterator : global::System.IDisposable
{
	ushort GetId();

	void Next();

	bool IsEnd();
}
