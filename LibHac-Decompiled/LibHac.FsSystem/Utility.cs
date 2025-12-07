using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.FsSystem;

/// <summary>
/// Various utility functions used by the <see cref="N:LibHac.FsSystem" /> namespace.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
internal static class Utility
{
	public delegate Result FsIterationTask([In][RequiresLocation] ref Path path, in DirectoryEntry entry, ref FsIterationTaskClosure closure);

	/// <summary>
	/// Used to pass various ref structs to an <see cref="T:LibHac.FsSystem.Utility.FsIterationTask" />.
	/// </summary>
	/// <remarks>
	/// C# does not allow closures over byref-like types. This struct is used as a sort of manual imitation of a closure struct.
	/// It contains various fields that can used if needed to pass references to <see cref="T:LibHac.FsSystem.Utility.FsIterationTask" /> methods.
	/// The main shortcomings are that every type that might possibly be passed must have a field in the struct.
	/// The struct must also be manually passed through the <see cref="M:LibHac.FsSystem.Utility.IterateDirectoryRecursively(LibHac.Fs.Fsa.IFileSystem,LibHac.Fs.Path@,LibHac.Fs.DirectoryEntry@,LibHac.FsSystem.Utility.FsIterationTask,LibHac.FsSystem.Utility.FsIterationTask,LibHac.FsSystem.Utility.FsIterationTask,LibHac.FsSystem.Utility.FsIterationTaskClosure@)" /> method.
	/// And because ref fields to ref structs aren't as thing as of C# 11, some ref structs may have to be copied into the closure struct. 
	/// </remarks>
	[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
	[CompilerFeatureRequired("RefStructs")]
	[NonCopyable]
	public ref struct FsIterationTaskClosure
	{
		public global::System.Span<byte> Buffer;

		public Path DestinationPathBuffer;

		public IFileSystem SourceFileSystem;

		public IFileSystem DestFileSystem;
	}

	private static global::System.ReadOnlySpan<byte> RootPath => (global::System.ReadOnlySpan<byte>)new byte[1] { 47 };

	private static Result IterateDirectoryRecursivelyInternal(IFileSystem fs, ref Path workPath, ref DirectoryEntry dirEntry, FsIterationTask onEnterDir, FsIterationTask onExitDir, FsIterationTask onFile, ref FsIterationTaskClosure closure)
	{
		using UniqueRef<IDirectory> uniqueRef = default(UniqueRef<IDirectory>);
		Result result = fs.OpenDirectory(ref uniqueRef.Ref, ref workPath, OpenDirectoryMode.All);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		while (true)
		{
			result = uniqueRef.Get.Read(out var entriesRead, SpanHelpers.AsSpan(ref dirEntry));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (entriesRead == 0L)
			{
				break;
			}
			workPath.AppendChild(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array769<byte>, byte>(in dirEntry.Name, 769));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (dirEntry.Type == DirectoryEntryType.Directory)
			{
				result = onEnterDir(ref workPath, in dirEntry, ref closure);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = IterateDirectoryRecursivelyInternal(fs, ref workPath, ref dirEntry, onEnterDir, onExitDir, onFile, ref closure);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = onExitDir(ref workPath, in dirEntry, ref closure);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			else
			{
				result = onFile(ref workPath, in dirEntry, ref closure);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			result = workPath.RemoveChild();
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		return Result.Success;
	}

	private static Result CleanupDirectoryRecursivelyInternal(IFileSystem fs, ref Path workPath, ref DirectoryEntry dirEntry, FsIterationTask onEnterDir, FsIterationTask onExitDir, FsIterationTask onFile, ref FsIterationTaskClosure closure)
	{
		using UniqueRef<IDirectory> uniqueRef = default(UniqueRef<IDirectory>);
		while (true)
		{
			Result result = fs.OpenDirectory(ref uniqueRef.Ref, ref workPath, OpenDirectoryMode.All);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = uniqueRef.Get.Read(out var entriesRead, SpanHelpers.AsSpan(ref dirEntry));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			uniqueRef.Reset();
			if (entriesRead == 0L)
			{
				break;
			}
			result = workPath.AppendChild(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array769<byte>, byte>(in dirEntry.Name, 769));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (dirEntry.Type == DirectoryEntryType.Directory)
			{
				result = onEnterDir(ref workPath, in dirEntry, ref closure);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = CleanupDirectoryRecursivelyInternal(fs, ref workPath, ref dirEntry, onEnterDir, onExitDir, onFile, ref closure);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = onExitDir(ref workPath, in dirEntry, ref closure);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			else
			{
				result = onFile(ref workPath, in dirEntry, ref closure);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			result = workPath.RemoveChild();
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		return Result.Success;
	}

	public static Result IterateDirectoryRecursively(IFileSystem fs, [In][RequiresLocation] ref Path rootPath, ref DirectoryEntry dirEntry, FsIterationTask onEnterDir, FsIterationTask onExitDir, FsIterationTask onFile, ref FsIterationTaskClosure closure)
	{
		Path path = new Path();
		try
		{
			Result result = path.Initialize(ref rootPath);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = IterateDirectoryRecursivelyInternal(fs, ref path.Ref(), ref dirEntry, onEnterDir, onExitDir, onFile, ref closure);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			path.Dispose();
		}
	}

	public static Result CleanupDirectoryRecursively(IFileSystem fs, [In][RequiresLocation] ref Path rootPath, ref DirectoryEntry dirEntry, FsIterationTask onEnterDir, FsIterationTask onExitDir, FsIterationTask onFile, ref FsIterationTaskClosure closure)
	{
		Path path = new Path();
		try
		{
			Result result = path.Initialize(ref rootPath);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return CleanupDirectoryRecursivelyInternal(fs, ref path.Ref(), ref dirEntry, onEnterDir, onExitDir, onFile, ref closure);
		}
		finally
		{
			path.Dispose();
		}
	}

	public static Result CopyFile(IFileSystem destFileSystem, IFileSystem sourceFileSystem, [In][RequiresLocation] ref Path destPath, [In][RequiresLocation] ref Path sourcePath, global::System.Span<byte> workBuffer)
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
		using UniqueRef<IFile> uniqueRef2 = default(UniqueRef<IFile>);
		result = destFileSystem.CreateFile(ref destPath, size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = destFileSystem.OpenFile(ref uniqueRef2.Ref, ref destPath, OpenMode.Write);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		long num = size;
		long num2 = 0L;
		while (num > 0)
		{
			IFile get = uniqueRef.Get;
			long offset = num2;
			global::System.Span<byte> destination = workBuffer;
			ReadOption option = ReadOption.None;
			result = get.Read(out var bytesRead, offset, destination, in option);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			IFile get2 = uniqueRef2.Get;
			long offset2 = num2;
			global::System.ReadOnlySpan<byte> source = global::System.Span<byte>.op_Implicit(workBuffer.Slice(0, (int)bytesRead));
			WriteOption option2 = WriteOption.None;
			result = get2.Write(offset2, source, in option2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			num -= bytesRead;
			num2 += bytesRead;
		}
		return Result.Success;
	}

	public static Result CopyDirectoryRecursively(IFileSystem destinationFileSystem, IFileSystem sourceFileSystem, [In][RequiresLocation] ref Path destinationPath, [In][RequiresLocation] ref Path sourcePath, ref DirectoryEntry dirEntry, global::System.Span<byte> workBuffer)
	{
		FsIterationTaskClosure closure2 = default(FsIterationTaskClosure);
		closure2.Buffer = workBuffer;
		closure2.SourceFileSystem = sourceFileSystem;
		closure2.DestFileSystem = destinationFileSystem;
		Result result = closure2.DestinationPathBuffer.Initialize(ref destinationPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = IterateDirectoryRecursively(sourceFileSystem, ref sourcePath, ref dirEntry, OnEnterDir, OnExitDir, OnFile, ref closure2);
		closure2.DestinationPathBuffer.Dispose();
		return result;
		[CompilerGenerated]
		static Result OnEnterDir([In][RequiresLocation] ref Path path, in DirectoryEntry entry, ref FsIterationTaskClosure closure)
		{
			Result result3 = closure.DestinationPathBuffer.AppendChild(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array769<byte>, byte>(in entry.Name, 769));
			if (result3.IsFailure())
			{
				return result3.Miss();
			}
			return closure.SourceFileSystem.CreateDirectory(ref closure.DestinationPathBuffer);
		}
		[CompilerGenerated]
		static Result OnExitDir([In][RequiresLocation] ref Path path, in DirectoryEntry entry, ref FsIterationTaskClosure closure)
		{
			return closure.DestinationPathBuffer.RemoveChild();
		}
		[CompilerGenerated]
		static Result OnFile([In][RequiresLocation] ref Path path, in DirectoryEntry entry, ref FsIterationTaskClosure closure)
		{
			Result result2 = closure.DestinationPathBuffer.AppendChild(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array769<byte>, byte>(in entry.Name, 769));
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			result2 = CopyFile(closure.DestFileSystem, closure.SourceFileSystem, ref closure.DestinationPathBuffer, ref path, closure.Buffer);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			return closure.DestinationPathBuffer.RemoveChild();
		}
	}

	public static Result CopyDirectoryRecursively(IFileSystem fileSystem, [In][RequiresLocation] ref Path destinationPath, [In][RequiresLocation] ref Path sourcePath, ref DirectoryEntry dirEntry, global::System.Span<byte> workBuffer)
	{
		FsIterationTaskClosure closure2 = default(FsIterationTaskClosure);
		closure2.Buffer = workBuffer;
		closure2.SourceFileSystem = fileSystem;
		Result result = closure2.DestinationPathBuffer.Initialize(ref destinationPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = IterateDirectoryRecursively(fileSystem, ref sourcePath, ref dirEntry, OnEnterDir, OnExitDir, OnFile, ref closure2);
		closure2.DestinationPathBuffer.Dispose();
		return result;
		[CompilerGenerated]
		static Result OnEnterDir([In][RequiresLocation] ref Path path, in DirectoryEntry entry, ref FsIterationTaskClosure closure)
		{
			Result result3 = closure.DestinationPathBuffer.AppendChild(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array769<byte>, byte>(in entry.Name, 769));
			if (result3.IsFailure())
			{
				return result3.Miss();
			}
			return closure.SourceFileSystem.CreateDirectory(ref closure.DestinationPathBuffer);
		}
		[CompilerGenerated]
		static Result OnExitDir([In][RequiresLocation] ref Path path, in DirectoryEntry entry, ref FsIterationTaskClosure closure)
		{
			return closure.DestinationPathBuffer.RemoveChild();
		}
		[CompilerGenerated]
		static Result OnFile([In][RequiresLocation] ref Path path, in DirectoryEntry entry, ref FsIterationTaskClosure closure)
		{
			Result result2 = closure.DestinationPathBuffer.AppendChild(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array769<byte>, byte>(in entry.Name, 769));
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			result2 = CopyFile(closure.SourceFileSystem, closure.SourceFileSystem, ref closure.DestinationPathBuffer, ref path, closure.Buffer);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			return closure.DestinationPathBuffer.RemoveChild();
		}
	}

	public static Result VerifyDirectoryRecursively(IFileSystem fileSystem, global::System.Span<byte> workBuffer)
	{
		Path path2 = new Path();
		try
		{
			Result result = PathFunctions.SetUpFixedPath(ref path2.Ref(), RootPath);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			FsIterationTaskClosure closure2 = default(FsIterationTaskClosure);
			closure2.Buffer = workBuffer;
			closure2.SourceFileSystem = fileSystem;
			DirectoryEntry dirEntry = default(DirectoryEntry);
			return IterateDirectoryRecursively(fileSystem, ref path2, ref dirEntry, OnEnterAndExitDir, OnEnterAndExitDir, OnFile, ref closure2);
		}
		finally
		{
			path2.Dispose();
		}
		[CompilerGenerated]
		static Result OnEnterAndExitDir([In][RequiresLocation] ref Path path, in DirectoryEntry entry, ref FsIterationTaskClosure closure)
		{
			return Result.Success;
		}
		[CompilerGenerated]
		static Result OnFile([In][RequiresLocation] ref Path path, in DirectoryEntry entry, ref FsIterationTaskClosure closure)
		{
			using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
			Result result2 = closure.SourceFileSystem.OpenFile(ref uniqueRef.Ref, ref path, OpenMode.Read);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			long num = 0L;
			while (true)
			{
				IFile get = uniqueRef.Get;
				long offset = num;
				global::System.Span<byte> buffer = closure.Buffer;
				ReadOption option = ReadOption.None;
				result2 = get.Read(out var bytesRead, offset, buffer, in option);
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
				if (bytesRead < closure.Buffer.Length)
				{
					break;
				}
				num += bytesRead;
			}
			return Result.Success;
		}
	}

	private static Result EnsureDirectoryImpl(IFileSystem fileSystem, [In][RequiresLocation] ref Path path)
	{
		Path path2 = new Path();
		try
		{
			Result result = path2.Initialize(ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using DirectoryPathParser directoryPathParser = new DirectoryPathParser();
			result = directoryPathParser.Initialize(ref path2.Ref());
			if (result.IsFailure())
			{
				return result.Miss();
			}
			bool isFinished;
			do
			{
				result = fileSystem.GetEntryType(out var entryType, ref directoryPathParser.GetCurrentPath());
				if (!result.IsSuccess())
				{
					if (!ResultFs.PathNotFound.Includes(result))
					{
						return result;
					}
					result = fileSystem.CreateDirectory(ref directoryPathParser.GetCurrentPath());
					if (result.IsFailure() && !ResultFs.PathAlreadyExists.Includes(result))
					{
						return result;
					}
					result = fileSystem.GetEntryType(out entryType, ref directoryPathParser.GetCurrentPath());
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				if (entryType == DirectoryEntryType.File)
				{
					return ResultFs.PathAlreadyExists.Log();
				}
				result = directoryPathParser.ReadNext(out isFinished);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			while (!isFinished);
			return Result.Success;
		}
		finally
		{
			path2.Dispose();
		}
	}

	public static Result EnsureDirectory(IFileSystem fileSystem, [In][RequiresLocation] ref Path path)
	{
		Result entryType2 = fileSystem.GetEntryType(out var _, ref path);
		if (!entryType2.IsSuccess())
		{
			if (!ResultFs.PathNotFound.Includes(entryType2))
			{
				return entryType2;
			}
			entryType2 = EnsureDirectoryImpl(fileSystem, ref path);
			if (entryType2.IsFailure())
			{
				return entryType2.Miss();
			}
		}
		return Result.Success;
	}

	public static void AddCounter(global::System.Span<byte> counter, ulong value)
	{
		ulong num = value;
		byte b = 0;
		for (int i = 0; i < counter.Length; i++)
		{
			int num2 = counter[counter.Length - 1 - i] + (byte)num + b;
			b = (byte)(num2 >> 8);
			counter[counter.Length - 1 - i] = (byte)num2;
			num >>= 8;
			if (b == 0 && num == 0L)
			{
				break;
			}
		}
	}

	public static Result TryAcquireCountSemaphore(ref UniqueLock<SemaphoreAdapter> outUniqueLock, SemaphoreAdapter semaphore)
	{
		UniqueLock<SemaphoreAdapter> value = new UniqueLock<SemaphoreAdapter>(semaphore, default(DeferLock));
		try
		{
			if (!value.TryLock())
			{
				return ResultFs.OpenCountLimit.Log();
			}
			outUniqueLock.Set(ref LibHac.Os.UniqueLock.Ref(in value));
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)value).Dispose();
		}
	}

	public static Result MakeUniqueLockWithPin<T>(ref UniqueRef<IUniqueLock> outUniqueLock, SemaphoreAdapter semaphore, [In][RequiresLocation] ref SharedRef<T> objectToPin) where T : class, global::System.IDisposable
	{
		UniqueLock<SemaphoreAdapter> value = default(UniqueLock<SemaphoreAdapter>);
		try
		{
			Result result = TryAcquireCountSemaphore(ref LibHac.Os.UniqueLock.Ref(in value), semaphore);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			UniqueLockWithPin<T> value2 = new UniqueLockWithPin<T>(ref LibHac.Os.UniqueLock.Ref(in value), ref objectToPin);
			using UniqueRef<IUniqueLock> uniqueRef = new UniqueRef<IUniqueLock>(value2);
			outUniqueLock.Set(ref uniqueRef.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)value).Dispose();
		}
	}

	public static Result MakeUniqueLockWithPin<T>(ref UniqueRef<IUniqueLock> outUniqueLock, SemaphoreAdapter semaphore, int count, [In][RequiresLocation] ref SharedRef<T> objectToPin) where T : class, global::System.IDisposable
	{
		using UniqueRef<MultilockWithPin<T>> uniqueRef = new UniqueRef<MultilockWithPin<T>>(new MultilockWithPin<T>(ref objectToPin, semaphore));
		Result result = uniqueRef.Get.Lock(count);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outUniqueLock.Set(ref uniqueRef.Ref);
		return Result.Success;
	}

	public static Result MakeUniqueLockWithPin<T>(ref UniqueRef<IUniqueLock> outUniqueLock, ref UniqueRef<IUniqueLock> inLock, SemaphoreAdapter semaphore, int count, [In][RequiresLocation] ref SharedRef<T> objectToPin) where T : class, global::System.IDisposable
	{
		using UniqueRef<StageLockWithPin<T>> uniqueRef = new UniqueRef<StageLockWithPin<T>>(new StageLockWithPin<T>(ref inLock, ref objectToPin, semaphore));
		Result result = uniqueRef.Get.Lock(count);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outUniqueLock.Set(ref uniqueRef.Ref);
		return Result.Success;
	}

	private static void SubtractIfHasValue(ref int inOutValue, int count, bool hasValue)
	{
		if (hasValue)
		{
			inOutValue -= count;
			inOutValue = Math.Max(inOutValue, 0);
		}
	}

	private static ulong GetCodePointByteLength(byte firstUtf8CodeUnit)
	{
		if ((firstUtf8CodeUnit & 0x80) == 0)
		{
			return 1uL;
		}
		if ((firstUtf8CodeUnit & 0xE0) == 192)
		{
			return 2uL;
		}
		if ((firstUtf8CodeUnit & 0xF0) == 224)
		{
			return 3uL;
		}
		if ((firstUtf8CodeUnit & 0xF8) == 240)
		{
			return 4uL;
		}
		return 0uL;
	}

	public static void SubtractAllPathLengthMax(ref FileSystemAttribute attribute, int count)
	{
		SubtractIfHasValue(ref attribute.DirectoryPathLengthMax, count, attribute.DirectoryPathLengthMaxHasValue);
		SubtractIfHasValue(ref attribute.FilePathLengthMax, count, attribute.FilePathLengthMaxHasValue);
	}

	public unsafe static Result CountUtf16CharacterForUtf8String(out ulong outCount, global::System.ReadOnlySpan<byte> utf8String)
	{
		UnsafeHelpers.SkipParamInit<ulong>(out outCount);
		global::System.Span<byte> destinationChar = stackalloc byte[4];
		global::System.ReadOnlySpan<byte> source = utf8String;
		ulong num = 0uL;
		while (source.Length > 0 && *(bool*)source[0])
		{
			int num2 = ((GetCodePointByteLength(*(byte*)source[0]) < 4) ? 1 : 2);
			destinationChar.Clear();
			if (CharacterEncoding.PickOutCharacterFromUtf8String(destinationChar, ref source) != 0)
			{
				return ResultFs.InvalidPathFormat.Log();
			}
			num += (ulong)num2;
		}
		outCount = num;
		return Result.Success;
	}

	public static void SubtractAllUtf16CountMax(ref FileSystemAttribute attribute, int count)
	{
		SubtractIfHasValue(ref attribute.Utf16DirectoryPathLengthMax, count, attribute.Utf16DirectoryPathLengthMaxHasValue);
		SubtractIfHasValue(ref attribute.Utf16FilePathLengthMax, count, attribute.Utf16FilePathLengthMaxHasValue);
		SubtractIfHasValue(ref attribute.Utf16CreateDirectoryPathLengthMax, count, attribute.Utf16CreateDirectoryPathLengthMaxHasValue);
		SubtractIfHasValue(ref attribute.Utf16DeleteDirectoryPathLengthMax, count, attribute.Utf16DeleteDirectoryPathLengthMaxHasValue);
		SubtractIfHasValue(ref attribute.Utf16RenameSourceDirectoryPathLengthMax, count, attribute.Utf16RenameSourceDirectoryPathLengthMaxHasValue);
		SubtractIfHasValue(ref attribute.Utf16RenameDestinationDirectoryPathLengthMax, count, attribute.Utf16RenameDestinationDirectoryPathLengthMaxHasValue);
		SubtractIfHasValue(ref attribute.Utf16OpenDirectoryPathLengthMax, count, attribute.Utf16OpenDirectoryPathLengthMaxHasValue);
	}
}
