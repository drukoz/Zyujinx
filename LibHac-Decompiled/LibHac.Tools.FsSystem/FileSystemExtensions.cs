using System;
using System.Buffers;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSystem;
using LibHac.Tools.Fs;
using LibHac.Util;

namespace LibHac.Tools.FsSystem;

public static class FileSystemExtensions
{
	[CompilerGenerated]
	private sealed class _003CEnumerateEntries_003Ed__7 : global::System.Collections.Generic.IEnumerable<DirectoryEntryEx>, global::System.Collections.IEnumerable, global::System.Collections.Generic.IEnumerator<DirectoryEntryEx>, global::System.Collections.IEnumerator, global::System.IDisposable
	{
		private int _003C_003E1__state;

		private DirectoryEntryEx _003C_003E2__current;

		private int _003C_003El__initialThreadId;

		private SearchOptions searchOptions;

		public SearchOptions _003C_003E3__searchOptions;

		private string path;

		public string _003C_003E3__path;

		private IFileSystem fileSystem;

		public IFileSystem _003C_003E3__fileSystem;

		private string searchPattern;

		public string _003C_003E3__searchPattern;

		private bool _003CignoreCase_003E5__2;

		private bool _003Crecurse_003E5__3;

		private UniqueRef<IDirectory> _003Cdirectory_003E5__4;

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
		public _003CEnumerateEntries_003Ed__7(int _003C_003E1__state)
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
			bool result;
			try
			{
				DirectoryEntry reference = default(DirectoryEntry);
				long entriesRead;
				global::System.Collections.Generic.IEnumerable<DirectoryEntryEx> enumerable;
				switch (_003C_003E1__state)
				{
				default:
					result = false;
					break;
				case 0:
				{
					_003C_003E1__state = -1;
					_003CignoreCase_003E5__2 = ((global::System.Enum)searchOptions).HasFlag((global::System.Enum)SearchOptions.CaseInsensitive);
					_003Crecurse_003E5__3 = ((global::System.Enum)searchOptions).HasFlag((global::System.Enum)SearchOptions.RecurseSubdirectories);
					_003Cdirectory_003E5__4 = default(UniqueRef<IDirectory>);
					_003C_003E1__state = -3;
					Path path = new Path();
					try
					{
						InitializeFromString(ref path.Ref(), this.path).ThrowIfFailure();
						fileSystem.OpenDirectory(ref _003Cdirectory_003E5__4.Ref, ref path, OpenDirectoryMode.All).ThrowIfFailure();
					}
					finally
					{
						path.Dispose();
					}
					goto IL_00bf;
				}
				case 1:
					_003C_003E1__state = -3;
					goto IL_0142;
				case 2:
					{
						_003C_003E1__state = -4;
						goto IL_01cb;
					}
					IL_00bf:
					global::System.Runtime.CompilerServices.Unsafe.SkipInit<DirectoryEntry>(ref reference);
					_003Cdirectory_003E5__4.Get.Read(out entriesRead, SpanHelpers.AsSpan(ref reference)).ThrowIfFailure();
					if (entriesRead != 0L)
					{
						_003Centry_003E5__5 = GetDirectoryEntryEx(ref reference, this.path);
						if (PathTools.MatchesPattern(searchPattern, _003Centry_003E5__5.Name, _003CignoreCase_003E5__2))
						{
							_003C_003E2__current = _003Centry_003E5__5;
							_003C_003E1__state = 1;
							result = true;
							break;
						}
						goto IL_0142;
					}
					result = false;
					_003C_003Em__Finally1();
					break;
					IL_01cb:
					if (((global::System.Collections.IEnumerator)_003C_003E7__wrap5).MoveNext())
					{
						DirectoryEntryEx current = _003C_003E7__wrap5.Current;
						_003C_003E2__current = current;
						_003C_003E1__state = 2;
						result = true;
						break;
					}
					_003C_003Em__Finally2();
					_003C_003E7__wrap5 = null;
					_003Centry_003E5__5 = null;
					goto IL_00bf;
					IL_0142:
					if (_003Centry_003E5__5.Type != 0 || !_003Crecurse_003E5__3)
					{
						goto IL_00bf;
					}
					enumerable = fileSystem.EnumerateEntries(PathTools.Combine(this.path, _003Centry_003E5__5.Name), searchPattern, searchOptions);
					_003C_003E7__wrap5 = enumerable.GetEnumerator();
					_003C_003E1__state = -4;
					goto IL_01cb;
				}
			}
			catch
			{
				//try-fault
				((global::System.IDisposable)this).Dispose();
				throw;
			}
			return result;
		}

