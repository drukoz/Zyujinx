using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Common.Keys;
using LibHac.Crypto;
using LibHac.Fs;
using LibHac.Tools.FsSystem;
using LibHac.Util;

namespace LibHac.Boot;

public class Package1
{
	private delegate int Decryptor(global::System.ReadOnlySpan<byte> input, global::System.Span<byte> output, global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> iv, bool preferDotNetCrypto = false);

	private const int LegacyStage1Size = 16384;

	private const int ModernStage1Size = 28672;

	private const int MarikoWarmBootPlainTextSectionSize = 816;

	private SharedRef<IStorage> _baseStorage;

	private SubStorage _pk11Storage;

	private SubStorage _bodyStorage;

	private Package1MarikoOemHeader _marikoOemHeader;

	private Package1MetaData _metaData;

	private Package1Stage1Footer _stage1Footer;

	private Package1Pk11Header _pk11Header;

	private Array16<byte> _pk11Mac;

	[field: CompilerGenerated]
	private KeySet KeySet
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public bool IsModern
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	[field: CompilerGenerated]
	public bool IsMariko
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	/// <summary>
	/// Returns <see langword="true" /> if the package1 can be decrypted.
	/// </summary>
	[field: CompilerGenerated]
	public bool IsDecrypted
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	[field: CompilerGenerated]
	public byte KeyRevision
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	[field: CompilerGenerated]
	public int Pk11Size
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	public ref readonly Package1MarikoOemHeader MarikoOemHeader => ref _marikoOemHeader;

	public ref readonly Package1MetaData MetaData => ref _metaData;

	public ref readonly Package1Stage1Footer Stage1Footer => ref _stage1Footer;

	public ref readonly Package1Pk11Header Pk11Header => ref _pk11Header;

	public ref readonly Array16<byte> Pk11Mac => ref _pk11Mac;

	private static global::System.ReadOnlySpan<byte> LegacyDateCutoff => (global::System.ReadOnlySpan<byte>)new byte[8] { 50, 48, 49, 56, 49, 49, 48, 55 };

