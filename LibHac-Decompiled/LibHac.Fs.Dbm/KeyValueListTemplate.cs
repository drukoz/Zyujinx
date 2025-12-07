using System;

namespace LibHac.Fs.Dbm;

public class KeyValueListTemplate<TKey, TValue> where TKey : unmanaged where TValue : unmanaged
{
	public struct FormatInformation
	{
		public uint IndexLimitation;

		public uint IndexNotFormatted;

		public static ref FormatInformation GetFromStorageElement(ref StorageElement element)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}
	}

	public struct StorageElement
	{
		public TKey Key;

		public TValue Value;

		public uint NextIndex;
	}

	private BufferedAllocationTableStorage _keyValueStorage;

	private uint _maxCount;

	public KeyValueListTemplate()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static uint QueryEntryCount(long storageSize)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static uint QueryStorageSize(uint entryCount)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result Format(AllocationTableStorage storage)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Initialize(BufferedAllocationTableStorage keyValueStorage)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void FinalizeObject()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetMaxCount(out uint outCount)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Remove(in TKey key)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result ModifyKey(in TKey newKey, in TKey oldKey)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void EnterHoldingCacheSection()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void LeaveHoldingCacheSection()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected Result AddInternal(out uint outIndex, in TKey key, in TValue value)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected Result GetInternal(out uint outIndex, out TValue outValue, in TKey key)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected Result GetByIndex(out TKey outKey, out TValue outValue, uint index)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected Result SetByIndex(uint index, in TValue value)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result ReadKeyValue(out StorageElement outElement, uint index)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result ReadKeyValue(global::System.Span<StorageElement> outElements, uint index, uint count)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result ReadKeyValueImpl(ref StorageElement outElement, uint index)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result WriteKeyValue(in StorageElement element, uint index)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result FindInternal(out uint outIndex, out uint outPreviousIndex, out StorageElement outElement, in TKey key)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result AllocateEntry(out uint outEntryIndex)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result LinkEntry(out uint outOldNextIndex, uint index, uint nextIndex)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result FreeEntry(uint index)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
