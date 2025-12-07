using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LibHac.Common;

public static class InteropWin32
{
	public struct Win32FindData
	{
		public uint FileAttributes;

		private uint _creationTimeLow;

		private uint _creationTimeHigh;

		private uint _lastAccessLow;

		private uint _lastAccessHigh;

		private uint _lastWriteLow;

		private uint _lastWriteHigh;

		private uint _fileSizeHigh;

		private uint _fileSizeLow;

		public uint Reserved0;

		public uint Reserved1;

		[FixedBuffer(typeof(char), 260)]
		private unsafe fixed char _fileName[260];

		[FixedBuffer(typeof(char), 14)]
		private unsafe fixed char _alternateFileName[14];

		public long CreationTime => (long)(((ulong)_creationTimeHigh << 32) | _creationTimeLow);

		public long LastAccessTime => (long)(((ulong)_lastAccessHigh << 32) | _lastAccessLow);

		public long LastWriteTime => (long)(((ulong)_lastWriteHigh << 32) | _lastWriteLow);

		public long FileSize => (long)(((ulong)_fileSizeHigh << 32) | _fileSizeLow);

		public unsafe global::System.Span<char> FileName => SpanHelpers.CreateSpan(ref _fileName[0], 260);

		public unsafe global::System.Span<char> AlternateFileName => SpanHelpers.CreateSpan(ref _alternateFileName[0], 14);
	}

	[DllImport("kernel32.dll")]
	private unsafe static extern int MultiByteToWideChar(uint codePage, uint dwFlags, byte* lpMultiByteStr, int cbMultiByte, char* lpWideCharStr, int cchWideChar);

	public unsafe static int MultiByteToWideChar(int codePage, global::System.ReadOnlySpan<byte> bytes, global::System.Span<char> chars)
	{
		fixed (byte* lpMultiByteStr = bytes.GetPinnableReference())
		{
			fixed (char* lpWideCharStr = chars)
			{
				return MultiByteToWideChar((uint)codePage, 0u, lpMultiByteStr, bytes.Length, lpWideCharStr, chars.Length);
			}
		}
	}

	[DllImport("kernel32.dll")]
	public static extern bool FindClose(global::System.IntPtr handle);

	[DllImport("kernel32.dll")]
	public unsafe static extern global::System.IntPtr FindFirstFileW(char* lpFileName, Win32FindData* lpFindFileData);

	public unsafe static global::System.IntPtr FindFirstFileW(global::System.ReadOnlySpan<char> fileName, out Win32FindData findFileData)
	{
		fixed (char* lpFileName = fileName.GetPinnableReference())
		{
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<Win32FindData>(ref findFileData);
			return FindFirstFileW(lpFileName, (Win32FindData*)global::System.Runtime.CompilerServices.Unsafe.AsPointer<Win32FindData>(ref findFileData));
		}
	}
}
