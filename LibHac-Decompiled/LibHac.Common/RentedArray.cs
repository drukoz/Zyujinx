using System;
using System.Buffers;
using System.Runtime.CompilerServices;

namespace LibHac.Common;

[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
public readonly ref struct RentedArray<T>
{
	private const int RentThresholdBytes = 512;

	private readonly global::System.Span<T> _span;

	private static int RentThresholdElements => 512 / global::System.Runtime.CompilerServices.Unsafe.SizeOf<T>();

	public T[] Array
	{
		[CompilerGenerated]
		get;
	}

	public global::System.Span<T> Span => _span;

	public RentedArray(int minimumSize)
	{
		if (minimumSize >= RentThresholdElements)
		{
			Array = ArrayPool<T>.Shared.Rent(minimumSize);
		}
		else
		{
			Array = new T[minimumSize];
		}
		_span = MemoryExtensions.AsSpan<T>(Array, 0, minimumSize);
	}

	public void Dispose()
	{
		if (_span.Length >= RentThresholdElements)
		{
			ArrayPool<T>.Shared.Return(Array, false);
		}
	}
}
