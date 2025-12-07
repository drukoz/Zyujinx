using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Common.Keys;
using LibHac.Tools.Crypto;
using LibHac.Util;

namespace LibHac.Tools.Es;

public class Ticket
{
	internal static readonly byte[] LabelHash;

	[field: CompilerGenerated]
	public TicketSigType SignatureType
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte[] Signature
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public string Issuer
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte[] TitleKeyBlock
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte FormatVersion
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public TitleKeyType TitleKeyType
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public LicenseType LicenseType
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public ushort TicketVersion
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte CryptoType
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public PropertyFlags PropertyMask
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public ulong TicketId
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public ulong DeviceId
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte[] RightsId
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public uint AccountId
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public int SectTotalSize
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public int SectHeaderOffset
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public short SectNum
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public short SectEntrySize
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte[] File
	{
		[CompilerGenerated]
		get;
	}

	private static MemoryStream ReadTicketData(Stream stream)
	{
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Expected O, but got Unknown
		byte[] array = new byte[(int)Math.Min(1536L, stream.Length - stream.Position)];
		int num = stream.Read(global::System.Span<byte>.op_Implicit(array));
		return new MemoryStream(array, 0, num);
	}

	public Ticket()
	{
	}

	public Ticket(Stream stream)
		: this(new BinaryReader((Stream)(object)ReadTicketData(stream)))
	{
	}//IL_0007: Unknown result type (might be due to invalid IL or missing references)
	//IL_0011: Expected O, but got Unknown


	private Ticket(BinaryReader reader)
	{
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		long position = reader.BaseStream.Position;
		SignatureType = (TicketSigType)reader.ReadUInt32();
		switch (SignatureType)
		{
		case TicketSigType.Rsa4096Sha1:
		case TicketSigType.Rsa4096Sha256:
		{
			Signature = reader.ReadBytes(512);
			Stream baseStream3 = reader.BaseStream;
			baseStream3.Position += 60;
			break;
		}
		case TicketSigType.Rsa2048Sha1:
		case TicketSigType.Rsa2048Sha256:
		{
			Signature = reader.ReadBytes(256);
			Stream baseStream2 = reader.BaseStream;
			baseStream2.Position += 60;
			break;
		}
		case TicketSigType.EcdsaSha1:
		case TicketSigType.EcdsaSha256:
		{
			Signature = reader.ReadBytes(60);
			Stream baseStream = reader.BaseStream;
			baseStream.Position += 64;
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		}
		long position2 = reader.BaseStream.Position;
		Issuer = reader.ReadUtf8Z(64);
		reader.BaseStream.Position = position2 + 64;
		TitleKeyBlock = reader.ReadBytes(256);
		FormatVersion = reader.ReadByte();
		TitleKeyType = (TitleKeyType)reader.ReadByte();
		TicketVersion = reader.ReadUInt16();
		LicenseType = (LicenseType)reader.ReadByte();
		CryptoType = reader.ReadByte();
		PropertyMask = (PropertyFlags)reader.ReadUInt32();
		reader.BaseStream.Position = position2 + 336;
		TicketId = reader.ReadUInt64();
		DeviceId = reader.ReadUInt64();
		RightsId = reader.ReadBytes(16);
		AccountId = reader.ReadUInt32();
		SectTotalSize = reader.ReadInt32();
		SectHeaderOffset = reader.ReadInt32();
		SectNum = reader.ReadInt16();
		SectEntrySize = reader.ReadInt16();
		reader.BaseStream.Position = position;
		File = reader.ReadBytes(SectHeaderOffset);
	}

	public byte[] GetBytes()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Expected O, but got Unknown
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Expected O, but got Unknown
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		MemoryStream val = new MemoryStream();
		BinaryWriter val2 = new BinaryWriter((Stream)(object)val);
		int num;
		switch (SignatureType)
		{
		case TicketSigType.Rsa4096Sha1:
		case TicketSigType.Rsa4096Sha256:
			num = 512;
			break;
		case TicketSigType.Rsa2048Sha1:
		case TicketSigType.Rsa2048Sha256:
			num = 256;
			break;
		case TicketSigType.EcdsaSha1:
		case TicketSigType.EcdsaSha256:
			num = 60;
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
		long num2 = Alignment.AlignUp<int>(4 + num, 64uL);
		val2.Write((int)SignatureType);
		byte[] signature = Signature;
		if (signature != null && signature.Length == num)
		{
			val2.Write(Signature);
		}
		((Stream)val).Position = num2;
		if (Issuer != null)
		{
			val2.WriteUtf8(Issuer);
		}
		((Stream)val).Position = num2 + 64;
		byte[] titleKeyBlock = TitleKeyBlock;
		if (titleKeyBlock != null && titleKeyBlock.Length <= 256)
		{
			val2.Write(TitleKeyBlock);
		}
		((Stream)val).Position = num2 + 320;
		val2.Write(FormatVersion);
		val2.Write((byte)TitleKeyType);
		val2.Write(TicketVersion);
		val2.Write((byte)LicenseType);
		val2.Write(CryptoType);
		val2.Write((uint)PropertyMask);
		((Stream)val).Position = num2 + 336;
		val2.Write(TicketId);
		val2.Write(DeviceId);
		byte[] rightsId = RightsId;
		if (rightsId != null && rightsId.Length <= 16)
		{
			val2.Write(RightsId);
		}
		val2.Write(AccountId);
		val2.Write(SectTotalSize);
		val2.Write(SectHeaderOffset);
		val2.Write(SectNum);
		val2.Write(SectEntrySize);
		return val.ToArray();
	}

	public byte[] GetTitleKey(KeySet keySet)
	{
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		if (TitleKeyType == TitleKeyType.Common)
		{
			byte[] array = new byte[16];
			global::System.Array.Copy((global::System.Array)TitleKeyBlock, (global::System.Array)array, array.Length);
			return array;
		}
		if (_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<byte>, byte>(ref keySet.ETicketRsaKey.PublicExponent, 4).IsZeros())
		{
			return null;
		}
		try
		{
			return CryptoOld.DecryptRsaOaep(TitleKeyBlock, keySet.ETicketRsaKeyParams);
		}
		catch (CryptographicException)
		{
			return null;
		}
	}

	static Ticket()
	{
		byte[] array = new byte[32];
		RuntimeHelpers.InitializeArray((global::System.Array)array, (RuntimeFieldHandle)/*OpCode not supported: LdMemberToken*/);
		LabelHash = array;
	}
}
