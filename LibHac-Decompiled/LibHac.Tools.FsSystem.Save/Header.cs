using System;
using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Common.Keys;
using LibHac.Crypto;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem.Save;

public class Header
{
	[field: CompilerGenerated]
	public IStorage MainStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public IStorage MainHeader
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public IStorage DuplexHeader
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public IStorage DataIvfcHeader
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public IStorage JournalHeader
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public IStorage SaveHeader
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public IStorage MainRemapHeader
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public IStorage MetaDataRemapHeader
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public IStorage ExtraDataStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public IStorage FatIvfcHeader
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public IStorage DuplexMasterBitmapA
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public IStorage DuplexMasterBitmapB
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public IStorage DataIvfcMaster
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public IStorage FatIvfcMaster
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public byte[] Cmac
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public FsLayout Layout
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public DuplexHeader Duplex
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public IvfcHeader Ivfc
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public IvfcHeader FatIvfc
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public ExtraData ExtraData
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public IStorage MasterHash
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public Validity SignatureValidity
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public Validity HeaderHashValidity
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public byte[] Data
	{
		[CompilerGenerated]
		get;
	}

	public Header(IStorage storage, KeySet keySet)
	{
		//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bf: Expected O, but got Unknown
		MainStorage = storage;
		MainHeader = MainStorage.Slice(256L, 512L);
		DuplexHeader = MainStorage.Slice(768L, 68L);
		DataIvfcHeader = MainStorage.Slice(836L, 192L);
		JournalHeader = MainStorage.Slice(1032L, 512L);
		SaveHeader = MainStorage.Slice(1544L, 72L);
		MainRemapHeader = MainStorage.Slice(1616L, 64L);
		MetaDataRemapHeader = MainStorage.Slice(1680L, 64L);
		ExtraDataStorage = MainStorage.Slice(1752L, 1024L);
		FatIvfcHeader = MainStorage.Slice(2776L, 192L);
		Layout = new FsLayout(MainHeader);
		DuplexMasterBitmapA = MainStorage.Slice(Layout.DuplexMasterOffsetA, Layout.DuplexMasterSize);
		DuplexMasterBitmapB = MainStorage.Slice(Layout.DuplexMasterOffsetB, Layout.DuplexMasterSize);
		DataIvfcMaster = MainStorage.Slice(Layout.IvfcMasterHashOffsetA, Layout.IvfcMasterHashSize);
		FatIvfcMaster = MainStorage.Slice(Layout.FatIvfcMasterHashA, Layout.IvfcMasterHashSize);
		BinaryReader val = new BinaryReader(storage.AsStream());
		val.BaseStream.Position = 0L;
		Data = val.ReadBytes(16384);
		val.BaseStream.Position = 0L;
		Cmac = val.ReadBytes(16);
		val.BaseStream.Position = 256L;
		val.BaseStream.Position = 768L;
		Duplex = new DuplexHeader(val);
		val.BaseStream.Position = 1752L;
		ExtraData = new ExtraData(val);
		Ivfc = new IvfcHeader(DataIvfcHeader)
		{
			NumLevels = 5
		};
		if (Layout.Version >= 327680)
		{
			FatIvfc = new IvfcHeader(FatIvfcHeader)
			{
				NumLevels = 4
			};
		}
		MasterHash = storage.Slice(Layout.IvfcMasterHashOffsetA, Layout.IvfcMasterHashSize);
		global::System.Span<byte> span = stackalloc byte[32];
		Sha256.GenerateSha256Hash(global::System.Span<byte>.op_Implicit(MemoryExtensions.AsSpan<byte>(Data, 768, 15616)), span);
		HeaderHashValidity = ((!Utilities.SpansEqual<byte>(global::System.Span<byte>.op_Implicit(Layout.Hash), span)) ? Validity.Invalid : Validity.Valid);
		SignatureValidity = ValidateSignature(keySet);
	}

	private Validity ValidateSignature(KeySet keySet)
	{
		global::System.Span<byte> obj = stackalloc byte[16];
		Aes.CalculateCmac(obj, global::System.Span<byte>.op_Implicit(MemoryExtensions.AsSpan<byte>(Data, 256, 512)), keySet.DeviceUniqueSaveMacKeys[0]);
		if (!CryptoUtil.IsSameBytes(global::System.Span<byte>.op_Implicit(obj), global::System.ReadOnlySpan<byte>.op_Implicit(Cmac), 16))
		{
			return Validity.Invalid;
		}
		return Validity.Valid;
	}
}
