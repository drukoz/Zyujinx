using System;
using System.Runtime.CompilerServices;
using LibHac.Common;

namespace LibHac.Fs;

public static class PathFunctions
{
	/// <summary>
	/// Initializes a <see cref="T:LibHac.Fs.Path" /> with the provided basic path.
	/// The provided path must be a normalized basic path starting with a directory separator
	/// and not containing any sort of prefix such as a mount name.
	/// </summary>
	/// <param name="path">The <see cref="T:LibHac.Fs.Path" /> to initialize.</param>
	/// <param name="pathBuffer">The string used to initialize the <see cref="T:LibHac.Fs.Path" />.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidCharacter" />: The path contains an invalid character.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidPathFormat" />: The path is in an invalid format or is not normalized.</returns>
	public static Result SetUpFixedPath([ScopedRef] ref Path path, global::System.ReadOnlySpan<byte> pathBuffer)
	{
		Result result = PathNormalizer.IsNormalized(out var isNormalized, out var _, pathBuffer);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (!isNormalized)
		{
			return ResultFs.InvalidPathFormat.Log();
		}
		result = path.SetShallowBuffer(pathBuffer);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	/// <summary>
	/// Initializes a <see cref="T:LibHac.Fs.Path" /> using the format string <c>/%s</c>
	/// </summary>
	/// <param name="path">The <see cref="T:LibHac.Fs.Path" /> to be initialized.</param>
	/// <param name="pathBuffer">The buffer that will contain the built string.</param>
	/// <param name="entryName">The first entry in the generated path.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidArgument" />: <paramref name="pathBuffer" /> was too small to contain the built path.</returns>
	internal static Result SetUpFixedPathSingleEntry([ScopedRef] ref Path path, global::System.Span<byte> pathBuffer, global::System.ReadOnlySpan<byte> entryName)
	{
		U8StringBuilder sb = new U8StringBuilder(pathBuffer);
		_ = ref sb.Append(47).Append(entryName);
		if (sb.Overflowed)
		{
			return ResultFs.InvalidArgument.Log();
		}
		return SetUpFixedPath(ref path, global::System.Span<byte>.op_Implicit(pathBuffer));
	}

	/// <summary>
	/// Initializes a <see cref="T:LibHac.Fs.Path" /> using the format string <c>/%s/%s</c>
	/// </summary>
	/// <param name="path">The <see cref="T:LibHac.Fs.Path" /> to be initialized.</param>
	/// <param name="pathBuffer">The buffer that will contain the built string.</param>
	/// <param name="entryName1">The first entry in the generated path.</param>
	/// <param name="entryName2">The second entry in the generated path.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidArgument" />: <paramref name="pathBuffer" /> was too small to contain the built path.</returns>
	internal static Result SetUpFixedPathDoubleEntry([ScopedRef] ref Path path, global::System.Span<byte> pathBuffer, [ScopedRef] global::System.ReadOnlySpan<byte> entryName1, [ScopedRef] global::System.ReadOnlySpan<byte> entryName2)
	{
		U8StringBuilder sb = new U8StringBuilder(pathBuffer);
		_ = ref sb.Append(47).Append(entryName1).Append(47)
			.Append(entryName2);
		if (sb.Overflowed)
		{
			return ResultFs.InvalidArgument.Log();
		}
		return SetUpFixedPath(ref path, global::System.Span<byte>.op_Implicit(pathBuffer));
	}

	/// <summary>
	/// Initializes a <see cref="T:LibHac.Fs.Path" /> using the format string <c>/%016llx</c>
	/// </summary>
	/// <param name="path">The <see cref="T:LibHac.Fs.Path" /> to be initialized.</param>
	/// <param name="pathBuffer">The buffer that will contain the built string.</param>
	/// <param name="saveDataId">The save data ID to insert into the path.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidArgument" />: <paramref name="pathBuffer" /> was too small to contain the built path.</returns>
	internal static Result SetUpFixedPathSaveId([ScopedRef] ref Path path, global::System.Span<byte> pathBuffer, ulong saveDataId)
	{
		U8StringBuilder sb = new U8StringBuilder(pathBuffer);
		_ = ref sb.Append(47).AppendFormat(saveDataId, 'x', 16);
		if (sb.Overflowed)
		{
			return ResultFs.InvalidArgument.Log();
		}
		return SetUpFixedPath(ref path, global::System.Span<byte>.op_Implicit(pathBuffer));
	}

	/// <summary>
	/// Initializes a <see cref="T:LibHac.Fs.Path" /> using the format string <c>/%08x.meta</c>
	/// </summary>
	/// <param name="path">The <see cref="T:LibHac.Fs.Path" /> to be initialized.</param>
	/// <param name="pathBuffer">The buffer that will contain the built string.</param>
	/// <param name="metaType">The <see cref="T:LibHac.Fs.SaveDataMetaType" /> to insert into the path.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidArgument" />: <paramref name="pathBuffer" /> was too small to contain the built path.</returns>
	internal static Result SetUpFixedPathSaveMetaName([ScopedRef] ref Path path, global::System.Span<byte> pathBuffer, uint metaType)
	{
		global::System.ReadOnlySpan<byte> value = (global::System.ReadOnlySpan<byte>)new byte[5] { 46, 109, 101, 116, 97 };
		U8StringBuilder sb = new U8StringBuilder(pathBuffer);
		_ = ref sb.Append(47).AppendFormat(metaType, 'x', 8).Append(value);
		if (sb.Overflowed)
		{
			return ResultFs.InvalidArgument.Log();
		}
		return SetUpFixedPath(ref path, global::System.Span<byte>.op_Implicit(pathBuffer));
	}

	/// <summary>
	/// Initializes a <see cref="T:LibHac.Fs.Path" /> using the format string <c>/saveMeta/%016llx</c>
	/// </summary>
	/// <param name="path">The <see cref="T:LibHac.Fs.Path" /> to be initialized.</param>
	/// <param name="pathBuffer">The buffer that will contain the built string.</param>
	/// <param name="saveDataId">The save data ID to insert into the path.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidArgument" />: <paramref name="pathBuffer" /> was too small to contain the built path.</returns>
	internal static Result SetUpFixedPathSaveMetaDir([ScopedRef] ref Path path, global::System.Span<byte> pathBuffer, ulong saveDataId)
	{
		global::System.ReadOnlySpan<byte> value = (global::System.ReadOnlySpan<byte>)new byte[10] { 47, 115, 97, 118, 101, 77, 101, 116, 97, 47 };
		U8StringBuilder sb = new U8StringBuilder(pathBuffer);
		_ = ref sb.Append(value).AppendFormat(saveDataId, 'x', 16);
		if (sb.Overflowed)
		{
			return ResultFs.InvalidArgument.Log();
		}
		return SetUpFixedPath(ref path, global::System.Span<byte>.op_Implicit(pathBuffer));
	}
}
