using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace LibHac.Common;

[NonCopyableDisposable]
public struct UniqueRef<T> : global::System.IDisposable where T : class, global::System.IDisposable
{
	private T _value;

	[UnscopedRef]
	public readonly ref readonly T Get => ref _value;

	[UnscopedRef]
	public readonly ref UniqueRef<T> Ref => ref global::System.Runtime.CompilerServices.Unsafe.AsRef<UniqueRef<T>>(ref this);

	public readonly bool HasValue => Get != null;

	public UniqueRef(T value)
	{
		_value = value;
	}

	public UniqueRef(ref UniqueRef<T> other)
	{
		_value = other.Release();
	}

	[Obsolete("This method should never be manually called. Use the Destroy method instead.", true)]
	public void Dispose()
	{
		((global::System.IDisposable)_value)?.Dispose();
	}

	/// <summary>
	/// Used to manually dispose the <see cref="T:LibHac.Common.UniqueRef`1" /> from the Dispose methods of other types.
	/// </summary>
	public void Destroy()
	{
		Reset();
	}

	public static UniqueRef<T> Create<TFrom>(ref UniqueRef<TFrom> other) where TFrom : class, T
	{
		return new UniqueRef<T>((T)other.Release());
	}

	public void Swap(ref UniqueRef<T> other)
	{
		ref T value = ref other._value;
		T value2 = _value;
		T value3 = other._value;
		value = value2;
		_value = value3;
	}

	public void Reset()
	{
		Reset(null);
	}

	public void Reset(T value)
	{
		T value2 = _value;
		_value = value;
		((global::System.IDisposable)value2)?.Dispose();
	}

	public void Set(ref UniqueRef<T> other)
	{
		if (!global::System.Runtime.CompilerServices.Unsafe.AreSame<UniqueRef<T>>(ref this, ref other))
		{
			Reset(other.Release());
		}
	}

	public void Set<TFrom>(ref UniqueRef<TFrom> other) where TFrom : class, T
	{
		Reset((T)other.Release());
	}

	public T Release()
	{
		T value = _value;
		_value = null;
		return value;
	}
}
