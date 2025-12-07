using System;
using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Ncm;
using LibHac.Tools.FsSystem.NcaUtils;

namespace LibHac.Tools.Ncm;

public class Cnmt
{
	[field: CompilerGenerated]
	public ulong TitleId
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public TitleVersion TitleVersion
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public ContentMetaType Type
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public byte FieldD
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int TableOffset
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int ContentEntryCount
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int MetaEntryCount
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public ContentMetaAttribute ContentMetaAttributes
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public CnmtContentEntry[] ContentEntries
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public CnmtContentMetaEntry[] MetaEntries
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public ulong ApplicationTitleId
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public ulong PatchTitleId
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public TitleVersion MinimumSystemVersion
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public TitleVersion MinimumApplicationVersion
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public CnmtExtended ExtendedData
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public byte[] Hash
	{
		[CompilerGenerated]
		get;
	}

	public Cnmt()
	{
	}

	public Cnmt(Stream file)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Expected O, but got Unknown
		BinaryReader val = new BinaryReader(file);
		try
		{
			TitleId = val.ReadUInt64();
			uint version = val.ReadUInt32();
			Type = (ContentMetaType)val.ReadByte();
			TitleVersion = new TitleVersion(version, (int)Type < 128);
			FieldD = val.ReadByte();
			TableOffset = val.ReadUInt16();
			ContentEntryCount = val.ReadUInt16();
			MetaEntryCount = val.ReadUInt16();
			ContentMetaAttributes = (ContentMetaAttribute)val.ReadByte();
			file.Position += 7;
			bool flag = val.ReadInt32() != 0;
			switch (Type)
			{
			case ContentMetaType.Application:
				ApplicationTitleId = TitleId;
				PatchTitleId = val.ReadUInt64();
				MinimumSystemVersion = new TitleVersion(val.ReadUInt32(), isSystemTitle: true);
				break;
			case ContentMetaType.Patch:
				ApplicationTitleId = val.ReadUInt64();
				MinimumSystemVersion = new TitleVersion(val.ReadUInt32(), isSystemTitle: true);
				break;
			case ContentMetaType.AddOnContent:
				ApplicationTitleId = val.ReadUInt64();
				MinimumApplicationVersion = new TitleVersion(val.ReadUInt32());
				break;
			}
			int num = (flag ? 24 : 32);
			file.Position = num + TableOffset;
			ContentEntries = new CnmtContentEntry[ContentEntryCount];
			MetaEntries = new CnmtContentMetaEntry[MetaEntryCount];
			for (int i = 0; i < ContentEntryCount; i++)
			{
				ContentEntries[i] = new CnmtContentEntry(val);
			}
			for (int j = 0; j < MetaEntryCount; j++)
			{
				MetaEntries[j] = new CnmtContentMetaEntry(val);
			}
			if (Type == ContentMetaType.Patch)
			{
				ExtendedData = new CnmtExtended(val);
			}
			Hash = val.ReadBytes(32);
		}
		finally
		{
			((global::System.IDisposable)val)?.Dispose();
		}
	}
}
