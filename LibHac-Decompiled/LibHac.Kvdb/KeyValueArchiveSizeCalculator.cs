using System.Runtime.CompilerServices;

namespace LibHac.Kvdb;

internal struct KeyValueArchiveSizeCalculator
{
	[field: CompilerGenerated]
	public long Size
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	public void Initialize()
	{
		Size = global::System.Runtime.CompilerServices.Unsafe.SizeOf<KeyValueArchiveHeader>();
	}

	public void AddEntry(int keySize, int valueSize)
	{
		Size += global::System.Runtime.CompilerServices.Unsafe.SizeOf<KeyValueArchiveEntryHeader>() + keySize + valueSize;
	}
}
