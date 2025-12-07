using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LibHac.Common;

public static class SpanHelpers
{
	[MethodImpl(256)]
	[DebuggerStepThrough]
	public static global::System.Span<T> CreateSpan<T>(ref T reference, int length)
	{
		return MemoryMarshal.CreateSpan<T>(ref reference, length);
	}

	[MethodImpl(256)]
	[DebuggerStepThrough]
	public static global::System.Span<T> AsSpan<T>(ref T reference) where T : unmanaged
	{
		return new global::System.Span<T>(ref reference);
	}

	[MethodImpl(256)]
	[DebuggerStepThrough]
	public static global::System.Span<TSpan> AsSpan<TStruct, TSpan>(ref TStruct reference) where TStruct : unmanaged where TSpan : unmanaged
	{
		return CreateSpan(ref global::System.Runtime.CompilerServices.Unsafe.As<TStruct, TSpan>(ref reference), global::System.Runtime.CompilerServices.Unsafe.SizeOf<TStruct>() / global::System.Runtime.CompilerServices.Unsafe.SizeOf<TSpan>());
	}

	[MethodImpl(256)]
	[DebuggerStepThrough]
	public static global::System.Span<byte> AsByteSpan<T>(ref T reference) where T : unmanaged
	{
		return CreateSpan(ref global::System.Runtime.CompilerServices.Unsafe.As<T, byte>(ref reference), global::System.Runtime.CompilerServices.Unsafe.SizeOf<T>());
	}

	[MethodImpl(256)]
	[DebuggerStepThrough]
	public static global::System.ReadOnlySpan<T> CreateReadOnlySpan<T>([In][RequiresLocation] ref T reference, int length)
	{
		return MemoryMarshal.CreateReadOnlySpan<T>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<T>(ref reference), length);
	}

	[MethodImpl(256)]
	[DebuggerStepThrough]
	public static global::System.ReadOnlySpan<T> AsReadOnlySpan<T>([In][RequiresLocation] ref T reference) where T : unmanaged
	{
		return new global::System.ReadOnlySpan<T>(ref reference);
	}

	[MethodImpl(256)]
	[DebuggerStepThrough]
	public static global::System.ReadOnlySpan<TSpan> AsReadOnlySpan<TStruct, TSpan>([In][RequiresLocation] ref TStruct reference) where TStruct : unmanaged where TSpan : unmanaged
	{
		return CreateReadOnlySpan(ref global::System.Runtime.CompilerServices.Unsafe.As<TStruct, TSpan>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<TStruct>(ref reference)), global::System.Runtime.CompilerServices.Unsafe.SizeOf<TStruct>() / global::System.Runtime.CompilerServices.Unsafe.SizeOf<TSpan>());
	}

	[MethodImpl(256)]
	[DebuggerStepThrough]
	public static global::System.ReadOnlySpan<byte> AsReadOnlyByteSpan<T>([In][RequiresLocation] ref T reference) where T : unmanaged
	{
		return CreateReadOnlySpan(ref global::System.Runtime.CompilerServices.Unsafe.As<T, byte>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<T>(ref reference)), global::System.Runtime.CompilerServices.Unsafe.SizeOf<T>());
	}

	[MethodImpl(256)]
	[DebuggerStepThrough]
	public static ref T AsStruct<T>(global::System.Span<byte> span) where T : unmanaged
	{
		return ref MemoryMarshal.Cast<byte, T>(span)[0];
	}

	[MethodImpl(256)]
	[DebuggerStepThrough]
	public static ref readonly T AsReadOnlyStruct<T>(global::System.ReadOnlySpan<byte> span) where T : unmanaged
	{
		return MemoryMarshal.Cast<byte, T>(span)[0];
	}

	[MethodImpl(256)]
	[DebuggerStepThrough]
	public static ref TTo AsStruct<TFrom, TTo>(global::System.Span<TFrom> span) where TFrom : unmanaged where TTo : unmanaged
	{
		return ref MemoryMarshal.Cast<TFrom, TTo>(span)[0];
	}

	[MethodImpl(256)]
	[DebuggerStepThrough]
	public static ref readonly TTo AsStruct<TFrom, TTo>(global::System.ReadOnlySpan<TFrom> span) where TFrom : unmanaged where TTo : unmanaged
	{
		return MemoryMarshal.Cast<TFrom, TTo>(span)[0];
	}
}
