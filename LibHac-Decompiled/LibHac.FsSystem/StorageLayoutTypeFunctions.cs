namespace LibHac.FsSystem;

/// <summary>
/// Contains functions for validating the storage layout type flag.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
internal static class StorageLayoutTypeFunctions
{
	public static bool IsStorageFlagValid(StorageLayoutType storageFlag)
	{
		return storageFlag != (StorageLayoutType)0;
	}
}
