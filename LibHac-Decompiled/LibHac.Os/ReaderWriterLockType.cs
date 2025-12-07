using System.Runtime.CompilerServices;
using LibHac.Os.Impl;

namespace LibHac.Os;

public struct ReaderWriterLockType
{
	public enum State
	{
		NotInitialized,
		Initialized
	}

	public struct LockCountType
	{
		public InternalCriticalSection Cs;

		public ReaderWriterLockCounter Counter;

		public uint WriteLockCount;
	}

	public struct ReaderWriterLockCounter
	{
		private uint _counter;

		public uint ReadLockCount
		{
			readonly get
			{
				return GetBitsValue(_counter, 0, 15);
			}
			set
			{
				_counter = SetBitsValue(value, 0, 15);
			}
		}

		public uint WriteLocked
		{
			readonly get
			{
				return GetBitsValue(_counter, 15, 1);
			}
			set
			{
				_counter = SetBitsValue(value, 15, 1);
			}
		}

		public uint ReadLockWaiterCount
		{
			readonly get
			{
				return GetBitsValue(_counter, 16, 8);
			}
			set
			{
				_counter = SetBitsValue(value, 16, 8);
			}
		}

		public uint WriteLockWaiterCount
		{
			readonly get
			{
				return GetBitsValue(_counter, 24, 8);
			}
			set
			{
				_counter = SetBitsValue(value, 24, 8);
			}
		}

		[MethodImpl(256)]
		private static uint GetBitsValue(uint value, int bitsOffset, int bitsCount)
		{
			return (value >> bitsOffset) & (uint)(~(-1 << bitsCount));
		}

		[MethodImpl(256)]
		private static uint SetBitsValue(uint value, int bitsOffset, int bitsCount)
		{
			return (value & (uint)(~(-1 << bitsCount))) << bitsOffset;
		}
	}

	internal LockCountType LockCount;

	internal State LockState;

	internal int OwnerThread;

	internal InternalConditionVariable CvReadLockWaiter;

	internal InternalConditionVariable CvWriteLockWaiter;
}
