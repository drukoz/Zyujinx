using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Common.Keys;
using LibHac.Crypto;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSystem;
using LibHac.Ncm;
using LibHac.Tools.Crypto;
using LibHac.Tools.FsSystem.RomFs;

namespace LibHac.Tools.FsSystem.NcaUtils;

public class Nca
{
	private static readonly string[] KakNames = new string[3] { "application", "ocean", "system" };

	[field: CompilerGenerated]
	private KeySet KeySet
	{
		[CompilerGenerated]
		get;
	}

	private bool IsEncrypted => Header.IsEncrypted;

	[field: CompilerGenerated]
	private byte[] Nca0KeyArea
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private IStorage Nca0TransformedBody
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public IStorage BaseStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public NcaHeader Header
	{
		[CompilerGenerated]
		get;
	}

	public ulong ProgramId => Header.TitleId;

	public ulong ProgramIdBase => Header.TitleId & 0xFFFFFFFFFFFFE000uL;

	public int ProgramIndex => (int)(Header.TitleId & 0xF);

	public bool IsControl => Header.ContentType == NcaContentType.Control;

	public bool IsProgram => Header.ContentType == NcaContentType.Program;

	public bool IsMain
	{
		get
		{
			if (IsProgram)
			{
				return !IsPatch;
			}
			return false;
		}
	}

	public bool IsPatch
	{
		get
		{
			int sectionIndexFromType = GetSectionIndexFromType(NcaSectionType.Data, NcaContentType.Program);
			if (IsProgram && SectionExists(NcaSectionType.Data))
			{
				return Header.GetFsHeader(sectionIndexFromType).IsPatchSection();
			}
			return false;
		}
	}

	public Nca(KeySet keySet, IStorage storage)
	{
		KeySet = keySet;
		BaseStorage = storage;
		Header = new NcaHeader(keySet, storage);
	}