	public Result Initialize(KeySet keySet, [In][RequiresLocation] ref SharedRef<IStorage> storage)
	{
		KeySet = keySet;
		_baseStorage.SetByCopy(ref storage);
		Result result = _baseStorage.Get.Read(0L, SpanHelpers.AsByteSpan(ref _marikoOemHeader));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		IsMariko = IsMarikoImpl();
		if (IsMariko)
		{
			result = InitMarikoBodyStorage();
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		else
		{
			result = _baseStorage.Get.GetSize(out var size);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_bodyStorage = new SubStorage(ref _baseStorage, 0L, size);
			result = _bodyStorage.Read(0L, SpanHelpers.AsByteSpan(ref _metaData));
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		result = ParseStage1();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = ReadPk11Header();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (!IsMariko && IsModern)
		{
			result = ReadModernEristaMac();
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		result = SetPk11Storage();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (IsDecrypted && !VerifyPk11Sizes())
		{
			return ResultLibHac.InvalidPackage1Pk11Size.Log();
		}
		return Result.Success;
	}

	/// <summary>
	/// Calculates the MAC for a modern Erista pk11.
	/// </summary>
	/// <param name="macBuffer">The buffer where the generated MAC will be placed. Must be at least 16 bytes long.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Common.ResultLibHac.UnsupportedCalculateMacForPackage1" />: The package1 type does not support calculating
	/// a MAC over its pk11.<br />
	/// <see cref="P:LibHac.Common.ResultLibHac.Package1MacKeyNotFound" />: The key used to calculate the MAC was not found
	/// in the <see cref="P:LibHac.Boot.Package1.KeySet" />.</returns>
	public Result CalculateModernEristaMac(global::System.Span<byte> macBuffer)
	{
		if (IsMariko || !IsModern)
		{
			return ResultLibHac.UnsupportedCalculateMacForPackage1.Log();
		}
		LibHac.Crypto.AesKey value = KeySet.Package1MacKeys[(int)KeyRevision];
		if (value.IsZeros())
		{
			return ResultLibHac.Package1MacKeyNotFound.Log();
		}
		byte[] array = new byte[Pk11Size + 32];
		Result result = _bodyStorage.Read(28640L, global::System.Span<byte>.op_Implicit(array));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		Aes.CalculateCmac(macBuffer, global::System.ReadOnlySpan<byte>.op_Implicit(array), value);
		return Result.Success;
	}

	/// <summary>
	/// Read the encrypted section of a Mariko Package1 and try to decrypt it.
	/// </summary>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Common.ResultLibHac.InvalidPackage1MarikoBodySize" />: The package1 is
	/// too small or the size in the OEM header is incorrect.</returns>
	private Result InitMarikoBodyStorage()
	{
		if (MarikoOemHeader.Size < global::System.Runtime.CompilerServices.Unsafe.SizeOf<Package1MetaData>())
		{
			return ResultLibHac.InvalidPackage1MarikoBodySize.Log();
		}
		Result size2 = _baseStorage.Get.GetSize(out var size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		long num = size - global::System.Runtime.CompilerServices.Unsafe.SizeOf<Package1MarikoOemHeader>();
		if (num < MarikoOemHeader.Size)
		{
			return ResultLibHac.InvalidPackage1MarikoBodySize.Log();
		}
		SubStorage subStorage = new SubStorage(ref _baseStorage, global::System.Runtime.CompilerServices.Unsafe.SizeOf<Package1MarikoOemHeader>(), num);
		global::System.Span<Package1MetaData> span = stackalloc Package1MetaData[2];
		global::System.Span<byte> span2 = SpanHelpers.AsByteSpan(ref span[0]);
		global::System.Span<byte> span3 = SpanHelpers.AsByteSpan(ref span[1]);
		size2 = subStorage.Read(0L, MemoryMarshal.Cast<Package1MetaData, byte>(span));
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		_metaData = span[0];
		_bodyStorage = subStorage;
		IsDecrypted = MemoryExtensions.SequenceEqual<byte>(span2, global::System.Span<byte>.op_Implicit(span3));
		if (IsDecrypted)
		{
			return Result.Success;
		}
		Aes.DecryptCbc128(global::System.Span<byte>.op_Implicit(span3), span3, KeySet.MarikoBek, _metaData.Iv);
		IsDecrypted = MemoryExtensions.SequenceEqual<byte>(span3, global::System.Span<byte>.op_Implicit(SpanHelpers.AsByteSpan(ref _metaData)));
		if (IsDecrypted)
		{
			CachedStorage baseStorage = new CachedStorage(new AesCbcStorage(subStorage, KeySet.MarikoBek, _metaData.Iv, leaveOpen: true), 16384, 1, leaveOpen: true);
			_bodyStorage = new SubStorage(baseStorage, 0L, num);
		}
		return Result.Success;
	}

	private Result ParseStage1()
	{
		IsModern = !IsLegacyImpl();
		int num = (IsModern ? 28672 : 16384);
		if (IsMariko && !IsDecrypted)
		{
			Pk11Size = MarikoOemHeader.Size - num;
			return Result.Success;
		}
		int num2 = num - global::System.Runtime.CompilerServices.Unsafe.SizeOf<Package1Stage1Footer>();
		Result result = _bodyStorage.Read(num2, SpanHelpers.AsByteSpan(ref _stage1Footer));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		Pk11Size = _stage1Footer.Pk11Size;
		return Result.Success;
	}

	private Result ReadPk11Header()
	{
		int num = (IsModern ? 28672 : 16384);
		return _bodyStorage.Read(num, SpanHelpers.AsByteSpan(ref _pk11Header));
	}

	private Result ReadModernEristaMac()
	{
		return _baseStorage.Get.Read(28672 + Pk11Size, _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _pk11Mac, 16));
	}

	private Result SetPk11Storage()
	{
		int num = (IsModern ? 28672 : 16384);
		Result result = _bodyStorage.Read(num, SpanHelpers.AsByteSpan(ref _pk11Header));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		IsDecrypted = _pk11Header.Magic == Package1Pk11Header.ExpectedMagic;
		if (IsDecrypted)
		{
			_pk11Storage = new SubStorage(_bodyStorage, num, Pk11Size);
			return Result.Success;
		}
		SubStorage subStorage = new SubStorage(_bodyStorage, num, Pk11Size);
		if (!IsMariko && TryFindEristaKeyRevision())
		{
			IsDecrypted = true;
			IStorage baseStorage = ((!IsModern) ? ((SectorStorage)new Aes128CtrStorage(subStorage, KeySet.Package1Keys[(int)KeyRevision].DataRo.ToArray(), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _stage1Footer.Iv, 16).ToArray(), leaveOpen: true)) : ((SectorStorage)new AesCbcStorage(subStorage, KeySet.Package1Keys[(int)KeyRevision], _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in _stage1Footer.Iv, 16), leaveOpen: true)));
			_pk11Storage = new SubStorage(new CachedStorage(baseStorage, 16384, 1, leaveOpen: true), 0L, Pk11Size);
			return Result.Success;
		}
		_pk11Storage = subStorage;
		return Result.Success;
	}

	private bool TryFindEristaKeyRevision()
	{
		Package1Pk11Header reference = default(Package1Pk11Header);
		int num = (IsModern ? 6 : 0);
		int num2 = (IsModern ? 32 : 6);
		Decryptor decryptor = (IsModern ? new Decryptor(Aes.DecryptCbc128) : new Decryptor(Aes.DecryptCtr128));
		for (int i = num; i < num2; i++)
		{
			decryptor(global::System.Span<byte>.op_Implicit(SpanHelpers.AsByteSpan(ref _pk11Header)), SpanHelpers.AsByteSpan(ref reference), KeySet.Package1Keys[i], _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in _stage1Footer.Iv, 16));
			if (reference.Magic == Package1Pk11Header.ExpectedMagic)
			{
				KeyRevision = (byte)i;
				_pk11Header = reference;
				return true;
			}
		}
		return false;
	}

