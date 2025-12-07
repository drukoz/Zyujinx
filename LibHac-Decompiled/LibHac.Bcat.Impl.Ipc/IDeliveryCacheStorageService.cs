using System;
using LibHac.Common;

namespace LibHac.Bcat.Impl.Ipc;

public interface IDeliveryCacheStorageService : global::System.IDisposable
{
	Result CreateFileService(ref SharedRef<IDeliveryCacheFileService> outFileService);

	Result CreateDirectoryService(ref SharedRef<IDeliveryCacheDirectoryService> outDirectoryService);

	Result EnumerateDeliveryCacheDirectory(out int namesRead, global::System.Span<DirectoryName> nameBuffer);
}
