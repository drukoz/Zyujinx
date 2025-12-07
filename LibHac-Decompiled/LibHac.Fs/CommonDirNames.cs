using System;

namespace LibHac.Fs;

internal static class CommonDirNames
{
	/// <summary>"<c>Nintendo</c>"</summary>
	public static global::System.ReadOnlySpan<byte> SdCardNintendoRootDirectoryName => (global::System.ReadOnlySpan<byte>)new byte[8] { 78, 105, 110, 116, 101, 110, 100, 111 };

	/// <summary>"<c>Contents</c>"</summary>
	public static global::System.ReadOnlySpan<byte> ContentStorageDirectoryName => (global::System.ReadOnlySpan<byte>)new byte[8] { 67, 111, 110, 116, 101, 110, 116, 115 };
}
