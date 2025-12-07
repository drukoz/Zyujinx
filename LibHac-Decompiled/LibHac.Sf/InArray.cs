using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LibHac.Sf;

[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
[DefaultMember("Item")]
public readonly ref struct InArray<T> where T : unmanaged
{
	private readonly global::System.ReadOnlySpan<T> _array;

	public int Size => _array.Length;

	public global::System.ReadOnlySpan<T> Array => _array;

	public bool IsNull => global::System.Runtime.CompilerServices.Unsafe.IsNullRef<T>(ref MemoryMarshal.GetReference<T>(_array));

	public ref readonly T this[int i] => _array[i];

	public InArray(global::System.ReadOnlySpan<T> array)
	{
		_array = array;
	}
}