	private bool VerifyPk11Sizes()
	{
		return Alignment.AlignUp<int>(global::System.Runtime.CompilerServices.Unsafe.SizeOf<Package1Pk11Header>() + GetSectionSize(Package1Section.WarmBoot) + GetSectionSize(Package1Section.Bootloader) + GetSectionSize(Package1Section.SecureMonitor), 16uL) == Pk11Size;
	}

	private bool IsLegacyImpl()
	{
		if (_metaData.Version >= 14)
		{
			U8Span value = _metaData.BuildDate;
			return StringUtils.Compare(value, LegacyDateCutoff) < 0;
		}
		return true;
	}

	private bool IsMarikoImpl()
	{
		if (_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in MarikoOemHeader.AesMac, 16).IsZeros())
		{
			return _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in MarikoOemHeader.Reserved, 16).IsZeros();
		}
		return false;
	}

	/// <summary>
	/// Opens an <see cref="T:LibHac.Fs.IStorage" /> of the entire package1, decrypting any encrypted data.
	/// </summary>
	/// <returns>If the package1 can be decrypted, an <see cref="T:LibHac.Fs.IStorage" />
	/// of the package1, <see langword="null" />.</returns>
	public IStorage OpenDecryptedPackage1Storage()
	{
		if (!IsDecrypted)
		{
			return null;
		}
		List<IStorage> val = new List<IStorage>();
		if (IsMariko)
		{
			int num = global::System.Runtime.CompilerServices.Unsafe.SizeOf<Package1MetaData>();
			val.Add((IStorage)new SubStorage(ref _baseStorage, 0L, global::System.Runtime.CompilerServices.Unsafe.SizeOf<Package1MarikoOemHeader>() + num));
			val.Add((IStorage)new SubStorage(_bodyStorage, num, _marikoOemHeader.Size - num));
		}
		else
		{
			int num2 = (IsModern ? 28672 : 16384);
			val.Add((IStorage)new SubStorage(ref _baseStorage, 0L, num2));
			val.Add((IStorage)_pk11Storage);
			if (IsModern)
			{
				val.Add((IStorage)new MemoryStorage(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _pk11Mac, 16).ToArray()));
			}
		}
		return new ConcatenationStorage((global::System.Collections.Generic.IList<IStorage>)val, leaveOpen: true);
	}

	/// <summary>
	/// Opens an <see cref="T:LibHac.Fs.IStorage" /> of the warmboot section.
	/// </summary>
	/// <returns>If the section can be decrypted, an <see cref="T:LibHac.Fs.IStorage" />of the
	/// warmboot section; otherwise, <see langword="null" />.</returns>
	public IStorage OpenWarmBootStorage()
	{
		return OpenSectionStorage(Package1Section.WarmBoot);
	}

	/// <summary>
	/// Opens an <see cref="T:LibHac.Fs.IStorage" /> of the bootloader section.
	/// </summary>
	/// <returns>If the section can be decrypted, an <see cref="T:LibHac.Fs.IStorage" />of the
	/// bootloader section; otherwise, <see langword="null" />.</returns>
	public IStorage OpenNxBootloaderStorage()
	{
		return OpenSectionStorage(Package1Section.Bootloader);
	}

	/// <summary>
	/// Opens an <see cref="T:LibHac.Fs.IStorage" /> of the secure monitor section.
	/// </summary>
	/// <returns>If the section can be decrypted, an <see cref="T:LibHac.Fs.IStorage" />of the
	/// secure monitor section; otherwise, <see langword="null" />.</returns>
	public IStorage OpenSecureMonitorStorage()
	{
		return OpenSectionStorage(Package1Section.SecureMonitor);
	}

	/// <summary>
	/// Opens an <see cref="T:LibHac.Fs.IStorage" /> for the specified <see cref="T:LibHac.Boot.Package1Section" />.
	/// </summary>
	/// <param name="sectionType">The section to open.</param>
	/// <returns>If the section can be decrypted, an <see cref="T:LibHac.Fs.IStorage" />of that
	/// section; otherwise, <see langword="null" />.</returns>
	public IStorage OpenSectionStorage(Package1Section sectionType)
	{
		if (!IsDecrypted)
		{
			return null;
		}
		int num = global::System.Runtime.CompilerServices.Unsafe.SizeOf<Package1Pk11Header>() + GetSectionOffset(sectionType);
		int sectionSize = GetSectionSize(sectionType);
		return new SubStorage(_pk11Storage, num, sectionSize);
	}

	public IStorage OpenDecryptedWarmBootStorage()
	{
		if (!IsDecrypted)
		{
			return null;
		}
		IStorage storage = OpenWarmBootStorage();
		if (!IsMariko)
		{
			return storage;
		}
		int num = GetSectionSize(Package1Section.WarmBoot) - 816;
		SubStorage subStorage = new SubStorage(storage, 0L, 816L);
		IStorage baseStorage = new AesCbcStorage(new SubStorage(storage, 816L, num), KeySet.MarikoBek, global::System.Span<byte>.op_Implicit(default(Buffer16).Bytes), leaveOpen: true);
		baseStorage = new CachedStorage(baseStorage, 512, 1, leaveOpen: true);
		List<IStorage> obj = new List<IStorage>();
		obj.Add((IStorage)subStorage);
		obj.Add(baseStorage);
		return new ConcatenationStorage((global::System.Collections.Generic.IList<IStorage>)obj, leaveOpen: true);
	}

	public int GetSectionSize(Package1Section sectionType)
	{
		if (!IsDecrypted)
		{
			return 0;
		}
		return sectionType switch
		{
			Package1Section.Bootloader => _pk11Header.BootloaderSize, 
			Package1Section.SecureMonitor => _pk11Header.SecureMonitorSize, 
			Package1Section.WarmBoot => _pk11Header.WarmBootSize, 
			_ => 0, 
		};
	}

	public int GetSectionOffset(Package1Section sectionType)
	{
		if (!IsDecrypted)
		{
			return 0;
		}
		return GetSectionIndex(sectionType) switch
		{
			0 => 0, 
			1 => GetSectionSize(GetSectionType(0)), 
			2 => GetSectionSize(GetSectionType(0)) + GetSectionSize(GetSectionType(1)), 
			_ => -1, 
		};
	}

	private int GetSectionIndex(Package1Section sectionType)
	{
		if (_metaData.Version >= 7)
		{
			return sectionType switch
			{
				Package1Section.Bootloader => 0, 
				Package1Section.SecureMonitor => 1, 
				Package1Section.WarmBoot => 2, 
				_ => -1, 
			};
		}
		if (_metaData.Version >= 2)
		{
			return sectionType switch
			{
				Package1Section.Bootloader => 1, 
				Package1Section.SecureMonitor => 2, 
				Package1Section.WarmBoot => 0, 
				_ => -1, 
			};
		}
		return sectionType switch
		{
			Package1Section.Bootloader => 1, 
			Package1Section.SecureMonitor => 0, 
			Package1Section.WarmBoot => 2, 
			_ => -1, 
		};
	}

	private Package1Section GetSectionType(int index)
	{
		if (GetSectionIndex(Package1Section.Bootloader) == index)
		{
			return Package1Section.Bootloader;
		}
		if (GetSectionIndex(Package1Section.SecureMonitor) == index)
		{
			return Package1Section.SecureMonitor;
		}
		if (GetSectionIndex(Package1Section.WarmBoot) == index)
		{
			return Package1Section.WarmBoot;
		}
		return (Package1Section)(-1);
	}
}
