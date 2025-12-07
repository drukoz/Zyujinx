using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LibHac.Sf;

[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
[DefaultMember("Item")]
public readonly ref struct OutArray<T> where T : unmanaged
{
	private readonly global::System.Span<T> _array;

	public int Size => _array.Length;

	public global::System.Span<T> Array => _array;

	public bool IsNull => global::System.Runtime.CompilerServices.Unsafe.IsNullRef<T>(ref MemoryMarshal.GetReference<T>(_array));

	public ref T this[int i] => ref _array[i];

	public OutArray(global::System.Span<T> array)
	{
		_array = array;
	}
}
