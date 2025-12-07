using System;
using LibHac.Fs;
using LibHac.Os;

namespace LibHac.FsSystem.Save;

public class JournalIntegritySaveDataStorage : IStorage
{
	private JournalStorage _journalStorage;

	private HierarchicalIntegrityVerificationStorage _integrityStorage;

	public JournalIntegritySaveDataStorage()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result QuerySize(out long outSizeJournalTable, out long outSizeJournalBitmapUpdatedPhysical, out long outSizeJournalBitmapUpdatedVirtual, out long outSizeJournalBitmapUnassigned, out HierarchicalIntegrityVerificationSizeSet outIntegritySizeSet, long sizeBlock, long dataSize, long journalSize)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result Format(in ValueSubStorage storageJournalControlArea, in ValueSubStorage storageJournalTable, in ValueSubStorage storageJournalBitmapPhysical, in ValueSubStorage storageJournalBitmapVirtual, in ValueSubStorage storageJournalBitmapUnassigned, in ValueSubStorage storageIntegrityControlArea, in ValueSubStorage storageMasterHash, in HierarchicalIntegrityVerificationInformation metaIntegrity, long sizeBlock, long sizeData, long sizeReservedArea)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result Expand(in ValueSubStorage storageJournalControlArea, in ValueSubStorage storageJournalTable, in ValueSubStorage storageJournalBitmapPhysical, in ValueSubStorage storageJournalBitmapVirtual, in ValueSubStorage storageJournalBitmapUnassigned, in ValueSubStorage storageIntegrityControlArea, in HierarchicalIntegrityVerificationInformation metaNew, long sizeUsableAreaNew, long sizeReservedAreaNew)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Initialize(in ValueSubStorage storageJournalControlArea, in ValueSubStorage storageJournalTable, in ValueSubStorage storageJournalBitmapPhysical, in ValueSubStorage storageJournalBitmapVirtual, in ValueSubStorage storageJournalBitmapUnassigned, in ValueSubStorage storageMasterHash, in ValueSubStorage storageIntegrityLayeredHashL1, in ValueSubStorage storageIntegrityLayeredHashL2, in ValueSubStorage storageIntegrityLayeredHashL3, in ValueSubStorage storageIntegritySaveData, in HierarchicalIntegrityVerificationInformation integrityInfo, FileSystemBufferManagerSet buffers, IHash256GeneratorFactory hashGeneratorFactory, bool isHashSaltEnabled, SdkRecursiveMutex mutex)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Initialize(in ValueSubStorage storageJournalControlArea, in ValueSubStorage storageJournalTable, in ValueSubStorage storageJournalBitmapPhysical, in ValueSubStorage storageJournalBitmapVirtual, in ValueSubStorage storageJournalBitmapUnassigned, in ValueSubStorage storageMasterHash, in ValueSubStorage storageIntegrityLayeredHashL1, in ValueSubStorage storageIntegrityLayeredHashL2, in ValueSubStorage storageIntegrityLayeredHashL3, in ValueSubStorage storageIntegritySaveData, in HierarchicalIntegrityVerificationInformation integrityInfo, FileSystemBufferManagerSet buffers, IHash256GeneratorFactory hashGeneratorFactory, bool isHashSaltEnabled, SdkRecursiveMutex mutex, Semaphore readSemaphore, Semaphore writeSemaphore)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void FinalizeObject()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public long GetBlockSize()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public long GetDataAreaSize()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public long GetReservedAreaSize()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public FileSystemBufferManagerSet GetBufferManagerSet()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result Flush()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result SetSize(long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result GetSize(out long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Commit()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OnRollback()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result AcceptVisitor(IInternalStorageFileSystemVisitor visitor)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
