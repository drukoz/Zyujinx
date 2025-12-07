using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Common.Keys;
using LibHac.Crypto;
using LibHac.Fs;
using LibHac.Gc.Impl;
using LibHac.Tools.Crypto;
using LibHac.Tools.FsSystem;
using LibHac.Util;

namespace LibHac.Tools.Fs;

public class XciHeader
{
	private const int SignatureSize = 256;

	private const string HeaderMagic = "HEAD";

	private const uint HeaderMagicValue = 1145128264u;

	private const int EncryptedHeaderSize = 112;

	private const int GcTitleKeyKekIndexMax = 16;

	private static readonly byte[] XciHeaderPubk;

	[field: CompilerGenerated]
	public byte[] Signature
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public string Magic
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public int RomAreaStartPage
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public int BackupAreaStartPage
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte KekIndex
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte TitleKeyDecIndex
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public GameCardSizeInternal GameCardSize
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte CardHeaderVersion
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public GameCardAttribute Flags
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public ulong PackageId
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long ValidDataEndPage
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte[] AesCbcIv
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long RootPartitionOffset
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long RootPartitionHeaderSize
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte[] RootPartitionHeaderHash
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte[] InitialDataHash
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public int SelSec
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public int SelT1Key
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public int SelKey
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public int LimAreaPage
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public bool IsHeaderDecrypted
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public ulong FwVersion
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public CardClockRate AccCtrl1
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public int Wait1TimeRead
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public int Wait2TimeRead
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public int Wait1TimeWrite
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public int Wait2TimeWrite
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public int FwMode
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public int UppVersion
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte CompatibilityType
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte[] UppHash
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public ulong UppId
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte[] ImageHash
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public Validity SignatureValidity
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public Validity PartitionFsHeaderValidity
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public Validity InitialDataValidity
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public bool HasInitialData
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte[] InitialDataPackageId
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte[] InitialDataAuthData
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte[] InitialDataAuthMac
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte[] InitialDataAuthNonce
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte[] InitialData
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte[] DecryptedTitleKey
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	public XciHeader(KeySet keySet, Stream stream)
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Expected O, but got Unknown
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Expected O, but got Unknown
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b0: Expected O, but got Unknown
		//IL_02ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b2: Expected O, but got Unknown
		DetermineXciSubStorages(out var keyAreaStorage, out var bodyStorage, stream.AsStorage()).ThrowIfFailure();
		if (keyAreaStorage != null)
		{
			BinaryReader val = new BinaryReader(keyAreaStorage.AsStream(), Encoding.Default, true);
			try
			{
				HasInitialData = true;
				InitialDataPackageId = val.ReadBytes(8);
				Stream baseStream = val.BaseStream;
				baseStream.Position += 8;
				InitialDataAuthData = val.ReadBytes(16);
				InitialDataAuthMac = val.ReadBytes(16);
				InitialDataAuthNonce = val.ReadBytes(12);
				val.BaseStream.Position = 0L;
				InitialData = val.ReadBytes(global::System.Runtime.CompilerServices.Unsafe.SizeOf<CardInitialData>());
			}
			finally
			{
				((global::System.IDisposable)val)?.Dispose();
			}
		}
		BinaryReader val2 = new BinaryReader(bodyStorage.AsStream(), Encoding.Default, true);
		try
		{
			Signature = val2.ReadBytes(256);
			Magic = val2.ReadAscii(4);
			if (Magic != "HEAD")
			{
				throw new InvalidDataException("Invalid XCI file: Header magic invalid.");
			}
			val2.BaseStream.Position = 256L;
			byte[] array = val2.ReadBytes(256);
			val2.BaseStream.Position = 260L;
			SignatureValidity = CryptoOld.Rsa2048Pkcs1Verify(array, Signature, XciHeaderPubk);
			RomAreaStartPage = val2.ReadInt32();
			BackupAreaStartPage = val2.ReadInt32();
			byte b = val2.ReadByte();
			KekIndex = (byte)(b >> 4);
			TitleKeyDecIndex = (byte)(b & 7u);
			GameCardSize = (GameCardSizeInternal)val2.ReadByte();
			CardHeaderVersion = val2.ReadByte();
			Flags = (GameCardAttribute)val2.ReadByte();
			PackageId = val2.ReadUInt64();
			ValidDataEndPage = val2.ReadInt64();
			AesCbcIv = val2.ReadBytes(16);
			global::System.Array.Reverse<byte>(AesCbcIv);
			RootPartitionOffset = val2.ReadInt64();
			RootPartitionHeaderSize = val2.ReadInt64();
			RootPartitionHeaderHash = val2.ReadBytes(32);
			InitialDataHash = val2.ReadBytes(32);
			SelSec = val2.ReadInt32();
			SelT1Key = val2.ReadInt32();
			SelKey = val2.ReadInt32();
			LimAreaPage = val2.ReadInt32();
			if (keySet != null && !keySet.XciHeaderKey.IsZeros())
			{
				IsHeaderDecrypted = true;
				byte[] array2 = val2.ReadBytes(112);
				byte[] array3 = new byte[112];
				Aes.DecryptCbc128(global::System.ReadOnlySpan<byte>.op_Implicit(array2), global::System.Span<byte>.op_Implicit(array3), keySet.XciHeaderKey, global::System.ReadOnlySpan<byte>.op_Implicit(AesCbcIv));
				BinaryReader val3 = new BinaryReader((Stream)new MemoryStream(array3));
				try
				{
					FwVersion = val3.ReadUInt64();
					AccCtrl1 = (CardClockRate)val3.ReadInt32();
					Wait1TimeRead = val3.ReadInt32();
					Wait2TimeRead = val3.ReadInt32();
					Wait1TimeWrite = val3.ReadInt32();
					Wait2TimeWrite = val3.ReadInt32();
					FwMode = val3.ReadInt32();
					UppVersion = val3.ReadInt32();
					CompatibilityType = val3.ReadByte();
					Stream baseStream2 = val3.BaseStream;
					baseStream2.Position += 3;
					UppHash = val3.ReadBytes(8);
					UppId = val3.ReadUInt64();
				}
				finally
				{
					((global::System.IDisposable)val3)?.Dispose();
				}
			}
			ImageHash = new byte[32];
			Sha256.GenerateSha256Hash(global::System.ReadOnlySpan<byte>.op_Implicit(array), global::System.Span<byte>.op_Implicit(ImageHash));
			val2.BaseStream.Position = RootPartitionOffset;
			byte[] array4 = val2.ReadBytes((int)RootPartitionHeaderSize);
			global::System.Span<byte> span = stackalloc byte[32];
			Optional<byte> obj;
			if (CompatibilityType != 0)
			{
				byte value = CompatibilityType;
				obj = value;
			}
			else
			{
				obj = default(Optional<byte>);
			}
			Optional<byte> optional = obj;
			Sha256Generator sha256Generator = new Sha256Generator();
			sha256Generator.Initialize();
			sha256Generator.Update(global::System.ReadOnlySpan<byte>.op_Implicit(array4));
			if (optional.HasValue)
			{
				sha256Generator.Update(SpanHelpers.AsReadOnlyByteSpan<byte>(ref optional.ValueRo));
			}
			sha256Generator.GetHash(span);
			PartitionFsHeaderValidity = ((!Utilities.SpansEqual<byte>(global::System.Span<byte>.op_Implicit(RootPartitionHeaderHash), span)) ? Validity.Invalid : Validity.Valid);
			if (HasInitialData)
			{
				global::System.Span<byte> span2 = stackalloc byte[32];
				Sha256.GenerateSha256Hash(global::System.ReadOnlySpan<byte>.op_Implicit(InitialData), span2);
				InitialDataValidity = ((!Utilities.SpansEqual<byte>(global::System.Span<byte>.op_Implicit(InitialDataHash), span2)) ? Validity.Invalid : Validity.Valid);
			}
			global::System.Span<byte> dest = stackalloc byte[16];
			if (DecryptCardInitialData(dest, global::System.ReadOnlySpan<byte>.op_Implicit(InitialData), KekIndex, keySet).IsSuccess())
			{
				DecryptedTitleKey = dest.ToArray();
			}
		}
		finally
		{
			((global::System.IDisposable)val2)?.Dispose();
		}
	}

	private unsafe Result DecryptCardInitialData(global::System.Span<byte> dest, global::System.ReadOnlySpan<byte> initialData, int kekIndex, KeySet keySet)
	{
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Expected O, but got Unknown
		if (initialData.Length != global::System.Runtime.CompilerServices.Unsafe.SizeOf<CardInitialData>())
		{
			return ResultFs.GameCardPreconditionViolation.Log();
		}
		if (kekIndex >= 16)
		{
			return ResultFs.GameCardPreconditionViolation.Log();
		}
		if (keySet.GcTitleKeyKeks[kekIndex].IsZeros())
		{
			return ResultFs.GameCardPreconditionViolation.Log();
		}
		global::System.Span<byte> span = stackalloc byte[16];
		Aes.DecryptEcb128(initialData.Slice(0, 16), span, keySet.GcTitleKeyKeks[kekIndex]);
		ref readonly CardInitialData reference = ref SpanHelpers.AsReadOnlyStruct<CardInitialData>(initialData);
		if (dest.Length != _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in reference.Payload.AuthData, 16).Length)
		{
			return ResultFs.GameCardPreconditionViolation.Log();
		}
		bool flag = false;
		for (int i = 0; i < reference.Padding.Length; i++)
		{
			flag |= *(byte*)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array452<byte>, byte>(in reference.Padding, 452)[i] != 0;
		}
		if (flag)
		{
			return ResultFs.GameCardInitialNotFilledWithZero.Log();
		}
		AesCcm val = new AesCcm(global::System.Span<byte>.op_Implicit(span));
		try
		{
			val.Decrypt(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array12<byte>, byte>(in reference.Payload.AuthNonce, 12), _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in reference.Payload.AuthData, 16), _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in reference.Payload.AuthMac, 16), dest, default(global::System.ReadOnlySpan<byte>));
		}
		catch (CryptographicException)
		{
			return ResultFs.GameCardKekIndexMismatch.Log();
		}
		finally
		{
			((global::System.IDisposable)val)?.Dispose();
		}
		return Result.Success;
	}

	private Result DetermineXciSubStorages(out IStorage keyAreaStorage, out IStorage bodyStorage, IStorage baseStorage)
	{
		UnsafeHelpers.SkipParamInit<IStorage, IStorage>(out keyAreaStorage, out bodyStorage);
		Result size2 = baseStorage.GetSize(out var size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		if (size >= 4356)
		{
			uint reference = 0u;
			size2 = baseStorage.Read(4352L, SpanHelpers.AsByteSpan<uint>(ref reference));
			if (size2.IsFailure())
			{
				return size2.Miss();
			}
			if (reference == 1145128264)
			{
				keyAreaStorage = new SubStorage(baseStorage, 0L, 4096L);
				bodyStorage = new SubStorage(baseStorage, 4096L, size - 4096);
				return Result.Success;
			}
		}
		keyAreaStorage = null;
		bodyStorage = baseStorage;
		return Result.Success;
	}

	static XciHeader()
	{
		byte[] array = new byte[256];
		RuntimeHelpers.InitializeArray((global::System.Array)array, (RuntimeFieldHandle)/*OpCode not supported: LdMemberToken*/);
		XciHeaderPubk = array;
	}
}
