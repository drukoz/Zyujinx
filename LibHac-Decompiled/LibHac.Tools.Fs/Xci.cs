using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Common.Keys;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Tools.FsSystem;

namespace LibHac.Tools.Fs;

public class Xci
{
	[field: CompilerGenerated]
	public XciHeader Header
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	internal IStorage BaseStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private object InitLocker
	{
		[CompilerGenerated]
		get;
	} = new object();


	[field: CompilerGenerated]
	private XciPartition RootPartition
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	public Xci(KeySet keySet, IStorage storage)
	{
		BaseStorage = storage;
		Header = new XciHeader(keySet, storage.AsStream());
		if (Header.HasInitialData)
		{
			BaseStorage = storage.Slice(4096L);
		}
	}

	public bool HasPartition(XciPartitionType type)
	{
		if (type == XciPartitionType.Root)
		{
			return true;
		}
		return GetRootPartition().FileExists("/" + type.GetFileName());
	}

	public XciPartition OpenPartition(XciPartitionType type)
	{
		XciPartition rootPartition = GetRootPartition();
		if (type == XciPartitionType.Root)
		{
			return rootPartition;
		}
		string value = "/" + type.GetFileName();
		using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
		rootPartition.OpenFile(ref uniqueRef.Ref, value.ToU8Span(), OpenMode.Read).ThrowIfFailure();
		return new XciPartition(uniqueRef.Release().AsStorage());
	}

	private XciPartition GetRootPartition()
	{
		if (RootPartition != null)
		{
			return RootPartition;
		}
		InitializeRootPartition();
		return RootPartition;
	}

	private void InitializeRootPartition()
	{
		lock (InitLocker)
		{
			if (RootPartition == null)
			{
				IStorage storage = BaseStorage.Slice(Header.RootPartitionOffset);
				RootPartition = new XciPartition(storage)
				{
					Offset = Header.RootPartitionOffset,
					HashValidity = Header.PartitionFsHeaderValidity
				};
			}
		}
	}
}
