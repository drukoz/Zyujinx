using System;
using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Common.Keys;
using LibHac.Tools.Crypto;

namespace LibHac.Tools.Npdm;

public class Acid
{
	public string Magic;

	[field: CompilerGenerated]
	public byte[] Rsa2048Signature
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public byte[] Rsa2048Modulus
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int Size
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int Flags
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long TitleIdRangeMin
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long TitleIdRangeMax
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public FsAccessControl FsAccess
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public ServiceAccessControl ServiceAccess
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public KernelAccessControl KernelAccess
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

	public Acid(Stream stream, int offset)
		: this(stream, offset, null)
	{
	}

	public Acid(Stream stream, int offset, KeySet keySet)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Expected O, but got Unknown
		stream.Seek((long)offset, (SeekOrigin)0);
		BinaryReader val = new BinaryReader(stream);
		Rsa2048Signature = val.ReadBytes(256);
		Rsa2048Modulus = val.ReadBytes(256);
		Magic = val.ReadAscii(4);
		if (Magic != "ACID")
		{
			throw new global::System.Exception("ACID Stream doesn't contain ACID section!");
		}
		Size = val.ReadInt32();
		if (keySet != null)
		{
			val.BaseStream.Position = offset + 256;
			byte[] data = val.ReadBytes(Size);
			SignatureValidity = CryptoOld.Rsa2048PssVerify(data, Rsa2048Signature, keySet.AcidSigningKeyParams[0].Modulus);
		}
		val.BaseStream.Position = offset + 520;
		val.ReadInt32();
		Flags = val.ReadInt32();
		TitleIdRangeMin = val.ReadInt64();
		TitleIdRangeMax = val.ReadInt64();
		int num = val.ReadInt32();
		val.ReadInt32();
		int num2 = val.ReadInt32();
		int size = val.ReadInt32();
		int num3 = val.ReadInt32();
		int size2 = val.ReadInt32();
		FsAccess = new FsAccessControl(stream, offset + num);
		ServiceAccess = new ServiceAccessControl(stream, offset + num2, size);
		KernelAccess = new KernelAccessControl(stream, offset + num3, size2);
	}
}
