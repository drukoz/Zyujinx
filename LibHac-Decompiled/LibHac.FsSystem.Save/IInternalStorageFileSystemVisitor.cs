using System;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSystem.Save;

public interface IInternalStorageFileSystemVisitor : global::System.IDisposable
{
	Result Visit(U8Span name, global::System.ReadOnlySpan<byte> buffer);

	Result Visit(U8Span name, IStorage storage);
}
