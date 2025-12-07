using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LibHac.Bcat.Impl.Ipc;

public interface IDeliveryCacheFileService : global::System.IDisposable
{
	Result Open([In][RequiresLocation] ref DirectoryName directoryName, [In][RequiresLocation] ref FileName fileName);

	Result Read(out long bytesRead, long offset, global::System.Span<byte> destination);

	Result GetSize(out long size);

	Result GetDigest(out Digest digest);
}
