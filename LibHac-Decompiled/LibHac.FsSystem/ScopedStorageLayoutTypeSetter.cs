using System;
using System.Runtime.InteropServices;

namespace LibHac.FsSystem;

[StructLayout(0, Size = 1)]
internal struct ScopedStorageLayoutTypeSetter : global::System.IDisposable
{
	public ScopedStorageLayoutTypeSetter(StorageLayoutType storageFlag)
	{
	}

	public void Dispose()
	{
	}
}
