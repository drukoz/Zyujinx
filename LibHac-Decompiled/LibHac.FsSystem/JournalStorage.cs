using System;
using System.Runtime.CompilerServices;
using LibHac.Fs;

namespace LibHac.FsSystem;

public class JournalStorage : IStorage
{
	private delegate Result IterateMappingTableFunc(long offset, long size, ref IterateMappingTableClosure closure);

	[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
	[CompilerFeatureRequired("RefStructs")]
	private ref struct IterateMappingTableClosure
	{
		public global::System.ReadOnlySpan<byte> InBuffer;

		public global::System.Span<byte> OutBuffer;

		public JournalStorage JournalStorage;

		public OperationId OperationId;
	}

	private JournalStorageControlArea _controlArea;

	private MappingTable _mappingTable;

	private ValueSubStorage _dataStorage;

	private bool _isMappingTableFrozen;

	public JournalStorage()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static void QueryMappingMetaSize(out long outTableSize, out long outBitmapSizeUpdatedPhysical, out long outBitmapSizeUpdatedVirtual, out long outBitmapSizeUnassigned, long sizeArea, long sizeReserved, long sizeBlock)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result Format(in ValueSubStorage storageJournalControlArea, in ValueSubStorage storageJournalTable, in ValueSubStorage storageBitmapPhysical, in ValueSubStorage storageBitmapVirtual, in ValueSubStorage storageBitmapUnassigned, long sizeArea, long sizeReservedArea, long sizeBlock)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result Expand(in ValueSubStorage storageJournalControlArea, in ValueSubStorage storageJournalTable, in ValueSubStorage storageBitmapPhysical, in ValueSubStorage storageBitmapVirtual, in ValueSubStorage storageBitmapUnassigned, long sizeAreaNew, long sizeReservedAreaNew)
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

	public ValueSubStorage CreateDataStorage()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public bool IsMappingTableFrozen()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void SetMappingTableFrozen(bool isFrozen)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private long AlignAddress(long address)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private long AlignDown64(long address, long blockSize)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private long AlignUpAddress(long address)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private long AlignUp64(long address, long blockSize)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Initialize(in ValueSubStorage storageJournalControlArea, in ValueSubStorage storageJournalTable, in ValueSubStorage storageJournalBitmapPhysical, in ValueSubStorage storageJournalBitmapVirtual, in ValueSubStorage storageJournalBitmapUnassigned, in ValueSubStorage storageData)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result GetPhysicalAddress(out long outValue, uint index)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result MarkUpdate(long offset, long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Commit()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result Flush()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result GetSize(out long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result SetSize(long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result IterateMappingTable(long offset, long size, IterateMappingTableFunc func, ref IterateMappingTableClosure closure)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
