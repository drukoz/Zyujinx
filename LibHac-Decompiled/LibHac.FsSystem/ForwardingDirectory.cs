using System;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSystem;

/// <summary>
/// An <see cref="T:LibHac.Fs.Fsa.IDirectory" /> wrapper that forwards all calls to the base <see cref="T:LibHac.Fs.Fsa.IDirectory" />.
/// Primarily meant for use as a base class when the derived class only needs to override some of the methods.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public class ForwardingDirectory : IDirectory
{
	protected UniqueRef<IDirectory> BaseDirectory;

	protected ForwardingDirectory(ref UniqueRef<IDirectory> baseDirectory)
	{
		BaseDirectory = new UniqueRef<IDirectory>(ref baseDirectory);
	}

	public override void Dispose()
	{
		BaseDirectory.Destroy();
		base.Dispose();
	}

	protected override Result DoRead(out long entriesRead, global::System.Span<DirectoryEntry> entryBuffer)
	{
		return BaseDirectory.Get.Read(out entriesRead, entryBuffer);
	}

	protected override Result DoGetEntryCount(out long entryCount)
	{
		return BaseDirectory.Get.GetEntryCount(out entryCount);
	}
}
