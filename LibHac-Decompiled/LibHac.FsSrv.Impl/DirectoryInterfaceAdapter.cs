using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSrv.Sf;
using LibHac.Sf;

namespace LibHac.FsSrv.Impl;

/// <summary>
/// Wraps an <see cref="T:LibHac.Fs.Fsa.IDirectory" /> to allow interfacing with it via the <see cref="T:LibHac.FsSrv.Sf.IDirectory" /> interface over IPC.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public class DirectoryInterfaceAdapter : LibHac.FsSrv.Sf.IDirectory, global::System.IDisposable
{
	private SharedRef<FileSystemInterfaceAdapter> _parentFs;

	private UniqueRef<LibHac.Fs.Fsa.IDirectory> _baseDirectory;

	public DirectoryInterfaceAdapter(ref UniqueRef<LibHac.Fs.Fsa.IDirectory> baseDirectory, [In][RequiresLocation] ref SharedRef<FileSystemInterfaceAdapter> parentFileSystem)
	{
		_parentFs = SharedRef<FileSystemInterfaceAdapter>.CreateCopy(ref parentFileSystem);
		_baseDirectory = new UniqueRef<LibHac.Fs.Fsa.IDirectory>(ref baseDirectory);
	}

	public void Dispose()
	{
		_baseDirectory.Destroy();
		_parentFs.Destroy();
	}

	public Result Read(out long entriesRead, OutBuffer entryBuffer)
	{
		UnsafeHelpers.SkipParamInit<long>(out entriesRead);
		global::System.Span<DirectoryEntry> entryBuffer2 = entryBuffer.AsSpan<DirectoryEntry>();
		Result result = Result.Success;
		long entriesRead2 = 0L;
		for (int i = 0; i < 2; i++)
		{
			result = _baseDirectory.Get.Read(out entriesRead2, entryBuffer2);
			if (!ResultFs.DataCorrupted.Includes(result))
			{
				break;
			}
		}
		if (result.IsFailure())
		{
			return result.Miss();
		}
		entriesRead = entriesRead2;
		return Result.Success;
	}

	public Result GetEntryCount(out long entryCount)
	{
		UnsafeHelpers.SkipParamInit<long>(out entryCount);
		long entryCount2;
		Result entryCount3 = _baseDirectory.Get.GetEntryCount(out entryCount2);
		if (entryCount3.IsFailure())
		{
			return entryCount3.Miss();
		}
		entryCount = entryCount2;
		return Result.Success;
	}
}
