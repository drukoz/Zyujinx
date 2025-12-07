using System.Runtime.CompilerServices;
using LibHac.FsSrv.FsCreator;
using LibHac.FsSrv.Storage;
using LibHac.FsSystem;

namespace LibHac.FsSrv;

/// <summary>
/// Contains the configuration for creating a new <see cref="T:LibHac.FsSrv.FileSystemServer" />.
/// </summary>
public class FileSystemServerConfig
{
	/// <summary>
	/// The <see cref="T:LibHac.FsSrv.FsCreator.FileSystemCreatorInterfaces" /> used for creating filesystems.
	/// </summary>
	[field: CompilerGenerated]
	public FileSystemCreatorInterfaces FsCreators
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	/// <summary>
	/// An <see cref="T:LibHac.FsSrv.Storage.IStorageDeviceManagerFactory" /> for managing the gamecard and SD card.
	/// </summary>
	[field: CompilerGenerated]
	public IStorageDeviceManagerFactory StorageDeviceManagerFactory
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	/// <summary>
	/// A keyset containing rights IDs and title keys.
	/// If null, an empty set will be created.
	/// </summary>
	[field: CompilerGenerated]
	public ExternalKeySet ExternalKeySet
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	/// <summary>
	/// Used for generating random data for save data.
	/// </summary>
	[field: CompilerGenerated]
	public RandomDataGenerator RandomGenerator
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}
}
