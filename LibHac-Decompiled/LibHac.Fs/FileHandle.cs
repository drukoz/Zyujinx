using System;
using LibHac.Fs.Fsa;
using LibHac.Fs.Impl;

namespace LibHac.Fs;

public readonly struct FileHandle : global::System.IDisposable
{
	internal readonly FileAccessor File;

	public bool IsValid => File != null;

	internal FileHandle(FileAccessor file)
	{
		File = file;
	}

	public void Dispose()
	{
		if (IsValid)
		{
			File.Hos.Fs.CloseFile(this);
		}
	}
}