		bool global::System.Collections.IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		private void _003C_003Em__Finally1()
		{
			_003C_003E1__state = -1;
			((global::System.IDisposable)_003Cdirectory_003E5__4).Dispose();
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
			_003CEnumerateEntries_003Ed__7 _003CEnumerateEntries_003Ed__;
			if (_003C_003E1__state == -2 && _003C_003El__initialThreadId == Environment.CurrentManagedThreadId)
			{
				_003C_003E1__state = 0;
				_003CEnumerateEntries_003Ed__ = this;
			}
			else
			{
				_003CEnumerateEntries_003Ed__ = new _003CEnumerateEntries_003Ed__7(0);
			}
			_003CEnumerateEntries_003Ed__.fileSystem = _003C_003E3__fileSystem;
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

	public static Result CopyDirectory(this IFileSystem sourceFs, IFileSystem destFs, string sourcePath, string destPath, IProgressReport logger = null, CreateFileOptions options = CreateFileOptions.None)
	{
		DirectoryEntry dirEntry = default(DirectoryEntry);
		Path path = new Path();
		try
		{
			Result result = InitializeFromString(ref path.Ref(), sourcePath);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			Path path2 = new Path();
			try
			{
				result = InitializeFromString(ref path2.Ref(), destPath);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				byte[] array = ArrayPool<byte>.Shared.Rent(1048576);
				try
				{
					return CopyDirectoryRecursively(destFs, sourceFs, ref path2, ref path, ref dirEntry, global::System.Span<byte>.op_Implicit(array), logger, options);
				}
				finally
				{
					ArrayPool<byte>.Shared.Return(array, false);
					logger?.SetTotal(0L);
				}
			}
			finally
			{
				path2.Dispose();
			}
		}
		finally
		{
			path.Dispose();
		}
	}

	public static Result CopyDirectoryRecursively(IFileSystem destinationFileSystem, IFileSystem sourceFileSystem, [In][RequiresLocation] ref Path destinationPath, [In][RequiresLocation] ref Path sourcePath, ref DirectoryEntry dirEntry, global::System.Span<byte> workBuffer, IProgressReport logger = null, CreateFileOptions option = CreateFileOptions.None)
	{
		LibHac.FsSystem.Utility.FsIterationTaskClosure closure2 = default(LibHac.FsSystem.Utility.FsIterationTaskClosure);
		closure2.Buffer = workBuffer;
		closure2.SourceFileSystem = sourceFileSystem;
		closure2.DestFileSystem = destinationFileSystem;
		Result result = closure2.DestinationPathBuffer.Initialize(ref destinationPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = LibHac.FsSystem.Utility.IterateDirectoryRecursively(sourceFileSystem, ref sourcePath, ref dirEntry, OnEnterDir, OnExitDir, OnFile, ref closure2);
		closure2.DestinationPathBuffer.Dispose();
		return result;
		[CompilerGenerated]
		static Result OnEnterDir([In][RequiresLocation] ref Path path, in DirectoryEntry entry, ref LibHac.FsSystem.Utility.FsIterationTaskClosure closure)
		{
			Result result3 = closure.DestinationPathBuffer.AppendChild(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array769<byte>, byte>(in entry.Name, 769));
			if (result3.IsFailure())
			{
				return result3.Miss();
			}
			result3 = closure.DestFileSystem.CreateDirectory(ref closure.DestinationPathBuffer);
			if (result3.IsFailure() && !ResultFs.PathAlreadyExists.Includes(result3))
			{
				return result3.Miss();
			}
			return Result.Success;
		}
		[CompilerGenerated]
		static Result OnExitDir([In][RequiresLocation] ref Path path, in DirectoryEntry entry, ref LibHac.FsSystem.Utility.FsIterationTaskClosure closure)
		{
			return closure.DestinationPathBuffer.RemoveChild();
		}
		Result OnFile([In][RequiresLocation] ref Path path, in DirectoryEntry entry, ref LibHac.FsSystem.Utility.FsIterationTaskClosure closure)
		{
			logger?.LogMessage(((object)path).ToString());
			Result result2 = closure.DestinationPathBuffer.AppendChild(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array769<byte>, byte>(in entry.Name, 769));
			if (result2.IsFailure())
			{
				return result2;
			}
			result2 = CopyFile(closure.DestFileSystem, closure.SourceFileSystem, ref closure.DestinationPathBuffer, ref path, closure.Buffer, logger, option);
			if (result2.IsFailure())
			{
				return result2;
			}
			return closure.DestinationPathBuffer.RemoveChild();
		}
	}

	public static Result CopyFile(IFileSystem destFileSystem, IFileSystem sourceFileSystem, [In][RequiresLocation] ref Path destPath, [In][RequiresLocation] ref Path sourcePath, global::System.Span<byte> workBuffer, IProgressReport logger = null, CreateFileOptions option = CreateFileOptions.None)
	{
		using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
		Result result = sourceFileSystem.OpenFile(ref uniqueRef.Ref, ref sourcePath, OpenMode.Read);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = uniqueRef.Get.GetSize(out var size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = CreateOrOverwriteFile(destFileSystem, ref destPath, size, option);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using UniqueRef<IFile> uniqueRef2 = default(UniqueRef<IFile>);
		result = destFileSystem.OpenFile(ref uniqueRef2.Ref, ref destPath, OpenMode.Write);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		long num = size;
		long num2 = 0L;
		logger?.SetTotal(size);
		while (num > 0)
		{
			IFile get = uniqueRef.Get;
			long offset = num2;
			global::System.Span<byte> destination = workBuffer;
			ReadOption option2 = ReadOption.None;
			result = get.Read(out var bytesRead, offset, destination, in option2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			IFile get2 = uniqueRef2.Get;
			long offset2 = num2;
			global::System.ReadOnlySpan<byte> source = global::System.Span<byte>.op_Implicit(workBuffer.Slice(0, (int)bytesRead));
			WriteOption option3 = WriteOption.None;
			result = get2.Write(offset2, source, in option3);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			num -= bytesRead;
			num2 += bytesRead;
			logger?.ReportAdd(bytesRead);
		}
		return Result.Success;
	}

	public static void Extract(this IFileSystem source, string destinationPath, IProgressReport logger = null)
	{
		LocalFileSystem destFs = new LocalFileSystem(destinationPath);
		source.CopyDirectory(destFs, "/", "/", logger).ThrowIfFailure();
	}

	public static global::System.Collections.Generic.IEnumerable<DirectoryEntryEx> EnumerateEntries(this IFileSystem fileSystem)
	{
		return fileSystem.EnumerateEntries("/", "*");
	}

	public static global::System.Collections.Generic.IEnumerable<DirectoryEntryEx> EnumerateEntries(this IFileSystem fileSystem, string path, string searchPattern)
	{
		return fileSystem.EnumerateEntries(path, searchPattern, SearchOptions.RecurseSubdirectories);
	}

	public static global::System.Collections.Generic.IEnumerable<DirectoryEntryEx> EnumerateEntries(this IFileSystem fileSystem, string searchPattern, SearchOptions searchOptions)
	{
		return fileSystem.EnumerateEntries("/", searchPattern, searchOptions);
	}

	[IteratorStateMachine(typeof(_003CEnumerateEntries_003Ed__7))]
	public static global::System.Collections.Generic.IEnumerable<DirectoryEntryEx> EnumerateEntries(this IFileSystem fileSystem, string path, string searchPattern, SearchOptions searchOptions)
	{
		bool ignoreCase = ((global::System.Enum)searchOptions).HasFlag((global::System.Enum)SearchOptions.CaseInsensitive);
		bool recurse = ((global::System.Enum)searchOptions).HasFlag((global::System.Enum)SearchOptions.RecurseSubdirectories);
		using UniqueRef<IDirectory> directory = default(UniqueRef<IDirectory>);
		Path path2 = new Path();
		try
		{
			InitializeFromString(ref path2.Ref(), path).ThrowIfFailure();
			fileSystem.OpenDirectory(ref directory.Ref, ref path2, OpenDirectoryMode.All).ThrowIfFailure();
		}
		finally
		{
			path2.Dispose();
		}
		DirectoryEntry reference = default(DirectoryEntry);
		while (true)
		{
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<DirectoryEntry>(ref reference);
			directory.Get.Read(out var entriesRead, SpanHelpers.AsSpan(ref reference)).ThrowIfFailure();
			if (entriesRead == 0L)
			{
				break;
			}
			DirectoryEntryEx entry = GetDirectoryEntryEx(ref reference, path);
			if (PathTools.MatchesPattern(searchPattern, entry.Name, ignoreCase))
			{
				yield return entry;
			}
			if (entry.Type != 0 || !recurse)
			{
				continue;
			}
			global::System.Collections.Generic.IEnumerable<DirectoryEntryEx> enumerable = fileSystem.EnumerateEntries(PathTools.Combine(path, entry.Name), searchPattern, searchOptions);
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

	internal static DirectoryEntryEx GetDirectoryEntryEx(ref DirectoryEntry entry, string parentPath)
	{
		string text = StringUtils.Utf8ZToString(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array769<byte>, byte>(in entry.Name, 769));
		string fullPath = PathTools.Combine(parentPath, text);
		return new DirectoryEntryEx(text, fullPath, entry.Type, entry.Size)
		{
			Attributes = entry.Attributes
		};
	}

	public static void CopyTo(this IFile file, IFile dest, IProgressReport logger = null)
	{
		file.GetSize(out var size).ThrowIfFailure();
		logger?.SetTotal(size);
		byte[] array = ArrayPool<byte>.Shared.Rent(32768);
		try
		{
			long num = 0L;
			while (true)
			{
				file.Read(out var bytesRead, num, global::System.Span<byte>.op_Implicit(array)).ThrowIfFailure();
				if (bytesRead == 0L)
				{
					break;
				}
				dest.Write(num, global::System.Span<byte>.op_Implicit(MemoryExtensions.AsSpan<byte>(array, 0, (int)bytesRead))).ThrowIfFailure();
				num += bytesRead;
				logger?.ReportAdd(bytesRead);
			}
		}
		finally
		{
			ArrayPool<byte>.Shared.Return(array, false);
			logger?.SetTotal(0L);
		}
	}

	public static IStorage AsStorage(this IFile file)
	{
		return new FileStorage(file);
	}

	public static Stream AsStream(this IFile file)
	{
		return (Stream)(object)new NxFileStream(file, leaveOpen: true);
	}

	public static Stream AsStream(this IFile file, OpenMode mode, bool keepOpen)
	{
		return (Stream)(object)new NxFileStream(file, mode, keepOpen);
	}

	public static IFile AsIFile(this Stream stream, OpenMode mode)
	{
		return new StreamFile(stream, mode);
	}

	public static int GetEntryCount(this IFileSystem fs, OpenDirectoryMode mode)
	{
		return fs.GetEntryCountRecursive("/", mode);
	}

	public static int GetEntryCountRecursive(this IFileSystem fs, string path, OpenDirectoryMode mode)
	{
		int num = 0;
		global::System.Collections.Generic.IEnumerator<DirectoryEntryEx> enumerator = fs.EnumerateEntries(path, "*").GetEnumerator();
		try
		{
			while (((global::System.Collections.IEnumerator)enumerator).MoveNext())
			{
				DirectoryEntryEx current = enumerator.Current;
				if ((current.Type == DirectoryEntryType.Directory && (mode & OpenDirectoryMode.Directory) != 0) || (current.Type == DirectoryEntryType.File && (mode & OpenDirectoryMode.File) != 0))
				{
					num++;
				}
			}
			return num;
		}
		finally
		{
			((global::System.IDisposable)enumerator)?.Dispose();
		}
	}

	public static NxFileAttributes ToNxAttributes(this FileAttributes attributes)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		return (NxFileAttributes)((attributes >> 4) & 3);
	}

	public static FileAttributes ToFatAttributes(this NxFileAttributes attributes)
	{
		return (FileAttributes)((uint)(attributes & (NxFileAttributes.Directory | NxFileAttributes.Archive)) << 4);
	}

	public static FileAttributes ApplyNxAttributes(this FileAttributes attributes, NxFileAttributes nxAttributes)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		return (FileAttributes)((attributes & 0x30) | nxAttributes.ToFatAttributes());
	}

	public static void SetConcatenationFileAttribute(this IFileSystem fs, string path)
	{
		Path path2 = new Path();
		try
		{
			InitializeFromString(ref path2.Ref(), path).ThrowIfFailure();
			fs.QueryEntry(global::System.Span<byte>.Empty, global::System.Span<byte>.op_Implicit(global::System.Span<byte>.Empty), QueryId.SetConcatenationFileAttribute, ref path2);
		}
		finally
		{
			path2.Dispose();
		}
	}

	public static void CleanDirectoryRecursivelyGeneric(IFileSystem fileSystem, string path)
	{
		global::System.Collections.Generic.IEnumerator<DirectoryEntryEx> enumerator = fileSystem.EnumerateEntries(path, "*", SearchOptions.Default).GetEnumerator();
		try
		{
			while (((global::System.Collections.IEnumerator)enumerator).MoveNext())
			{
				DirectoryEntryEx current = enumerator.Current;
				string path2 = PathTools.Combine(path, current.Name);
				Path path3 = new Path();
				try
				{
					InitializeFromString(ref path3.Ref(), path2).ThrowIfFailure();
					if (current.Type == DirectoryEntryType.Directory)
					{
						CleanDirectoryRecursivelyGeneric(fileSystem, path2);
						fileSystem.DeleteDirectory(ref path3);
					}
					else if (current.Type == DirectoryEntryType.File)
					{
						fileSystem.DeleteFile(ref path3);
					}
				}
				finally
				{
					path3.Dispose();
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator)?.Dispose();
		}
	}

	public static Result Read(this IFile file, out long bytesRead, long offset, global::System.Span<byte> destination)
	{
		ReadOption option = ReadOption.None;
		return file.Read(out bytesRead, offset, destination, in option);
	}

	public static Result Write(this IFile file, long offset, global::System.ReadOnlySpan<byte> source)
	{
		WriteOption option = WriteOption.None;
		return file.Write(offset, source, in option);
	}

	public static bool DirectoryExists(this IFileSystem fs, string path)
	{
		if (fs.GetEntryType(out var entryType, path.ToU8Span()).IsSuccess())
		{
			return entryType == DirectoryEntryType.Directory;
		}
		return false;
	}

	public static bool FileExists(this IFileSystem fs, string path)
	{
		if (fs.GetEntryType(out var entryType, path.ToU8Span()).IsSuccess())
		{
			return entryType == DirectoryEntryType.File;
		}
		return false;
	}

	public static Result EnsureDirectoryExists(this IFileSystem fs, string path)
	{
		Path path2 = new Path();
		try
		{
			Result result = InitializeFromString(ref path2.Ref(), path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return LibHac.FsSystem.Utility.EnsureDirectory(fs, ref path2);
		}
		finally
		{
			path2.Dispose();
		}
	}

	public static Result CreateOrOverwriteFile(IFileSystem fileSystem, [In][RequiresLocation] ref Path path, long size, CreateFileOptions option = CreateFileOptions.None)
	{
		Result result = fileSystem.CreateFile(ref path, size, option);
		if (result.IsFailure())
		{
			if (!ResultFs.PathAlreadyExists.Includes(result))
			{
				return result;
			}
			result = fileSystem.DeleteFile(ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = fileSystem.CreateFile(ref path, size, option);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		return Result.Success;
	}

	private static Result InitializeFromString(ref Path outPath, string path)
	{
		global::System.ReadOnlySpan<byte> path2 = StringUtils.StringToUtf8(path);
		Result result = outPath.Initialize(path2);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		PathFlags flags = default(PathFlags);
		flags.AllowEmptyPath();
		outPath.Normalize(flags);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}
}
