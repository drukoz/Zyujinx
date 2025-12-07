using System;
using System.Buffers;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Tools.FsSystem;

namespace LibHac.Tools.Fs;

public static class FileSystemClientUtils
{
	[CompilerGenerated]
	private sealed class _003CEnumerateEntries_003Ed__4 : global::System.Collections.Generic.IEnumerable<DirectoryEntryEx>, global::System.Collections.IEnumerable, global::System.Collections.Generic.IEnumerator<DirectoryEntryEx>, global::System.Collections.IEnumerator, global::System.IDisposable
	{
		private int _003C_003E1__state;

		private DirectoryEntryEx _003C_003E2__current;

		private int _003C_003El__initialThreadId;

		private SearchOptions searchOptions;

		public SearchOptions _003C_003E3__searchOptions;

		private FileSystemClient fs;

		public FileSystemClient _003C_003E3__fs;

		private string path;

		public string _003C_003E3__path;

		private string searchPattern;

		public string _003C_003E3__searchPattern;

		private bool _003CignoreCase_003E5__2;

		private bool _003Crecurse_003E5__3;

		private DirectoryHandle _003CsourceHandle_003E5__4;

		private DirectoryEntryEx _003Centry_003E5__5;

		private global::System.Collections.Generic.IEnumerator<DirectoryEntryEx> _003C_003E7__wrap5;

		DirectoryEntryEx global::System.Collections.Generic.IEnumerator<DirectoryEntryEx>.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		object global::System.Collections.IEnumerator.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		[DebuggerHidden]
		public _003CEnumerateEntries_003Ed__4(int _003C_003E1__state)
		{
			this._003C_003E1__state = _003C_003E1__state;
			_003C_003El__initialThreadId = Environment.CurrentManagedThreadId;
		}

		[DebuggerHidden]
		void global::System.IDisposable.Dispose()
		{
			int num = _003C_003E1__state;
			if ((uint)(num - -4) > 1u && (uint)(num - 1) > 1u)
			{
				return;
			}
			try
			{
				if (num != -4 && num != 2)
				{
					return;
				}
				try
				{
				}
				finally
				{
					_003C_003Em__Finally2();
				}
			}
			finally
			{
				_003C_003Em__Finally1();
			}
		}

		private bool MoveNext()
		{
			try
			{
				DirectoryEntry reference;
				long entriesRead;
				global::System.Collections.Generic.IEnumerable<DirectoryEntryEx> enumerable;
				switch (_003C_003E1__state)
				{
				default:
					return false;
				case 0:
					_003C_003E1__state = -1;
					_003CignoreCase_003E5__2 = ((global::System.Enum)searchOptions).HasFlag((global::System.Enum)SearchOptions.CaseInsensitive);
					_003Crecurse_003E5__3 = ((global::System.Enum)searchOptions).HasFlag((global::System.Enum)SearchOptions.RecurseSubdirectories);
					fs.OpenDirectory(out _003CsourceHandle_003E5__4, path.ToU8Span(), OpenDirectoryMode.All).ThrowIfFailure();
					_003C_003E1__state = -3;
					goto IL_008c;
				case 1:
					_003C_003E1__state = -3;
					goto IL_0109;
				case 2:
					{
						_003C_003E1__state = -4;
						goto IL_0192;
					}
					IL_008c:
					reference = default(DirectoryEntry);
					fs.ReadDirectory(out entriesRead, SpanHelpers.AsSpan(ref reference), _003CsourceHandle_003E5__4);
					if (entriesRead != 0L)
					{
						_003Centry_003E5__5 = FileSystemExtensions.GetDirectoryEntryEx(ref reference, path);
						if (PathTools.MatchesPattern(searchPattern, _003Centry_003E5__5.Name, _003CignoreCase_003E5__2))
						{
							_003C_003E2__current = _003Centry_003E5__5;
							_003C_003E1__state = 1;
							return true;
						}
						goto IL_0109;
					}
					_003C_003Em__Finally1();
					return false;
					IL_0192:
					if (((global::System.Collections.IEnumerator)_003C_003E7__wrap5).MoveNext())
					{
						DirectoryEntryEx current = _003C_003E7__wrap5.Current;
						_003C_003E2__current = current;
						_003C_003E1__state = 2;
						return true;
					}
					_003C_003Em__Finally2();
					_003C_003E7__wrap5 = null;
					_003Centry_003E5__5 = null;
					goto IL_008c;
					IL_0109:
					if (_003Centry_003E5__5.Type != 0 || !_003Crecurse_003E5__3)
					{
						goto IL_008c;
					}
					enumerable = fs.EnumerateEntries(PathTools.Combine(path, _003Centry_003E5__5.Name), searchPattern, searchOptions);
					_003C_003E7__wrap5 = enumerable.GetEnumerator();
					_003C_003E1__state = -4;
					goto IL_0192;
				}
			}
			catch
			{
				//try-fault
				((global::System.IDisposable)this).Dispose();
				throw;
			}
		}

