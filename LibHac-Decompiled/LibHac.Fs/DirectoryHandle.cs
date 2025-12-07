using System;
using LibHac.Fs.Fsa;
using LibHac.Fs.Impl;

namespace LibHac.Fs;

public readonly struct DirectoryHandle : global::System.IDisposable
{
	internal readonly DirectoryAccessor Directory;

	public bool IsValid => Directory != null;

	internal DirectoryHandle(DirectoryAccessor directory)
	{
		Directory = directory;
	}

	public void Dispose()
	{
		if (IsValid)
		{
			Directory.GetParent().Hos.Fs.CloseDirectory(this);
		}
	}
}
