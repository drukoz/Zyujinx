using System;
using System.Threading;

namespace LibHac.Common;

internal class RefCount
{
	private int _count;

	private int _weakCount;

	private global::System.IDisposable _value;

	public RefCount(global::System.IDisposable value)
	{
		_count = 1;
		_weakCount = 1;
		_value = value;
	}

	public int UseCount()
	{
		return _count;
	}

	public void Increment()
	{
		Interlocked.Increment(ref _count);
	}

	public void IncrementWeak()
	{
		Interlocked.Increment(ref _weakCount);
	}

	public bool IncrementIfNotZero()
	{
		int num = Volatile.Read(ref _count);
		while (num != 0)
		{
			int num2 = Interlocked.CompareExchange(ref _count, num + 1, num);
			if (num2 == num)
			{
				return true;
			}
			num = num2;
		}
		return false;
	}

	public void Decrement()
	{
		if (Interlocked.Decrement(ref _count) == 0)
		{
			Destroy();
			DecrementWeak();
		}
	}

	public void DecrementWeak()
	{
		Interlocked.Decrement(ref _weakCount);
	}

	private void Destroy()
	{
		if (_value != null)
		{
			_value.Dispose();
			_value = null;
		}
	}
}
