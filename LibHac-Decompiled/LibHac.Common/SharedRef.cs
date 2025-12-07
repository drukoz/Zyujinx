using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LibHac.Common;

[NonCopyableDisposable]
public struct SharedRef<T> : global::System.IDisposable where T : class, global::System.IDisposable
{
	private T _value;

	private RefCount _refCount;

	public readonly T Get => _value;

	[UnscopedRef]
	public readonly ref SharedRef<T> Ref => ref global::System.Runtime.CompilerServices.Unsafe.AsRef<SharedRef<T>>(ref this);

	public readonly bool HasValue => Get != null;

	public readonly int UseCount => _refCount?.UseCount() ?? 0;

	public SharedRef(T value)
	{
		_value = value;
		_refCount = new RefCount(value);
	}

	[Obsolete("This method should never be manually called. Use the Destroy method instead.", true)]
	public void Dispose()
	{
		_refCount?.Decrement();
	}

	/// <summary>
	/// Used to manually dispose the <see cref="T:LibHac.Common.SharedRef`1" /> from the Dispose methods of other types.
	/// </summary>
	public void Destroy()
	{
		Reset();
	}

	public static SharedRef<T> CreateMove<TFrom>(ref SharedRef<TFrom> other) where TFrom : class, T
	{
		SharedRef<T> result = default(SharedRef<T>);
		result._value = global::System.Runtime.CompilerServices.Unsafe.As<TFrom, T>(ref other._value);
		result._refCount = other._refCount;
		other._value = null;
		other._refCount = null;
		return result;
	}

	public static SharedRef<T> CreateCopy<TFrom>([In][RequiresLocation] ref SharedRef<TFrom> other) where TFrom : class, T
	{
		SharedRef<T> result = default(SharedRef<T>);
		result._value = global::System.Runtime.CompilerServices.Unsafe.As<TFrom, T>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<TFrom>(ref other._value));
		result._refCount = other._refCount;
		result._refCount?.Increment();
		return result;
	}

	public static SharedRef<T> Create<TFrom>([In][RequiresLocation] ref WeakRef<TFrom> other) where TFrom : class, T
	{
		ref SharedRef<TFrom> reference = ref global::System.Runtime.CompilerServices.Unsafe.As<WeakRef<TFrom>, SharedRef<TFrom>>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<WeakRef<TFrom>>(ref other));
		SharedRef<T> result = default(SharedRef<T>);
		if (reference._refCount != null && reference._refCount.IncrementIfNotZero())
		{
			result._value = global::System.Runtime.CompilerServices.Unsafe.As<TFrom, T>(ref reference._value);
			result._refCount = reference._refCount;
		}
		else
		{
			ThrowBadWeakPtr();
		}
		return result;
	}

	public static SharedRef<T> Create<TFrom>(ref UniqueRef<TFrom> other) where TFrom : class, T
	{
		SharedRef<T> result = default(SharedRef<T>);
		TFrom val = other.Release();
		if (val != null)
		{
			result._value = (T)val;
			result._refCount = new RefCount(val);
		}
		else
		{
			result._value = null;
			result._refCount = null;
		}
		return result;
	}

	public void Swap(ref SharedRef<T> other)
	{
		ref T value = ref other._value;
		T value2 = _value;
		T value3 = other._value;
		value = value2;
		_value = value3;
		ref RefCount refCount = ref other._refCount;
		RefCount refCount2 = _refCount;
		RefCount refCount3 = other._refCount;
		refCount = refCount2;
		_refCount = refCount3;
	}

	public void Reset()
	{
		_value = null;
		RefCount refCount = _refCount;
		_refCount = null;
		refCount?.Decrement();
	}

	public void Reset(T value)
	{
		_value = value;
		RefCount refCount = _refCount;
		_refCount = new RefCount(value);
		refCount?.Decrement();
	}

	public void SetByMove<TFrom>(ref SharedRef<TFrom> other) where TFrom : class, T
	{
		RefCount refCount = _refCount;
		_value = global::System.Runtime.CompilerServices.Unsafe.As<TFrom, T>(ref other._value);
		_refCount = other._refCount;
		other._value = null;
		other._refCount = null;
		refCount?.Decrement();
	}

	public void SetByCopy<TFrom>([In][RequiresLocation] ref SharedRef<TFrom> other) where TFrom : class, T
	{
		RefCount refCount = _refCount;
		RefCount refCount2 = other._refCount;
		refCount2?.Increment();
		_value = global::System.Runtime.CompilerServices.Unsafe.As<TFrom, T>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<TFrom>(ref other._value));
		_refCount = refCount2;
		refCount?.Decrement();
	}

	public void Set<TFrom>(ref UniqueRef<TFrom> other) where TFrom : class, T
	{
		RefCount refCount = _refCount;
		TFrom val = other.Release();
		if (val != null)
		{
			_value = global::System.Runtime.CompilerServices.Unsafe.As<TFrom, T>(ref val);
			_refCount = new RefCount(val);
		}
		else
		{
			_value = null;
			_refCount = null;
		}
		refCount?.Decrement();
	}

	public bool TryCastSet<TFrom>(ref SharedRef<TFrom> other) where TFrom : class, global::System.IDisposable
	{
		RefCount refCount = _refCount;
		if (other.Get is T)
		{
			_value = global::System.Runtime.CompilerServices.Unsafe.As<TFrom, T>(ref other._value);
			_refCount = other._refCount;
			other._value = null;
			other._refCount = null;
			refCount?.Decrement();
			return true;
		}
		return false;
	}

	private static void ThrowBadWeakPtr()
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		throw new ObjectDisposedException(string.Empty, "bad_weak_ptr");
	}
}
