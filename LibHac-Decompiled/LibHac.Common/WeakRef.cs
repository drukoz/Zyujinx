using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LibHac.Common;

[NonCopyableDisposable]
public struct WeakRef<T> : global::System.IDisposable where T : class, global::System.IDisposable
{
	private T _value;

	private RefCount _refCount;

	[UnscopedRef]
	public readonly ref WeakRef<T> Ref => ref global::System.Runtime.CompilerServices.Unsafe.AsRef<WeakRef<T>>(ref this);

	public readonly int UseCount => _refCount?.UseCount() ?? 0;

	public readonly bool Expired => UseCount == 0;

	public WeakRef([In][RequiresLocation] ref SharedRef<T> other)
	{
		this = Create(ref other);
	}

	[Obsolete("This method should never be manually called. Use the Destroy method instead.", true)]
	public void Dispose()
	{
		_refCount?.DecrementWeak();
	}

	private void DisposeInternal()
	{
		_refCount?.DecrementWeak();
	}

	/// <summary>
	/// Used to manually dispose the <see cref="T:LibHac.Common.WeakRef`1" /> from the Dispose methods of other types.
	/// </summary>
	public void Destroy()
	{
		Reset();
	}

	public static WeakRef<T> CreateMove<TFrom>(ref WeakRef<TFrom> other) where TFrom : class, T
	{
		WeakRef<T> result = default(WeakRef<T>);
		result._value = global::System.Runtime.CompilerServices.Unsafe.As<TFrom, T>(ref other._value);
		result._refCount = other._refCount;
		other._value = null;
		other._refCount = null;
		return result;
	}

	public static WeakRef<T> CreateCopy<TFrom>([In][RequiresLocation] ref WeakRef<TFrom> other) where TFrom : class, T
	{
		WeakRef<T> result = default(WeakRef<T>);
		if (other._refCount != null)
		{
			result._refCount = other._refCount;
			result._refCount.IncrementWeak();
			if (result._refCount.IncrementIfNotZero())
			{
				result._value = global::System.Runtime.CompilerServices.Unsafe.As<TFrom, T>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<TFrom>(ref other._value));
				result._refCount.Decrement();
			}
		}
		return result;
	}

	public static WeakRef<T> Create<TFrom>([In][RequiresLocation] ref SharedRef<TFrom> other) where TFrom : class, T
	{
		ref WeakRef<TFrom> reference = ref global::System.Runtime.CompilerServices.Unsafe.As<SharedRef<TFrom>, WeakRef<TFrom>>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<SharedRef<TFrom>>(ref other));
		WeakRef<T> result = default(WeakRef<T>);
		if (reference._refCount != null)
		{
			result._value = global::System.Runtime.CompilerServices.Unsafe.As<TFrom, T>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<TFrom>(ref reference._value));
			result._refCount = reference._refCount;
			result._refCount.IncrementWeak();
		}
		else
		{
			result._value = null;
			result._refCount = null;
		}
		return result;
	}

	public void Swap(ref WeakRef<T> other)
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
		WeakRef<T> other = default(WeakRef<T>);
		Swap(ref other);
		other.DisposeInternal();
	}

	public void SetMove<TFrom>(ref WeakRef<TFrom> other) where TFrom : class, T
	{
		WeakRef<T> other2 = CreateMove(ref other);
		Swap(ref other2);
		other2.DisposeInternal();
	}

	public void SetCopy<TFrom>([In][RequiresLocation] ref WeakRef<TFrom> other) where TFrom : class, T
	{
		WeakRef<T> other2 = CreateCopy(ref other);
		Swap(ref other2);
		other2.DisposeInternal();
	}

	public void Set<TFrom>([In][RequiresLocation] ref SharedRef<TFrom> other) where TFrom : class, T
	{
		WeakRef<T> other2 = Create(ref other);
		Swap(ref other2);
		other2.DisposeInternal();
	}

	public readonly SharedRef<T> Lock()
	{
		SharedRef<T> result = default(SharedRef<T>);
		if (_refCount != null && _refCount.IncrementIfNotZero())
		{
			global::System.Runtime.CompilerServices.Unsafe.As<SharedRef<T>, WeakRef<T>>(ref result)._value = _value;
			global::System.Runtime.CompilerServices.Unsafe.As<SharedRef<T>, WeakRef<T>>(ref result)._refCount = _refCount;
		}
		return result;
	}
}
