using System;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSystem;

/// <summary>
/// Wraps an <see cref="T:LibHac.Fs.Fsa.IDirectory" />, converting its returned <see cref="T:LibHac.Result" />s to different
/// <see cref="T:LibHac.Result" />s based on the <see cref="M:LibHac.FsSystem.IResultConvertDirectory.ConvertResult(LibHac.Result)" /> function.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public abstract class IResultConvertDirectory : IDirectory
{
	private UniqueRef<IDirectory> _baseDirectory;

	protected IResultConvertDirectory(ref UniqueRef<IDirectory> baseDirectory)
	{
		_baseDirectory = new UniqueRef<IDirectory>(ref baseDirectory);
	}

	public override void Dispose()
	{
		_baseDirectory.Destroy();
		base.Dispose();
	}

	protected abstract Result ConvertResult(Result result);

	protected override Result DoRead(out long entriesRead, global::System.Span<DirectoryEntry> entryBuffer)
	{
		return ConvertResult(_baseDirectory.Get.Read(out entriesRead, entryBuffer)).Ret();
	}

	protected override Result DoGetEntryCount(out long entryCount)
	{
		return ConvertResult(_baseDirectory.Get.GetEntryCount(out entryCount)).Ret();
	}
}
