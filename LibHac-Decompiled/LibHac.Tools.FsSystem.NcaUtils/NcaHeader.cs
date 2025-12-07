using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.Keys;
using LibHac.Crypto;
using LibHac.Fs;
using LibHac.Tools.Crypto;
using LibHac.Util;

namespace LibHac.Tools.FsSystem.NcaUtils;

public struct NcaHeader
{
	[StructLayout(2, Size = 3072)]
	private struct NcaHeaderStruct
	{
		public const int RightsIdOffset = 560;

		public const int RightsIdSize = 16;

		public const int SectionEntriesOffset = 576;

		public const int FsHeaderHashOffset = 640;

		public const int FsHeaderHashSize = 32;

		public const int KeyAreaOffset = 768;

		public const int KeyAreaSize = 256;

		public const int FsHeadersOffset = 1024;

		public const int FsHeaderSize = 512;

		[FieldOffset(0)]
		public byte Signature1;

		[FieldOffset(256)]
		public byte Signature2;

		[FieldOffset(512)]
		public uint Magic;

		[FieldOffset(516)]
		public byte DistributionType;

		[FieldOffset(517)]
		public byte ContentType;

		[FieldOffset(518)]
		public byte KeyGeneration1;

		[FieldOffset(519)]
		public byte KeyAreaKeyIndex;

		[FieldOffset(520)]
		public long NcaSize;

		[FieldOffset(528)]
		public ulong TitleId;

		[FieldOffset(536)]
		public int ContentIndex;

		[FieldOffset(540)]
		public uint SdkVersion;

		[FieldOffset(544)]
		public byte KeyGeneration2;
	}

	[StructLayout(0, Pack = 1, Size = 16)]
	private struct NcaSectionEntryStruct
	{
		public const int SectionEntrySize = 16;

		public int StartBlock;

		public int EndBlock;

		public bool IsEnabled;
	}

	internal const int HeaderSize = 3072;

	internal const int HeaderSectorSize = 512;

	internal const int BlockSize = 512;

	internal const int SectionCount = 4;

	private readonly global::System.Memory<byte> _header;

	[field: CompilerGenerated]
	public NcaVersion FormatVersion
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public bool IsEncrypted
	{
		[CompilerGenerated]
		get;
	}

	private ref NcaHeaderStruct Header => ref global::System.Runtime.CompilerServices.Unsafe.As<byte, NcaHeaderStruct>(ref _header.Span[0]);

	public global::System.Span<byte> Signature1 => _header.Span.Slice(0, 256);

	public global::System.Span<byte> Signature2 => _header.Span.Slice(256, 256);

	public uint Magic
	{
		get
		{
			return Header.Magic;
		}
		set
		{
			Header.Magic = value;
		}
	}

	public int Version => _header.Span[515] - 48;

	public DistributionType DistributionType
	{
		get
		{
			return (DistributionType)Header.DistributionType;
		}
		set
		{
			Header.DistributionType = (byte)value;
		}
	}

	public NcaContentType ContentType
	{
		get
		{
			return (NcaContentType)Header.ContentType;
		}
		set
		{
			Header.ContentType = (byte)value;
		}
	}

	public byte KeyGeneration
	{
		get
		{
			return Math.Max(Header.KeyGeneration1, Header.KeyGeneration2);
		}
		set
		{
			if (value > 2)
			{
				Header.KeyGeneration1 = 2;
				Header.KeyGeneration2 = value;
			}
			else
			{
				Header.KeyGeneration1 = value;
				Header.KeyGeneration2 = 0;
			}
		}
	}

	public byte KeyAreaKeyIndex
	{
		get
		{
			return Header.KeyAreaKeyIndex;
		}
		set
		{
			Header.KeyAreaKeyIndex = value;
		}
	}

	public long NcaSize
	{
		get
		{
			return Header.NcaSize;
		}
		set
		{
			Header.NcaSize = value;
		}
	}

	public ulong TitleId
	{
		get
		{
			return Header.TitleId;
		}
		set
		{
			Header.TitleId = value;
		}
	}

	public int ContentIndex
	{
		get
		{
			return Header.ContentIndex;
		}
		set
		{
			Header.ContentIndex = value;
		}
	}

