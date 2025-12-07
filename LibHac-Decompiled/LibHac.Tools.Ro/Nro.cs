using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Fs;
using LibHac.Tools.FsSystem;

namespace LibHac.Tools.Ro;

public class Nro
{
	[field: CompilerGenerated]
	public NroStart Start
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public NroHeader Header
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public NroAssetHeader AssetHeader
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private IStorage Storage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private IStorage AssetStorage
	{
		[CompilerGenerated]
		get;
	}

	public Nro(IStorage storage)
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Expected O, but got Unknown
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Expected O, but got Unknown
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		Storage = storage;
		BinaryReader reader = new BinaryReader(Storage.AsStream());
		Start = new NroStart(reader);
		Header = new NroHeader(reader);
		if (Header.Magic != "NRO0")
		{
			throw new InvalidDataException("NRO0 magic is incorrect!");
		}
		Storage.GetSize(out var size).ThrowIfFailure();
		if (Header.Size < size)
		{
			AssetStorage = Storage.Slice(Header.Size);
			BinaryReader reader2 = new BinaryReader(AssetStorage.AsStream());
			AssetHeader = new NroAssetHeader(reader2);
			if (AssetHeader.Magic != "ASET")
			{
				throw new InvalidDataException("ASET magic is incorrect!");
			}
		}
	}

	public IStorage OpenNroSegment(NroSegmentType type, bool leaveOpen)
	{
		NroSegment nroSegment = Header.NroSegments[(int)type];
		if (nroSegment.Size == 0)
		{
			return new NullStorage(0L);
		}
		return Storage.Slice(nroSegment.FileOffset, nroSegment.Size, leaveOpen);
	}

	public IStorage OpenNroAssetSection(NroAssetType type, bool leaveOpen)
	{
		NroAssetSection nroAssetSection = AssetHeader.NroAssetSections[(int)type];
		if (nroAssetSection.Size == 0)
		{
			return new NullStorage(0L);
		}
		return AssetStorage.Slice(nroAssetSection.FileOffset, nroAssetSection.Size, leaveOpen);
	}
}
