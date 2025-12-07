using System;
using LibHac.Fs;

namespace LibHac.FsSystem;

/// <summary>
/// Used when adding an <see cref="T:LibHac.FsSystem.ISaveDataExtraDataAccessor" /> to the
/// <see cref="T:LibHac.FsSrv.Impl.SaveDataExtraDataAccessorCacheManager" />. When an extra data accessor is disposed, the accessor will
/// use this interface to notify the cache manager that it should be removed from the extra data cache.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0 (FS 14.1.0)</remarks>
public interface ISaveDataExtraDataAccessorObserver : global::System.IDisposable
{
	void Unregister(SaveDataSpaceId spaceId, ulong saveDataId);
}