	public byte[] GetDecryptedKey(int index)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		if (index < 0 || index > 3)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		if (Header.FormatVersion == NcaVersion.Nca0FixedKey || Header.FormatVersion == NcaVersion.Nca0RsaOaep)
		{
			return MemoryExtensions.AsSpan<byte>(GetDecryptedKeyAreaNca0(), 16 * index, 16).ToArray();
		}
		int masterKeyRevision = Utilities.GetMasterKeyRevision(Header.KeyGeneration);
		byte[] array = _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array3<LibHac.Crypto.AesKey>, LibHac.Crypto.AesKey>(ref KeySet.KeyAreaKeys[masterKeyRevision], 3)[(int)Header.KeyAreaKeyIndex].DataRo.ToArray();
		if (array.IsZeros())
		{
			string name = $"key_area_key_{KakNames[Header.KeyAreaKeyIndex]}_{masterKeyRevision:x2}";
			throw new MissingKeyException("Unable to decrypt NCA section.", name, LibHac.Common.Keys.KeyType.Common);
		}
		byte[] array2 = Header.GetEncryptedKey(index).ToArray();
		byte[] array3 = new byte[16];
		Aes.DecryptEcb128(global::System.ReadOnlySpan<byte>.op_Implicit(array2), global::System.Span<byte>.op_Implicit(array3), global::System.ReadOnlySpan<byte>.op_Implicit(array));
		return array3;
	}

	public byte[] GetEncryptedTitleKey()
	{
		RightsId rightsId = new RightsId(global::System.Span<byte>.op_Implicit(Header.RightsId));
		if (KeySet.ExternalKeySet.Get(rightsId, out var key).IsFailure())
		{
			throw new MissingKeyException("Missing NCA title key.", ((object)rightsId).ToString(), LibHac.Common.Keys.KeyType.Title);
		}
		return key.Value.ToArray();
	}

	public byte[] GetDecryptedTitleKey()
	{
		int masterKeyRevision = Utilities.GetMasterKeyRevision(Header.KeyGeneration);
		byte[] array = KeySet.TitleKeks[masterKeyRevision].DataRo.ToArray();
		RightsId rightsId = new RightsId(global::System.Span<byte>.op_Implicit(Header.RightsId));
		if (KeySet.ExternalKeySet.Get(rightsId, out var key).IsFailure())
		{
			throw new MissingKeyException("Missing NCA title key.", ((object)rightsId).ToString(), LibHac.Common.Keys.KeyType.Title);
		}
		if (array.IsZeros())
		{
			string name = $"titlekek_{masterKeyRevision:x2}";
			throw new MissingKeyException("Unable to decrypt title key.", name, LibHac.Common.Keys.KeyType.Common);
		}
		byte[] array2 = key.Value.ToArray();
		byte[] array3 = new byte[16];
		Aes.DecryptEcb128(global::System.ReadOnlySpan<byte>.op_Implicit(array2), global::System.Span<byte>.op_Implicit(array3), global::System.ReadOnlySpan<byte>.op_Implicit(array));
		return array3;
	}

	internal byte[] GetContentKey(NcaKeyType type)
	{
		if (!Header.HasRightsId)
		{
			return GetDecryptedKey((int)type);
		}
		return GetDecryptedTitleKey();
	}

	public bool CanOpenSection(NcaSectionType type)
	{
		if (!TryGetSectionIndexFromType(type, Header.ContentType, out var index))
		{
			return false;
		}
		return CanOpenSection(index);
	}

	public bool CanOpenSection(int index)
	{
		if (!SectionExists(index))
		{
			return false;
		}
		if (GetFsHeader(index).EncryptionType == NcaEncryptionType.None)
		{
			return true;
		}
		int masterKeyRevision = Utilities.GetMasterKeyRevision(Header.KeyGeneration);
		if (Header.HasRightsId)
		{
			if (KeySet.ExternalKeySet.Contains(new RightsId(global::System.Span<byte>.op_Implicit(Header.RightsId))))
			{
				return !KeySet.TitleKeks[masterKeyRevision].IsZeros();
			}
			return false;
		}
		return !_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array3<LibHac.Crypto.AesKey>, LibHac.Crypto.AesKey>(ref KeySet.KeyAreaKeys[masterKeyRevision], 3)[(int)Header.KeyAreaKeyIndex].IsZeros();
	}

	public bool SectionExists(NcaSectionType type)
	{
		if (!TryGetSectionIndexFromType(type, Header.ContentType, out var index))
		{
			return false;
		}
		return SectionExists(index);
	}

	public bool SectionExists(int index)
	{
		return Header.IsSectionEnabled(index);
	}

	public NcaFsHeader GetFsHeader(int index)
	{
		if (Header.IsNca0())
		{
			return GetNca0FsHeader(index);
		}
		return Header.GetFsHeader(index);
	}

	private IStorage OpenSectionStorage(int index)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_0319: Unknown result type (might be due to invalid IL or missing references)
		if (!SectionExists(index))
		{
			throw new ArgumentException(string.Format(Messages.NcaSectionMissing, (object)index), "index");
		}
		long sectionStartOffset = Header.GetSectionStartOffset(index);
		long sectionSize = Header.GetSectionSize(index);
		BaseStorage.GetSize(out var size).ThrowIfFailure();
		NcaFsHeader fsHeader = Header.GetFsHeader(index);
		if (fsHeader.ExistsSparseLayer())
		{
			ref NcaSparseInfo sparseInfo = ref fsHeader.GetSparseInfo();
			BucketTree.Header reference = default(BucketTree.Header);
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<BucketTree.Header>(ref reference);
			_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref sparseInfo.MetaHeader, 16).CopyTo(SpanHelpers.AsByteSpan(ref reference));
			reference.Verify().ThrowIfFailure();
			SparseStorage sparseStorage = new SparseStorage();
			if (reference.EntryCount == 0)
			{
				sparseStorage.Initialize(sectionSize);
			}
			else
			{
				long physicalSize = sparseInfo.GetPhysicalSize();
				if (!IsSubRange(sparseInfo.PhysicalOffset, physicalSize, size))
				{
					throw new InvalidDataException($"Section offset (0x{sectionStartOffset:x}) and length (0x{sectionSize:x}) fall outside the total NCA length (0x{size:x}).");
				}
				IStorage storage = BaseStorage.Slice(sparseInfo.PhysicalOffset, physicalSize);
				storage.GetSize(out var size2).ThrowIfFailure();
				long metaOffset = sparseInfo.MetaOffset;
				long metaSize = sparseInfo.MetaSize;
				if (metaOffset - sparseInfo.PhysicalOffset + metaSize > size2)
				{
					ResultFs.NcaBaseStorageOutOfRangeB.Value.ThrowIfFailure();
				}
				IStorage baseStorage = storage.Slice(metaOffset, metaSize);
				ulong value = sparseInfo.MakeAesCtrUpperIv(new NcaAesCtrUpperIv(fsHeader.Counter)).Value;
				IStorage baseStorage2 = OpenAesCtrStorage(baseStorage, index, sparseInfo.PhysicalOffset + metaOffset, value);
				long num = 0L;
				long num2 = IndirectStorage.QueryNodeStorageSize(reference.EntryCount);
				long offset = num + num2;
				long size3 = IndirectStorage.QueryEntryStorageSize(reference.EntryCount);
				ValueSubStorage nodeStorage = new ValueSubStorage(baseStorage2, num, num2);
				try
				{
					ValueSubStorage entryStorage = new ValueSubStorage(baseStorage2, offset, size3);
					try
					{
						sparseStorage.Initialize(new ArrayPoolMemoryResource(), ref nodeStorage, ref entryStorage, reference.EntryCount).ThrowIfFailure();
						ValueSubStorage storage2 = new ValueSubStorage(storage, 0L, sparseInfo.GetPhysicalSize());
						try
						{
							sparseStorage.SetDataStorage(ref storage2);
						}
						finally
						{
							((global::System.IDisposable)storage2).Dispose();
						}
					}
					finally
					{
						((global::System.IDisposable)entryStorage).Dispose();
					}
				}
				finally
				{
					((global::System.IDisposable)nodeStorage).Dispose();
				}
			}
			return sparseStorage;
		}
		if (!IsSubRange(sectionStartOffset, sectionSize, size))
		{
			throw new InvalidDataException($"Section offset (0x{sectionStartOffset:x}) and length (0x{sectionSize:x}) fall outside the total NCA length (0x{size:x}).");
		}
		return BaseStorage.Slice(sectionStartOffset, sectionSize);
	}

	private IStorage OpenDecryptedStorage(IStorage baseStorage, int index, bool decrypting)
	{
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		NcaFsHeader fsHeader = GetFsHeader(index);
		return fsHeader.EncryptionType switch
		{
			NcaEncryptionType.None => baseStorage, 
			NcaEncryptionType.AesXts => OpenAesXtsStorage(baseStorage, index, decrypting), 
			NcaEncryptionType.AesCtr => OpenAesCtrStorage(baseStorage, index, Header.GetSectionStartOffset(index), fsHeader.Counter), 
			NcaEncryptionType.AesCtrEx => OpenAesCtrExStorage(baseStorage, index, decrypting), 
			_ => throw new ArgumentOutOfRangeException(), 
		};
	}

	private IStorage OpenAesXtsStorage(IStorage baseStorage, int index, bool decrypting)
	{
		byte[] contentKey = GetContentKey(NcaKeyType.AesXts0);
		byte[] contentKey2 = GetContentKey(NcaKeyType.AesXts1);
		return new CachedStorage(new Aes128XtsStorage(baseStorage, global::System.Span<byte>.op_Implicit(contentKey), global::System.Span<byte>.op_Implicit(contentKey2), 512, leaveOpen: true, decrypting), 2, leaveOpen: true);
	}

	private IStorage OpenAesCtrStorage(IStorage baseStorage, int index, long offset, ulong upperCounter)
	{
		byte[] contentKey = GetContentKey(NcaKeyType.AesCtr);
		byte[] counterHi = Aes128CtrStorage.CreateCounter(upperCounter, Header.GetSectionStartOffset(index));
		return new CachedStorage(new Aes128CtrStorage(baseStorage, contentKey, offset, counterHi, leaveOpen: true), 16384, 4, leaveOpen: true);
	}

	private IStorage OpenAesCtrExStorage(IStorage baseStorage, int index, bool decrypting)
	{
		NcaFsHeader fsHeader = GetFsHeader(index);
		NcaFsPatchInfo patchInfo = fsHeader.GetPatchInfo();
		long sectionStartOffset = Header.GetSectionStartOffset(index);
		long sectionSize = Header.GetSectionSize(index);
		long relocationTreeOffset = patchInfo.RelocationTreeOffset;
		long length = sectionSize - relocationTreeOffset;
		long relocationTreeOffset2 = patchInfo.RelocationTreeOffset;
		byte[] contentKey = GetContentKey(NcaKeyType.AesCtr);
		byte[] counter = Aes128CtrStorage.CreateCounter(fsHeader.Counter, relocationTreeOffset + sectionStartOffset);
		byte[] counter2 = Aes128CtrStorage.CreateCounter(fsHeader.Counter, sectionStartOffset);
		IStorage storage;
		IStorage storage2;
		if (decrypting)
		{
			storage = new CachedStorage(new Aes128CtrStorage(baseStorage.Slice(relocationTreeOffset, length), contentKey, counter, leaveOpen: true), 4, leaveOpen: true);
			storage2 = storage;
		}
		else
		{
			storage = baseStorage.Slice(relocationTreeOffset, length);
			storage2 = new CachedStorage(new Aes128CtrStorage(baseStorage.Slice(relocationTreeOffset, length), contentKey, counter, leaveOpen: true), 4, leaveOpen: true);
		}
		CachedStorage baseStorage2 = new CachedStorage(new SubStorage(storage, patchInfo.EncryptionTreeOffset - relocationTreeOffset, sectionSize - patchInfo.EncryptionTreeOffset), IndirectStorage.NodeSize, 6, leaveOpen: true);
		BucketTree.Header reference = default(BucketTree.Header);
		patchInfo.EncryptionTreeHeader.CopyTo(SpanHelpers.AsByteSpan(ref reference));
		long num = AesCtrCounterExtendedStorage.QueryNodeStorageSize(reference.EntryCount);
		long size = AesCtrCounterExtendedStorage.QueryEntryStorageSize(reference.EntryCount);
		SubStorage nodeStorage = new SubStorage(baseStorage2, 0L, num);
		SubStorage entryStorage = new SubStorage(baseStorage2, num, size);
		IStorage storage3 = new Aes128CtrExStorage(baseStorage.Slice(0L, relocationTreeOffset2), nodeStorage, entryStorage, reference.EntryCount, contentKey, counter2, leaveOpen: true);
		return new ConcatenationStorage(new IStorage[2] { storage3, storage2 }, leaveOpen: true);
	}

	public IStorage OpenRawStorage(int index, bool openEncrypted)
	{
		if (Header.IsNca0())
		{
			return OpenNca0RawStorage(index, openEncrypted);
		}
		IStorage storage = OpenSectionStorage(index);
		if (IsEncrypted == openEncrypted)
		{
			return storage;
		}
		return OpenDecryptedStorage(storage, index, !openEncrypted);
	}

	public IStorage OpenRawStorage(int index)
	{
		return OpenRawStorage(index, openEncrypted: false);
	}

	public IStorage OpenRawStorageWithPatch(Nca patchNca, int index)
	{
		IStorage storage = patchNca.OpenRawStorage(index);
		IStorage storage2 = (SectionExists(index) ? OpenRawStorage(index) : new NullStorage());
		storage.GetSize(out var size).ThrowIfFailure();
		storage2.GetSize(out var size2).ThrowIfFailure();
		NcaFsPatchInfo patchInfo = patchNca.GetFsHeader(index).GetPatchInfo();
		if (patchInfo.RelocationTreeSize == 0L)
		{
			return storage;
		}
		BucketTree.Header reference = default(BucketTree.Header);
		patchInfo.RelocationTreeHeader.CopyTo(SpanHelpers.AsByteSpan(ref reference));
		long num = IndirectStorage.QueryNodeStorageSize(reference.EntryCount);
		long size3 = IndirectStorage.QueryEntryStorageSize(reference.EntryCount);
		CachedStorage baseStorage = new CachedStorage(new SubStorage(storage, patchInfo.RelocationTreeOffset, patchInfo.RelocationTreeSize), IndirectStorage.NodeSize, 4, leaveOpen: true);
		ValueSubStorage nodeStorage = new ValueSubStorage(baseStorage, 0L, num);
		try
		{
			ValueSubStorage entryStorage = new ValueSubStorage(baseStorage, num, size3);
			try
			{
				IndirectStorage indirectStorage = new IndirectStorage();
				indirectStorage.Initialize(new ArrayPoolMemoryResource(), ref nodeStorage, ref entryStorage, reference.EntryCount).ThrowIfFailure();
				indirectStorage.SetStorage(0, storage2, 0L, size2);
				indirectStorage.SetStorage(1, storage, 0L, size);
				return indirectStorage;
			}
			finally
			{
				((global::System.IDisposable)entryStorage).Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)nodeStorage).Dispose();
		}
	}

	public IStorage OpenStorage(int index, IntegrityCheckLevel integrityCheckLevel)
	{
		return OpenStorage(index, integrityCheckLevel, leaveCompressed: false);
	}

	public IStorage OpenStorage(int index, IntegrityCheckLevel integrityCheckLevel, bool leaveCompressed)
	{
		IStorage storage = OpenRawStorage(index);
		NcaFsHeader fsHeader = GetFsHeader(index);
		if (fsHeader.EncryptionType == NcaEncryptionType.AesCtrEx)
		{
			return storage.Slice(0L, fsHeader.GetPatchInfo().RelocationTreeOffset);
		}
		IStorage storage2 = CreateVerificationStorage(integrityCheckLevel, fsHeader, storage);
		if (!leaveCompressed && fsHeader.ExistsCompressionLayer())
		{
			storage2 = OpenCompressedStorage(fsHeader, storage2);
		}
		return storage2;
	}

	public IStorage OpenStorageWithPatch(Nca patchNca, int index, IntegrityCheckLevel integrityCheckLevel)
	{
		return OpenStorageWithPatch(patchNca, index, integrityCheckLevel, leaveCompressed: false);
	}

	public IStorage OpenStorageWithPatch(Nca patchNca, int index, IntegrityCheckLevel integrityCheckLevel, bool leaveCompressed)
	{
		IStorage rawStorage = OpenRawStorageWithPatch(patchNca, index);
		NcaFsHeader fsHeader = patchNca.GetFsHeader(index);
		IStorage storage = CreateVerificationStorage(integrityCheckLevel, fsHeader, rawStorage);
		if (!leaveCompressed && fsHeader.ExistsCompressionLayer())
		{
			storage = OpenCompressedStorage(fsHeader, storage);
		}
		return storage;
	}

	private static IStorage OpenCompressedStorage(NcaFsHeader header, IStorage baseStorage)
	{
		ref NcaCompressionInfo compressionInfo = ref header.GetCompressionInfo();
		BucketTree.Header reference = default(BucketTree.Header);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<BucketTree.Header>(ref reference);
		_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref compressionInfo.TableHeader, 16).CopyTo(SpanHelpers.AsByteSpan(ref reference));
		reference.Verify().ThrowIfFailure();
		long num = CompressedStorage.QueryNodeStorageSize(reference.EntryCount);
		long num2 = CompressedStorage.QueryEntryStorageSize(reference.EntryCount);
		long tableOffset = compressionInfo.TableOffset;
		long tableSize = compressionInfo.TableSize;
		if (num2 + num > tableSize)
		{
			throw new HorizonResultException(ResultFs.NcaInvalidCompressionInfo.Value);
		}
		ValueSubStorage dataStorage = new ValueSubStorage(baseStorage, 0L, tableOffset);
		try
		{
			ValueSubStorage nodeStorage = new ValueSubStorage(baseStorage, tableOffset, num);
			try
			{
				ValueSubStorage entryStorage = new ValueSubStorage(baseStorage, tableOffset + num, num2);
				try
				{
					CompressedStorage compressedStorage = new CompressedStorage();
					compressedStorage.Initialize(new ArrayPoolMemoryResource(), ref dataStorage, ref nodeStorage, ref entryStorage, reference.EntryCount).ThrowIfFailure();
					return new CachedStorage(compressedStorage, 16384, 32, leaveOpen: true);
				}
				finally
				{
					((global::System.IDisposable)entryStorage).Dispose();
				}
			}
			finally
			{
				((global::System.IDisposable)nodeStorage).Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)dataStorage).Dispose();
		}
	}

	private IStorage CreateVerificationStorage(IntegrityCheckLevel integrityCheckLevel, NcaFsHeader header, IStorage rawStorage)
	{
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		switch (header.HashType)
		{
		case NcaHashType.Sha256:
			return InitIvfcForPartitionFs(header.GetIntegrityInfoSha256(), rawStorage, integrityCheckLevel, leaveOpen: true);
		case NcaHashType.Ivfc:
			if (Header.IsNca0())
			{
				rawStorage = rawStorage.Slice(512L);
			}
			return InitIvfcForRomFs(header.GetIntegrityInfoIvfc(), rawStorage, integrityCheckLevel, leaveOpen: true);
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	public IFileSystem OpenFileSystem(int index, IntegrityCheckLevel integrityCheckLevel)
	{
		IStorage storage = OpenStorage(index, integrityCheckLevel);
		NcaFsHeader fsHeader = GetFsHeader(index);
		return OpenFileSystem(storage, fsHeader);
	}

	public IFileSystem OpenFileSystemWithPatch(Nca patchNca, int index, IntegrityCheckLevel integrityCheckLevel)
	{
		IStorage storage = OpenStorageWithPatch(patchNca, index, integrityCheckLevel);
		NcaFsHeader fsHeader = patchNca.GetFsHeader(index);
		return OpenFileSystem(storage, fsHeader);
	}

	private IFileSystem OpenFileSystem(IStorage storage, NcaFsHeader header)
	{
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		switch (header.FormatType)
		{
		case NcaFormatType.Pfs0:
		{
			PartitionFileSystem partitionFileSystem = new PartitionFileSystem();
			partitionFileSystem.Initialize(storage).ThrowIfFailure();
			return partitionFileSystem;
		}
		case NcaFormatType.Romfs:
			return new RomFsFileSystem(storage);
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	public IFileSystem OpenFileSystem(NcaSectionType type, IntegrityCheckLevel integrityCheckLevel)
	{
		return OpenFileSystem(GetSectionIndexFromType(type), integrityCheckLevel);
	}

	public IFileSystem OpenFileSystemWithPatch(Nca patchNca, NcaSectionType type, IntegrityCheckLevel integrityCheckLevel)
	{
		return OpenFileSystemWithPatch(patchNca, GetSectionIndexFromType(type), integrityCheckLevel);
	}

	public IStorage OpenRawStorage(NcaSectionType type)
	{
		return OpenRawStorage(GetSectionIndexFromType(type));
	}

	public IStorage OpenRawStorageWithPatch(Nca patchNca, NcaSectionType type)
	{
		return OpenRawStorageWithPatch(patchNca, GetSectionIndexFromType(type));
	}

	public IStorage OpenStorage(NcaSectionType type, IntegrityCheckLevel integrityCheckLevel)
	{
		return OpenStorage(GetSectionIndexFromType(type), integrityCheckLevel);
	}

	public IStorage OpenStorageWithPatch(Nca patchNca, NcaSectionType type, IntegrityCheckLevel integrityCheckLevel)
	{
		return OpenStorageWithPatch(patchNca, GetSectionIndexFromType(type), integrityCheckLevel);
	}

	public IStorage OpenEncryptedNca()
	{
		return OpenFullNca(openEncrypted: true);
	}

	public IStorage OpenDecryptedNca()
	{
		return OpenFullNca(openEncrypted: false);
	}

	public IStorage OpenFullNca(bool openEncrypted)
	{
		if (openEncrypted == IsEncrypted)
		{
			return BaseStorage;
		}
		ConcatenationStorageBuilder concatenationStorageBuilder = new ConcatenationStorageBuilder();
		concatenationStorageBuilder.Add(OpenHeaderStorage(openEncrypted), 0L);
		if (Header.IsNca0())
		{
			concatenationStorageBuilder.Add(OpenNca0BodyStorage(openEncrypted), 1024L);
			return concatenationStorageBuilder.Build();
		}
		for (int i = 0; i < 4; i++)
		{
			if (Header.IsSectionEnabled(i))
			{
				concatenationStorageBuilder.Add(OpenRawStorage(i, openEncrypted), Header.GetSectionStartOffset(i));
			}
		}
		return concatenationStorageBuilder.Build();
	}

	private int GetSectionIndexFromType(NcaSectionType type)
	{
		return GetSectionIndexFromType(type, Header.ContentType);
	}

	public static int GetSectionIndexFromType(NcaSectionType type, NcaContentType contentType)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		if (!TryGetSectionIndexFromType(type, contentType, out var index))
		{
			throw new ArgumentOutOfRangeException("type", "NCA does not contain this section type.");
		}
		return index;
	}

	public static bool TryGetSectionIndexFromType(NcaSectionType type, NcaContentType contentType, out int index)
	{
		switch (type)
		{
		case NcaSectionType.Code:
			if (contentType == NcaContentType.Program)
			{
				index = 0;
				return true;
			}
			break;
		case NcaSectionType.Data:
			if (contentType == NcaContentType.Program)
			{
				index = 1;
				return true;
			}
			index = 0;
			return true;
		case NcaSectionType.Logo:
			if (contentType == NcaContentType.Program)
			{
				index = 2;
				return true;
			}
			break;
		}
		index = 0;
		return false;
	}

	public static NcaSectionType GetSectionTypeFromIndex(int index, NcaContentType contentType)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		if (!TryGetSectionTypeFromIndex(index, contentType, out var type))
		{
			throw new ArgumentOutOfRangeException("index", "NCA type does not contain this index.");
		}
		return type;
	}

	public static bool TryGetSectionTypeFromIndex(int index, NcaContentType contentType, out NcaSectionType type)
	{
		switch (index)
		{
		case 0:
			if (contentType == NcaContentType.Program)
			{
				type = NcaSectionType.Code;
				return true;
			}
			type = NcaSectionType.Data;
			return true;
		case 1:
			if (contentType == NcaContentType.Program)
			{
				type = NcaSectionType.Data;
				return true;
			}
			break;
		case 2:
			if (contentType == NcaContentType.Program)
			{
				type = NcaSectionType.Logo;
				return true;
			}
			break;
		}
		UnsafeHelpers.SkipParamInit<NcaSectionType>(out type);
		return false;
	}

	private static HierarchicalIntegrityVerificationStorage InitIvfcForPartitionFs(NcaFsIntegrityInfoSha256 info, IStorage pfsStorage, IntegrityCheckLevel integrityCheckLevel, bool leaveOpen)
	{
		IStorage data = pfsStorage.Slice(info.GetLevelOffset(0), info.GetLevelSize(0), leaveOpen);
		IStorage data2 = pfsStorage.Slice(info.GetLevelOffset(1), info.GetLevelSize(1), leaveOpen);
		return new HierarchicalIntegrityVerificationStorage(new IntegrityVerificationInfo[3]
		{
			new IntegrityVerificationInfo
			{
				Data = new MemoryStorage(info.MasterHash.ToArray()),
				BlockSize = 0,
				Type = IntegrityStorageType.PartitionFs
			},
			new IntegrityVerificationInfo
			{
				Data = data,
				BlockSize = (int)info.GetLevelSize(0),
				Type = IntegrityStorageType.PartitionFs
			},
			new IntegrityVerificationInfo
			{
				Data = data2,
				BlockSize = info.BlockSize,
				Type = IntegrityStorageType.PartitionFs
			}
		}, integrityCheckLevel, leaveOpen);
	}

	private static HierarchicalIntegrityVerificationStorage InitIvfcForRomFs(NcaFsIntegrityInfoIvfc ivfc, IStorage dataStorage, IntegrityCheckLevel integrityCheckLevel, bool leaveOpen)
	{
		IntegrityVerificationInfo[] array = new IntegrityVerificationInfo[ivfc.LevelCount];
		array[0] = new IntegrityVerificationInfo
		{
			Data = new MemoryStorage(ivfc.MasterHash.ToArray()),
			BlockSize = 0
		};
		for (int i = 1; i < ivfc.LevelCount; i++)
		{
			array[i] = new IntegrityVerificationInfo
			{
				Data = dataStorage.Slice(ivfc.GetLevelOffset(i - 1), ivfc.GetLevelSize(i - 1)),
				BlockSize = 1 << ivfc.GetLevelBlockSize(i - 1),
				Type = IntegrityStorageType.RomFs
			};
		}
		return new HierarchicalIntegrityVerificationStorage(array, integrityCheckLevel, leaveOpen);
	}

	public IStorage OpenDecryptedHeaderStorage()
	{
		return OpenHeaderStorage(openEncrypted: false);
	}

	public IStorage OpenHeaderStorage(bool openEncrypted)
	{
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		long num = 9223372036854775807L;
		bool flag = false;
		for (int i = 0; i < 4; i++)
		{
			if (Header.IsSectionEnabled(i))
			{
				flag = true;
				num = Math.Min(num, Header.GetSectionStartOffset(i));
			}
		}
		long num2 = (flag ? num : 3072);
		IStorage storage = BaseStorage.Slice(0L, num2);
		if (openEncrypted == IsEncrypted)
		{
			return storage;
		}
		return Header.Version switch
		{
			3 => new CachedStorage(new Aes128XtsStorage(storage, KeySet.HeaderKey, 512, leaveOpen: true, !openEncrypted), 1, leaveOpen: true), 
			2 => OpenNca2Header(num2, !openEncrypted), 
			0 => new CachedStorage(new Aes128XtsStorage(BaseStorage.Slice(0L, 1024L), KeySet.HeaderKey, 512, leaveOpen: true, !openEncrypted), 1, leaveOpen: true), 
			_ => throw new NotSupportedException("Unsupported NCA version"), 
		};
	}

	private ConcatenationStorage OpenNca2Header(long size, bool decrypting)
	{
		int num = 1;
		List<IStorage> obj = new List<IStorage>(num);
		CollectionsMarshal.SetCount<IStorage>(obj, num);
		global::System.Span<IStorage> span = CollectionsMarshal.AsSpan<IStorage>(obj);
		int num2 = 0;
		span[num2] = new CachedStorage(new Aes128XtsStorage(BaseStorage.Slice(0L, 1024L), KeySet.HeaderKey, 512, leaveOpen: true, decrypting), 1, leaveOpen: true);
		num2++;
		List<IStorage> val = obj;
		for (int i = 1024; i < size; i += 512)
		{
			val.Add((IStorage)new CachedStorage(new Aes128XtsStorage(BaseStorage.Slice(i, 512L), KeySet.HeaderKey, 512, leaveOpen: true, decrypting), 1, leaveOpen: true));
		}
		return new ConcatenationStorage((global::System.Collections.Generic.IList<IStorage>)val, leaveOpen: true);
	}

	private byte[] GetDecryptedKeyAreaNca0()
	{
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		if (Nca0KeyArea != null)
		{
			return Nca0KeyArea;
		}
		if (Header.FormatVersion == NcaVersion.Nca0FixedKey)
		{
			Nca0KeyArea = Header.GetKeyArea().ToArray();
		}
		else
		{
			if (Header.FormatVersion != NcaVersion.Nca0RsaOaep)
			{
				throw new NotSupportedException();
			}
			global::System.Span<byte> keyArea = Header.GetKeyArea();
			byte[] array = new byte[256];
			if (!CryptoOld.DecryptRsaOaep(global::System.Span<byte>.op_Implicit(keyArea), global::System.Span<byte>.op_Implicit(array), KeySet.BetaNca0KeyAreaKeyParams, out var _))
			{
				throw new InvalidDataException("Unable to decrypt NCA0 key area.");
			}
			Nca0KeyArea = array;
		}
		return Nca0KeyArea;
	}

	private IStorage OpenNca0BodyStorage(bool openEncrypted)
	{
		if (openEncrypted == IsEncrypted)
		{
			return GetRawStorage();
		}
		if (Nca0TransformedBody != null)
		{
			return Nca0TransformedBody;
		}
		byte[] contentKey = GetContentKey(NcaKeyType.AesXts0);
		byte[] contentKey2 = GetContentKey(NcaKeyType.AesXts1);
		Nca0TransformedBody = new CachedStorage(new Aes128XtsStorage(GetRawStorage(), global::System.Span<byte>.op_Implicit(contentKey), global::System.Span<byte>.op_Implicit(contentKey2), 512, leaveOpen: true, !openEncrypted), 1, leaveOpen: true);
		return Nca0TransformedBody;
		[CompilerGenerated]
		IStorage GetRawStorage()
		{
			BaseStorage.GetSize(out var size).ThrowIfFailure();
			return BaseStorage.Slice(1024L, size - 1024);
		}
	}

	private SubStorage OpenNca0RawStorage(int index, bool openEncrypted)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		if (!SectionExists(index))
		{
			throw new ArgumentException(string.Format(Messages.NcaSectionMissing, (object)index), "index");
		}
		long num = Header.GetSectionStartOffset(index) - 1024;
		long sectionSize = Header.GetSectionSize(index);
		IStorage storage = OpenNca0BodyStorage(openEncrypted);
		storage.GetSize(out var size).ThrowIfFailure();
		if (!IsSubRange(num, sectionSize, size))
		{
			throw new InvalidDataException($"Section offset (0x{num + 1024:x}) and length (0x{sectionSize:x}) fall outside the total NCA length (0x{size + 1024:x}).");
		}
		return new SubStorage(storage, num, sectionSize);
	}

	public NcaFsHeader GetNca0FsHeader(int index)
	{
		IStorage storage = OpenNca0BodyStorage(openEncrypted: false);
		long offset = Header.GetSectionStartOffset(index) - 1024;
		byte[] array = new byte[512];
		storage.Read(offset, global::System.Span<byte>.op_Implicit(array)).ThrowIfFailure();
		return new NcaFsHeader(global::System.Memory<byte>.op_Implicit(array));
	}

	public Validity VerifyHeaderSignature()
	{
		return Header.VerifySignature1(KeySet.NcaHeaderSigningKeyParams[0].Modulus);
	}

	internal void GenerateAesCounter(int sectionIndex, LibHac.Ncm.ContentType type, int minorVersion)
	{
		NcaFsHeader fsHeader = GetFsHeader(sectionIndex);
		if (fsHeader.EncryptionType == NcaEncryptionType.AesCtr || fsHeader.EncryptionType == NcaEncryptionType.AesCtrEx)
		{
			int counterType = type switch
			{
				LibHac.Ncm.ContentType.Program => sectionIndex + 1, 
				LibHac.Ncm.ContentType.HtmlDocument => 4, 
				LibHac.Ncm.ContentType.LegalInformation => 5, 
				_ => 0, 
			};
			int counterVersion;
			switch (Header.ContentType)
			{
			case NcaContentType.Program:
			case NcaContentType.Manual:
				counterVersion = Math.Max(minorVersion - 1, 0);
				break;
			case NcaContentType.PublicData:
				counterVersion = minorVersion << 16;
				break;
			default:
				counterVersion = 0;
				break;
			}
			fsHeader.CounterType = counterType;
			fsHeader.CounterVersion = counterVersion;
		}
	}

	private static bool IsSubRange(long startIndex, long subLength, long length)
	{
		return startIndex >= 0 && startIndex <= length && subLength >= 0 && startIndex <= length - subLength;
	}
}
