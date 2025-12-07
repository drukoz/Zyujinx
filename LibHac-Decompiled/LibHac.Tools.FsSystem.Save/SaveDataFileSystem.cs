using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.Keys;
using LibHac.Crypto;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.Tools.FsSystem.Save;

public class SaveDataFileSystem : IFileSystem
{
	internal const byte TrimFillValue = 0;

	private SharedRef<IStorage> _baseStorageShared;

	[field: CompilerGenerated]
	public Header Header
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private bool IsFirstHeaderInUse
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public IStorage BaseStorage
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	[field: CompilerGenerated]
	public bool LeaveOpen
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public SaveDataFileSystemCore SaveDataFileSystemCore
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public RemapStorage DataRemapStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public RemapStorage MetaRemapStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public HierarchicalDuplexStorage DuplexStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public JournalStorage JournalStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public HierarchicalIntegrityVerificationStorage CoreDataIvfcStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public HierarchicalIntegrityVerificationStorage FatIvfcStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private KeySet KeySet
	{
		[CompilerGenerated]
		get;
	}

	public SaveDataFileSystem(KeySet keySet, [In][RequiresLocation] ref SharedRef<IStorage> storage, IntegrityCheckLevel integrityCheckLevel, bool leaveOpen)
		: this(keySet, storage.Get, integrityCheckLevel, leaveOpen: true)
	{
		_baseStorageShared = SharedRef<IStorage>.CreateCopy(ref storage);
	}

	public SaveDataFileSystem(KeySet keySet, IStorage storage, IntegrityCheckLevel integrityCheckLevel, bool leaveOpen)
	{
		BaseStorage = storage;
		LeaveOpen = leaveOpen;
		KeySet = keySet;
		Header header = new Header(BaseStorage, keySet);
		Header header2 = new Header(BaseStorage.Slice(16384L), keySet);
		if (header.HeaderHashValidity == Validity.Valid)
		{
			IsFirstHeaderInUse = true;
		}
		else if (header2.HeaderHashValidity == Validity.Valid)
		{
			IsFirstHeaderInUse = false;
		}
		else
		{
			ThrowHelper.ThrowResult(ResultFs.JournalIntegritySaveDataControlAreaVerificationFailed.Value, "Savedata header is not valid.");
		}
		Header = (IsFirstHeaderInUse ? header : header2);
		FsLayout layout = Header.Layout;
		IStorage storage2 = BaseStorage.Slice(layout.FileMapDataOffset, layout.FileMapDataSize);
		IStorage mapEntries = BaseStorage.Slice(layout.FileMapEntryOffset, layout.FileMapEntrySize);
		IStorage mapEntries2 = BaseStorage.Slice(layout.MetaMapEntryOffset, layout.MetaMapEntrySize);
		DataRemapStorage = new RemapStorage(storage2, Header.MainRemapHeader, mapEntries, leaveOpen);
		DuplexStorage = InitDuplexStorage(DataRemapStorage, Header);
		MetaRemapStorage = new RemapStorage(DuplexStorage, Header.MetaDataRemapHeader, mapEntries2, leaveOpen);
		JournalMapParams mapInfo = new JournalMapParams
		{
			MapStorage = MetaRemapStorage.Slice(layout.JournalMapTableOffset, layout.JournalMapTableSize),
			PhysicalBlockBitmap = MetaRemapStorage.Slice(layout.JournalPhysicalBitmapOffset, layout.JournalPhysicalBitmapSize),
			VirtualBlockBitmap = MetaRemapStorage.Slice(layout.JournalVirtualBitmapOffset, layout.JournalVirtualBitmapSize),
			FreeBlockBitmap = MetaRemapStorage.Slice(layout.JournalFreeBitmapOffset, layout.JournalFreeBitmapSize)
		};
		IStorage baseStorage = DataRemapStorage.Slice(layout.JournalDataOffset, layout.JournalDataSizeB + layout.JournalSize);
		JournalStorage = new JournalStorage(baseStorage, Header.JournalHeader, mapInfo, leaveOpen);
		CoreDataIvfcStorage = InitJournalIvfcStorage(integrityCheckLevel);
		IStorage allocationTable = MetaRemapStorage.Slice(layout.FatOffset, layout.FatSize);
		if (Header.Layout.Version >= 327680)
		{
			FatIvfcStorage = InitFatIvfcStorage(integrityCheckLevel);
			allocationTable = FatIvfcStorage;
		}
		SaveDataFileSystemCore = new SaveDataFileSystemCore(CoreDataIvfcStorage, allocationTable, Header.SaveHeader);
	}