		bool global::System.Collections.IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		private void _003C_003Em__Finally1()
		{
			_003C_003E1__state = -1;
			if (_003CsourceHandle_003E5__4.IsValid)
			{
				fs.CloseDirectory(_003CsourceHandle_003E5__4);
			}
		}

		private void _003C_003Em__Finally2()
		{
			_003C_003E1__state = -3;
			if (_003C_003E7__wrap5 != null)
			{
				((global::System.IDisposable)_003C_003E7__wrap5).Dispose();
			}
		}

		[DebuggerHidden]
		void global::System.Collections.IEnumerator.Reset()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotSupportedException();
		}

		[DebuggerHidden]
		global::System.Collections.Generic.IEnumerator<DirectoryEntryEx> global::System.Collections.Generic.IEnumerable<DirectoryEntryEx>.GetEnumerator()
		{
			_003CEnumerateEntries_003Ed__4 _003CEnumerateEntries_003Ed__;
			if (_003C_003E1__state == -2 && _003C_003El__initialThreadId == Environment.CurrentManagedThreadId)
			{
				_003C_003E1__state = 0;
				_003CEnumerateEntries_003Ed__ = this;
			}
			else
			{
				_003CEnumerateEntries_003Ed__ = new _003CEnumerateEntries_003Ed__4(0);
			}
			_003CEnumerateEntries_003Ed__.fs = _003C_003E3__fs;
			_003CEnumerateEntries_003Ed__.path = _003C_003E3__path;
			_003CEnumerateEntries_003Ed__.searchPattern = _003C_003E3__searchPattern;
			_003CEnumerateEntries_003Ed__.searchOptions = _003C_003E3__searchOptions;
			return _003CEnumerateEntries_003Ed__;
		}

