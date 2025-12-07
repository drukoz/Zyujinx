using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs.Fsa;
using LibHac.FsSrv.Sf;
using LibHac.Sf;

namespace LibHac.Fs.Impl;

/// <summary>
/// An adapter for using an <see cref="T:LibHac.FsSrv.Sf.IDirectory" /> service object as an <see cref="T:LibHac.Fs.Fsa.IDirectory" />. Used
/// when receiving a Horizon IPC directory object so it can be used as an <see cref="T:LibHac.Fs.Fsa.IDirectory" /> locally.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
internal class DirectoryServiceObjectAdapter : LibHac.Fs.Fsa.IDirectory
{
	private SharedRef<LibHac.FsSrv.Sf.IDirectory> _baseDirectory;

	public DirectoryServiceObjectAdapter([In][RequiresLocation] ref SharedRef<LibHac.FsSrv.Sf.IDirectory> baseDirectory)
	{
		_baseDirectory = SharedRef<LibHac.FsSrv.Sf.IDirectory>.CreateCopy(ref baseDirectory);
	}

	public override void Dispose()
	{
		_baseDirectory.Destroy();
		base.Dispose();
	}

	protected override Result DoRead(out long entriesRead, global::System.Span<DirectoryEntry> entryBuffer)
	{
		global::System.Span<byte> buffer = MemoryMarshal.Cast<DirectoryEntry, byte>(entryBuffer);
		return _baseDirectory.Get.Read(out entriesRead, new OutBuffer(buffer));
	}

	protected override Result DoGetEntryCount(out long entryCount)
	{
		return _baseDirectory.Get.GetEntryCount(out entryCount);
	}
}