	private static HierarchicalDuplexStorage InitDuplexStorage(IStorage baseStorage, Header header)
	{
		FsLayout layout = header.Layout;
		return new HierarchicalDuplexStorage(new DuplexFsLayerInfo[3]
		{
			new DuplexFsLayerInfo
			{
				DataA = header.DuplexMasterBitmapA,
				DataB = header.DuplexMasterBitmapB,
				Info = header.Duplex.Layers[0]
			},
			new DuplexFsLayerInfo
			{
				DataA = baseStorage.Slice(layout.DuplexL1OffsetA, layout.DuplexL1Size),
				DataB = baseStorage.Slice(layout.DuplexL1OffsetB, layout.DuplexL1Size),
				Info = header.Duplex.Layers[1]
			},
			new DuplexFsLayerInfo
			{
				DataA = baseStorage.Slice(layout.DuplexDataOffsetA, layout.DuplexDataSize),
				DataB = baseStorage.Slice(layout.DuplexDataOffsetB, layout.DuplexDataSize),
				Info = header.Duplex.Layers[2]
			}
		}, layout.DuplexIndex == 1);
	}

	private HierarchicalIntegrityVerificationStorage InitJournalIvfcStorage(IntegrityCheckLevel integrityCheckLevel)
	{
		IvfcHeader ivfc = Header.Ivfc;
		List<IStorage> obj = new List<IStorage>();
		obj.Add(Header.DataIvfcMaster);
		List<IStorage> val = obj;
		for (int i = 0; i < 3; i++)
		{
			IvfcLevelHeader ivfcLevelHeader = ivfc.LevelHeaders[i];
			val.Add(MetaRemapStorage.Slice(ivfcLevelHeader.Offset, ivfcLevelHeader.Size));
		}
		IvfcLevelHeader ivfcLevelHeader2 = ivfc.LevelHeaders[3];
		val.Add(JournalStorage.Slice(ivfcLevelHeader2.Offset, ivfcLevelHeader2.Size));
		return new HierarchicalIntegrityVerificationStorage(ivfc, (global::System.Collections.Generic.IList<IStorage>)val, IntegrityStorageType.Save, integrityCheckLevel, LeaveOpen);
	}

	private HierarchicalIntegrityVerificationStorage InitFatIvfcStorage(IntegrityCheckLevel integrityCheckLevel)
	{
		return new HierarchicalIntegrityVerificationStorage(Header.FatIvfc, Header.FatIvfcMaster, MetaRemapStorage, IntegrityStorageType.Save, integrityCheckLevel, LeaveOpen);
	}

	protected override Result DoCreateDirectory([In][RequiresLocation] ref Path path)
	{
		Result result = SaveDataFileSystemCore.CreateDirectory(ref path);
		return SaveResults.ConvertToExternalResult(result).LogConverted(result);
	}

	protected override Result DoCreateFile([In][RequiresLocation] ref Path path, long size, CreateFileOptions option)
	{
		Result result = SaveDataFileSystemCore.CreateFile(ref path, size, option);
		return SaveResults.ConvertToExternalResult(result).LogConverted(result);
	}

	protected override Result DoDeleteDirectory([In][RequiresLocation] ref Path path)
	{
		Result result = SaveDataFileSystemCore.DeleteDirectory(ref path);
		return SaveResults.ConvertToExternalResult(result).LogConverted(result);
	}