		[DebuggerHidden]
		global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator()
		{
			return (global::System.Collections.IEnumerator)((global::System.Collections.Generic.IEnumerable<DirectoryEntryEx>)this).GetEnumerator();
		}
	}

	public static Result CopyDirectory(this FileSystemClient fs, string sourcePath, string destPath, CreateFileOptions options = CreateFileOptions.None, IProgressReport logger = null)
	{
		Result result = fs.OpenDirectory(out var handle, sourcePath.ToU8Span(), OpenDirectoryMode.All);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		try
		{
			global::System.Collections.Generic.IEnumerator<DirectoryEntryEx> enumerator = fs.EnumerateEntries(sourcePath, "*", SearchOptions.Default).GetEnumerator();
			try
			{
				while (((global::System.Collections.IEnumerator)enumerator).MoveNext())
				{
					DirectoryEntryEx current = enumerator.Current;
					string text = PathTools.Normalize(PathTools.Combine(sourcePath, current.Name));
					string text2 = PathTools.Normalize(PathTools.Combine(destPath, current.Name));
					if (current.Type == DirectoryEntryType.Directory)
					{
						fs.EnsureDirectoryExists(text2);
						result = fs.CopyDirectory(text, text2, options, logger);
						if (result.IsFailure())
						{
							return result.Miss();
						}
					}
					if (current.Type == DirectoryEntryType.File)
					{
						logger?.LogMessage(text);
						fs.CreateOrOverwriteFile(text2, current.Size, options);
						result = fs.CopyFile(text, text2, logger);
						if (result.IsFailure())
						{
							return result.Miss();
						}
					}
				}
			}
			finally
			{
				((global::System.IDisposable)enumerator)?.Dispose();
			}
		}
		finally
		{
			if (handle.IsValid)
			{
				fs.CloseDirectory(handle);
			}
		}
		return Result.Success;
	}

	public static Result CopyFile(this FileSystemClient fs, string sourcePath, string destPath, IProgressReport logger = null)
	{
		Result result = fs.OpenFile(out var handle, sourcePath.ToU8Span(), OpenMode.Read);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		try
		{
			result = fs.OpenFile(out var handle2, destPath.ToU8Span(), OpenMode.Write | OpenMode.AllowAppend);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			try
			{
				result = fs.GetFileSize(out var size, handle);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				int num = (int)Math.Min(65536L, size);
				logger?.SetTotal(size);
				byte[] array = ArrayPool<byte>.Shared.Rent(num);
				try
				{
					for (long num2 = 0L; num2 < size; num2 += num)
					{
						int num3 = (int)Math.Min(size - num2, (long)num);
						global::System.Span<byte> span = MemoryExtensions.AsSpan<byte>(array, 0, num3);
						result = fs.ReadFile(out var _, handle, num2, span);
						if (result.IsFailure())
						{
							return result.Miss();
						}
						FileHandle handle3 = handle2;
						long offset = num2;
						global::System.ReadOnlySpan<byte> source = global::System.Span<byte>.op_Implicit(span);
						WriteOption option = WriteOption.None;
						result = fs.WriteFile(handle3, offset, source, in option);
						if (result.IsFailure())
						{
							return result.Miss();
						}
						logger?.ReportAdd(num3);
					}
				}
				finally
				{
					ArrayPool<byte>.Shared.Return(array, false);
					logger?.SetTotal(0L);
				}
				result = fs.FlushFile(handle2);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			finally
			{
				if (handle2.IsValid)
				{
					fs.CloseFile(handle2);
				}
			}
		}
		finally
		{
			if (handle.IsValid)
			{
				fs.CloseFile(handle);
			}
		}
		return Result.Success;
	}

	public static global::System.Collections.Generic.IEnumerable<DirectoryEntryEx> EnumerateEntries(this FileSystemClient fs, string path)
	{
		return fs.EnumerateEntries(path, "*");
	}

	public static global::System.Collections.Generic.IEnumerable<DirectoryEntryEx> EnumerateEntries(this FileSystemClient fs, string path, string searchPattern)
	{
		return fs.EnumerateEntries(path, searchPattern, SearchOptions.RecurseSubdirectories);
	}

	[IteratorStateMachine(typeof(_003CEnumerateEntries_003Ed__4))]
	public static global::System.Collections.Generic.IEnumerable<DirectoryEntryEx> EnumerateEntries(this FileSystemClient fs, string path, string searchPattern, SearchOptions searchOptions)
	{
		bool ignoreCase = ((global::System.Enum)searchOptions).HasFlag((global::System.Enum)SearchOptions.CaseInsensitive);
		bool recurse = ((global::System.Enum)searchOptions).HasFlag((global::System.Enum)SearchOptions.RecurseSubdirectories);
		fs.OpenDirectory(out var sourceHandle, path.ToU8Span(), OpenDirectoryMode.All).ThrowIfFailure();
		try
		{
			while (true)
			{
				DirectoryEntry reference = default(DirectoryEntry);
				fs.ReadDirectory(out var entriesRead, SpanHelpers.AsSpan(ref reference), sourceHandle);
				if (entriesRead == 0L)
				{
					break;
				}
				DirectoryEntryEx entry = FileSystemExtensions.GetDirectoryEntryEx(ref reference, path);
				if (PathTools.MatchesPattern(searchPattern, entry.Name, ignoreCase))
				{
					yield return entry;
				}
				if (entry.Type != 0 || !recurse)
				{
					continue;
				}
				global::System.Collections.Generic.IEnumerable<DirectoryEntryEx> enumerable = fs.EnumerateEntries(PathTools.Combine(path, entry.Name), searchPattern, searchOptions);
				global::System.Collections.Generic.IEnumerator<DirectoryEntryEx> enumerator = enumerable.GetEnumerator();
				try
				{
					while (((global::System.Collections.IEnumerator)enumerator).MoveNext())
					{
						yield return enumerator.Current;
					}
				}
				finally
				{
					((global::System.IDisposable)enumerator)?.Dispose();
				}
			}
		}
		finally
		{
			if (sourceHandle.IsValid)
			{
				fs.CloseDirectory(sourceHandle);
			}
		}
	}

	public static bool DirectoryExists(this FileSystemClient fs, string path)
	{
		if (fs.GetEntryType(out var type, path.ToU8Span()).IsSuccess())
		{
			return type == DirectoryEntryType.Directory;
		}
		return false;
	}

	public static bool FileExists(this FileSystemClient fs, string path)
	{
		if (fs.GetEntryType(out var type, path.ToU8Span()).IsSuccess())
		{
			return type == DirectoryEntryType.File;
		}
		return false;
	}

	public static void EnsureDirectoryExists(this FileSystemClient fs, string path)
	{
		path = PathTools.Normalize(path);
		if (fs.DirectoryExists(path))
		{
			return;
		}
		PathTools.GetMountNameLength(path, out var length).ThrowIfFailure();
		int num;
		for (num = path.Length - 1; num > length + 2; num--)
		{
			if (path[num] == '/')
			{
				string path2 = path.Substring(0, num);
				if (fs.DirectoryExists(path2))
				{
					break;
				}
			}
		}
		for (num++; num < path.Length - 1; num++)
		{
			if (path[num] == '/')
			{
				string value = path.Substring(0, num);
				fs.CreateDirectory(value.ToU8Span());
			}
		}
		fs.CreateDirectory(path.ToU8Span());
	}

	public static Result CreateOrOverwriteFile(this FileSystemClient fs, string path, long size)
	{
		return fs.CreateOrOverwriteFile(path, size, CreateFileOptions.None);
	}

	public static Result CreateOrOverwriteFile(this FileSystemClient fs, string path, long size, CreateFileOptions options)
	{
		path = PathTools.Normalize(path);
		U8Span path2 = path.ToU8Span();
		if (fs.FileExists(path))
		{
			Result result = fs.DeleteFile(path2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		return fs.CreateFile(path2, size, CreateFileOptions.None);
	}
}
