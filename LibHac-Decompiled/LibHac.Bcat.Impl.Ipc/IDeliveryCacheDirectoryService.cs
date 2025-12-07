using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LibHac.Bcat.Impl.Ipc;

public interface IDeliveryCacheDirectoryService : global::System.IDisposable
{
	Result Open([In][RequiresLocation] ref DirectoryName name);

	Result Read(out int entriesRead, global::System.Span<DeliveryCacheDirectoryEntry> entryBuffer);

	Result GetCount(out int count);
}