	public TitleVersion SdkVersion
	{
		get
		{
			return new TitleVersion(Header.SdkVersion);
		}
		set
		{
			Header.SdkVersion = value.Version;
		}
	}

	public global::System.Span<byte> RightsId => _header.Span.Slice(560, 16);

	public bool HasRightsId => !RightsId.IsZeros();

	private static global::System.ReadOnlySpan<byte> Nca0FixedBodyKeySha256Hash => (global::System.ReadOnlySpan<byte>)new byte[32]
	{
		154, 187, 210, 17, 134, 0, 33, 157, 122, 220,
		91, 67, 149, 248, 78, 253, 255, 107, 37, 239,
		159, 150, 133, 40, 24, 158, 118, 176, 146, 240,
		106, 203
	};

	public NcaHeader(KeySet keySet, IStorage headerStorage)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		ValueTuple<byte[], bool> val = DecryptHeader(keySet, headerStorage);
		byte[] item = val.Item1;
		bool item2 = val.Item2;
		_header = global::System.Memory<byte>.op_Implicit(item);
		IsEncrypted = item2;
		FormatVersion = DetectNcaVersion(global::System.Span<byte>.op_Implicit(_header.Span));
	}

	public global::System.Span<byte> GetKeyArea()
	{
		return _header.Span.Slice(768, 256);
	}

	private ref NcaSectionEntryStruct GetSectionEntry(int index)
	{
		ValidateSectionIndex(index);
		int num = 576 + 16 * index;
		return ref global::System.Runtime.CompilerServices.Unsafe.As<byte, NcaSectionEntryStruct>(ref _header.Span[num]);
	}

	public long GetSectionStartOffset(int index)
	{
		return BlockToOffset(GetSectionEntry(index).StartBlock);
	}

	public long GetSectionEndOffset(int index)
	{
		return BlockToOffset(GetSectionEntry(index).EndBlock);
	}

	public long GetSectionSize(int index)
	{
		ref NcaSectionEntryStruct sectionEntry = ref GetSectionEntry(index);
		return BlockToOffset(sectionEntry.EndBlock - sectionEntry.StartBlock);
	}

	public bool IsSectionEnabled(int index)
	{
		ref NcaSectionEntryStruct sectionEntry = ref GetSectionEntry(index);
		int startBlock = sectionEntry.StartBlock;
		int num = sectionEntry.EndBlock - startBlock;
		if (startBlock == 0)
		{
			return num != 0;
		}
		return true;
	}

	public global::System.Span<byte> GetFsHeaderHash(int index)
	{
		ValidateSectionIndex(index);
		int num = 640 + 32 * index;
		return _header.Span.Slice(num, 32);
	}

	public global::System.Span<byte> GetEncryptedKey(int index)
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		if (index < 0 || index >= 4)
		{
			throw new ArgumentOutOfRangeException($"Key index must be between 0 and 3. Actual: {index}");
		}
		int num = 768 + 16 * index;
		return _header.Span.Slice(num, 16);
	}

	public NcaFsHeader GetFsHeader(int index)
	{
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		global::System.Span<byte> fsHeaderHash = GetFsHeaderHash(index);
		int num = 1024 + 512 * index;
		global::System.Memory<byte> headerData = _header.Slice(num, 512);
		global::System.Span<byte> span = stackalloc byte[32];
		Sha256.GenerateSha256Hash(global::System.Span<byte>.op_Implicit(headerData.Span), span);
		if (!Utilities.SpansEqual<byte>(fsHeaderHash, span))
		{
			throw new InvalidDataException("FS header hash is invalid.");
		}
		return new NcaFsHeader(headerData);
	}

	private static void ValidateSectionIndex(int index)
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		if (index < 0 || index >= 4)
		{
			throw new ArgumentOutOfRangeException($"NCA section index must be between 0 and 3. Actual: {index}");
		}
	}

	private static long BlockToOffset(int blockIndex)
	{
		return (long)blockIndex * 512L;
	}

	private static ValueTuple<byte[], bool> DecryptHeader(KeySet keySet, IStorage storage)
	{
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d0: Unknown result type (might be due to invalid IL or missing references)
		byte[] array = new byte[3072];
		storage.Read(0L, global::System.Span<byte>.op_Implicit(array)).ThrowIfFailure();
		if (CheckIfDecrypted(global::System.ReadOnlySpan<byte>.op_Implicit(array)))
		{
			int num = array[515] - 48;
			if (num != 0 && num != 2 && num != 3)
			{
				throw new NotSupportedException($"NCA version {num} is not supported.");
			}
			return new ValueTuple<byte[], bool>(array, false);
		}
		byte[] key = keySet.HeaderKey.SubKeys[0].DataRo.ToArray();
		byte[] key2 = keySet.HeaderKey.SubKeys[1].DataRo.ToArray();
		Aes128XtsTransform aes128XtsTransform = new Aes128XtsTransform(key, key2, decrypting: true);
		aes128XtsTransform.TransformBlock(array, 0, 512, 0uL);
		aes128XtsTransform.TransformBlock(array, 512, 512, 1uL);
		if (array[512] != 78 || array[513] != 67 || array[514] != 65)
		{
			throw new InvalidDataException("Unable to decrypt NCA header. The file is not an NCA file or the header key is incorrect.");
		}
		int num2 = array[515] - 48;
		switch (num2)
		{
		case 3:
		{
			for (int j = 2; j < 6; j++)
			{
				aes128XtsTransform.TransformBlock(array, j * 512, 512, (ulong)j);
			}
			break;
		}
		case 2:
		{
			for (int i = 1024; i < 3072; i += 512)
			{
				aes128XtsTransform.TransformBlock(array, i, 512, 0uL);
			}
			break;
		}
		default:
			throw new NotSupportedException($"NCA version {num2} is not supported.");
		case 0:
			break;
		}
		return new ValueTuple<byte[], bool>(array, true);
	}

	private unsafe static bool CheckIfDecrypted(global::System.ReadOnlySpan<byte> header)
	{
		if (*(byte*)header[512] != 78 || *(byte*)header[513] != 67 || *(byte*)header[514] != 65)
		{
			return false;
		}
		if (!StringUtils.IsDigit(*(byte*)header[515]))
		{
			return false;
		}
		if (*(byte*)header[516] > 1)
		{
			return false;
		}
		if (*(byte*)header[517] > 5)
		{
			return false;
		}
		return true;
	}

	private unsafe static NcaVersion DetectNcaVersion(global::System.ReadOnlySpan<byte> header)
	{
		switch (*(byte*)header[515] - 48)
		{
		case 3:
			return NcaVersion.Nca3;
		case 2:
			return NcaVersion.Nca2;
		default:
			return NcaVersion.Unknown;
		case 0:
		{
			global::System.ReadOnlySpan<byte> readOnlySpan = header.Slice(768, 256);
			Buffer16 value = default(Buffer16);
			if (!MemoryExtensions.SequenceEqual<byte>(readOnlySpan.Slice(128, 16), (global::System.ReadOnlySpan<byte>)value))
			{
				return NcaVersion.Nca0RsaOaep;
			}
			Buffer32 value2 = default(Buffer32);
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<Buffer32>(ref value2);
			Sha256.GenerateSha256Hash(readOnlySpan.Slice(0, 32), value2);
			if (MemoryExtensions.SequenceEqual<byte>(Nca0FixedBodyKeySha256Hash, (global::System.ReadOnlySpan<byte>)value2))
			{
				return NcaVersion.Nca0FixedKey;
			}
			return NcaVersion.Nca0;
		}
		}
	}

	public Validity VerifySignature1(byte[] modulus)
	{
		return CryptoOld.Rsa2048PssVerify(_header.Span.Slice(512, 512).ToArray(), Signature1.ToArray(), modulus);
	}

	public Validity VerifySignature2(byte[] modulus)
	{
		return CryptoOld.Rsa2048PssVerify(_header.Span.Slice(512, 512).ToArray(), Signature2.ToArray(), modulus);
	}

	public bool IsNca0()
	{
		return FormatVersion >= NcaVersion.Nca0;
	}
}
