using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Util;

namespace LibHac.FsSrv;

/// <summary>
/// Contains global functions for SaveDataSharedFileStorage.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public static class SaveDataSharedFileStorageGlobalMethods
{
	public static Result OpenSaveDataStorage(this FileSystemServer fsSrv, ref SharedRef<IStorage> outSaveDataStorage, [In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, SaveDataSpaceId spaceId, ulong saveDataId, OpenMode mode, Optional<SaveDataOpenTypeSetFileStorage.OpenType> type)
	{
		return fsSrv.Globals.SaveDataSharedFileStorage.SaveDataFileStorageHolder.OpenSaveDataStorage(ref outSaveDataStorage, ref baseFileSystem, spaceId, saveDataId, mode, type);
	}
}
