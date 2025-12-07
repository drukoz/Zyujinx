using System;
using LibHac.Sf;

namespace LibHac.FsSrv.Sf;

public interface ISaveDataChunkImporter : global::System.IDisposable
{
	Result Push(InBuffer buffer, ulong size);
}
