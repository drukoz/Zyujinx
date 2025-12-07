using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LibHac.Common;

/// <summary>
/// A <see langword="struct" /> that can store a reference to a value of a specified type.
/// </summary>
/// <typeparam name="T">The type of value to reference.</typeparam>
[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
public readonly ref struct ReadOnlyRef<T>
{
	[IsReadOnly]
	private readonly ref T _ref;

	/// <summary>
	/// Gets the <typeparamref name="T" /> reference represented by the current <see cref="T:LibHac.Common.Ref`1" /> instance.
	/// </summary>
	public ref readonly T Value
	{
		[MethodImpl(256)]
		get
		{
			return ref _ref;
		}
	}

	/// <summary>
	/// Returns a value that indicates whether the current <see cref="T:LibHac.Common.Ref`1" /> is <see langword="null" />.
	/// </summary>
	/// <returns><see langword="true" /> if the held reference is <see langword="null" />;
	/// otherwise <see langword="false" />.</returns>
	public bool IsNull
	{
		[MethodImpl(256)]
		get
		{
			return global::System.Runtime.CompilerServices.Unsafe.IsNullRef<T>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<T>(ref Value));
		}
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="T:LibHac.Common.Ref`1" /> struct.
	/// </summary>
	/// <param name="value">The reference to the target <typeparamref name="T" /> value.</param>
	[MethodImpl(256)]
	public ReadOnlyRef([In][RequiresLocation] ref T value)
	{
		_ref = ref value;
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="T:LibHac.Common.Ref`1" /> struct.
	/// </summary>
	/// <param name="pointer">The pointer to the target value.</param>
	[MethodImpl(256)]
	public unsafe ReadOnlyRef(void* pointer)
		: this(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<T>(pointer))
	{
	}

	/// <summary>
	/// Implicitly gets the <typeparamref name="T" /> value from a given <see cref="T:LibHac.Common.Ref`1" /> instance.
	/// </summary>
	/// <param name="reference">The input <see cref="T:LibHac.Common.Ref`1" /> instance.</param>
	[MethodImpl(256)]
	public static implicit operator T(ReadOnlyRef<T> reference)
	{
		return reference.Value;
	}
}