	protected override Result DoDeleteDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		Result result = SaveDataFileSystemCore.DeleteDirectoryRecursively(ref path);
		return SaveResults.ConvertToExternalResult(result).LogConverted(result);
	}

	protected override Result DoCleanDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		Result result = SaveDataFileSystemCore.CleanDirectoryRecursively(ref path);
		return SaveResults.ConvertToExternalResult(result).LogConverted(result);
	}

	protected override Result DoDeleteFile([In][RequiresLocation] ref Path path)
	{
		Result result = SaveDataFileSystemCore.DeleteFile(ref path);
		return SaveResults.ConvertToExternalResult(result).LogConverted(result);
	}

	protected override Result DoOpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
	{
		Result result = SaveDataFileSystemCore.OpenDirectory(ref outDirectory, ref path, mode);
		return SaveResults.ConvertToExternalResult(result).LogConverted(result);
	}

	protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		Result result = SaveDataFileSystemCore.OpenFile(ref outFile, ref path, mode);
		return SaveResults.ConvertToExternalResult(result).LogConverted(result);
	}

	protected override Result DoRenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		Result result = SaveDataFileSystemCore.RenameDirectory(ref currentPath, ref newPath);
		return SaveResults.ConvertToExternalResult(result).LogConverted(result);
	}

	protected override Result DoRenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		Result result = SaveDataFileSystemCore.RenameFile(ref currentPath, ref newPath);
		return SaveResults.ConvertToExternalResult(result).LogConverted(result);
	}

	protected override Result DoGetEntryType(out DirectoryEntryType entryType, [In][RequiresLocation] ref Path path)
	{
		Result entryType2 = SaveDataFileSystemCore.GetEntryType(out entryType, ref path);
		return SaveResults.ConvertToExternalResult(entryType2).LogConverted(entryType2);
	}

	protected override Result DoGetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref Path path)
	{
		Result freeSpaceSize = SaveDataFileSystemCore.GetFreeSpaceSize(out freeSpace, ref path);
		return SaveResults.ConvertToExternalResult(freeSpaceSize).LogConverted(freeSpaceSize);
	}

	protected override Result DoGetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref Path path)
	{
		Result totalSpaceSize = SaveDataFileSystemCore.GetTotalSpaceSize(out totalSpace, ref path);
		return SaveResults.ConvertToExternalResult(totalSpaceSize).LogConverted(totalSpaceSize);
	}

	protected override Result DoGetFileSystemAttribute(out FileSystemAttribute outAttribute)
	{
		Result fileSystemAttribute = SaveDataFileSystemCore.GetFileSystemAttribute(out outAttribute);
		return SaveResults.ConvertToExternalResult(fileSystemAttribute).LogConverted(fileSystemAttribute);
	}

	protected override Result DoCommit()
	{
		Result result = Commit(KeySet);
		return SaveResults.ConvertToExternalResult(result).LogConverted(result);
	}

	public Result Commit(KeySet keySet)
	{
		CoreDataIvfcStorage.Flush();
		FatIvfcStorage?.Flush();
		Stream val = BaseStorage.AsStream();
		byte[] array = new byte[15616];
		val.Position = 768L;
		if (val.Read(array, 0, array.Length) != array.Length)
		{
			return ResultFs.OutOfRange.Log();
		}
		byte[] array2 = new byte[32];
		Sha256.GenerateSha256Hash(global::System.ReadOnlySpan<byte>.op_Implicit(array), global::System.Span<byte>.op_Implicit(array2));
		val.Position = 264L;
		val.Write(array2, 0, array2.Length);
		if (keySet == null || keySet.DeviceUniqueSaveMacKeys[0].IsZeros())
		{
			return ResultFs.PreconditionViolation.Log();
		}
		byte[] array3 = new byte[512];
		byte[] array4 = new byte[16];
		val.Position = 256L;
		if (val.Read(array3, 0, array3.Length) != array3.Length)
		{
			return ResultFs.OutOfRange.Log();
		}
		Aes.CalculateCmac(global::System.Span<byte>.op_Implicit(array4), global::System.ReadOnlySpan<byte>.op_Implicit(array3), keySet.DeviceUniqueSaveMacKeys[0]);
		val.Position = 0L;
		val.Write(array4, 0, 16);
		val.Flush();
		return Result.Success;
	}

	public void FsTrim()
	{
		MetaRemapStorage.FsTrim();
		DataRemapStorage.FsTrim();
		DuplexStorage.FsTrim();
		JournalStorage.FsTrim();
		CoreDataIvfcStorage.FsTrim();
		FatIvfcStorage?.FsTrim();
		SaveDataFileSystemCore.FsTrim();
		int num = (IsFirstHeaderInUse ? 16384 : 0);
		BaseStorage.Slice(num, 16384L).Fill(0);
	}

	public Validity Verify(IProgressReport logger = null)
	{
		Validity validity = CoreDataIvfcStorage.Validate(returnOnError: true, logger);
		CoreDataIvfcStorage.SetLevelValidities(Header.Ivfc);
		if (FatIvfcStorage == null)
		{
			return validity;
		}
		Validity validity2 = FatIvfcStorage.Validate(returnOnError: true, logger);
		FatIvfcStorage.SetLevelValidities(Header.Ivfc);
		if (validity != Validity.Valid)
		{
			return validity;
		}
		if (validity2 != Validity.Valid)
		{
			return validity2;
		}
		return validity;
	}

	public override void Dispose()
	{
		if (!LeaveOpen)
		{
			BaseStorage?.Dispose();
			BaseStorage = null;
		}
		_baseStorageShared.Destroy();
		base.Dispose();
	}
}
