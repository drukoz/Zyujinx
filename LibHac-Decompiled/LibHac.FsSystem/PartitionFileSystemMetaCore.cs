using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Crypto;
using LibHac.Diag;
using LibHac.Fs;
using LibHac.Mem;
using LibHac.Util;

namespace LibHac.FsSystem;

/// <summary>
/// Reads the metadata from a <see cref="T:LibHac.FsSystem.PartitionFileSystemCore`4" />.
/// The metadata has three sections: A single struct of type <typeparamref name="TFormat" />, a table of
/// <typeparamref name="TEntry" /> structs containing info on each file, and a table of the names of all the files.
/// </summary>
/// <typeparam name="TFormat">A traits class that provides values used to read and build the metadata.</typeparam>
/// <typeparam name="THeader">The type of the header at the beginning of the metadata.</typeparam>
/// <typeparam name="TEntry">The type of the entries in the file table in the metadata.</typeparam>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
public class PartitionFileSystemMetaCore<TFormat, THeader, TEntry> : global::System.IDisposable where TFormat : IPartitionFileSystemFormat where THeader : unmanaged, IPartitionFileSystemHeader where TEntry : unmanaged, IPartitionFileSystemEntry
{
	protected bool IsInitialized;

	protected BufferSegment HeaderBuffer;

	protected BufferSegment EntryBuffer;

	protected BufferSegment NameTableBuffer;

	protected long MetaDataSize;

	protected MemoryResource Allocator;

	protected Buffer MetaDataBuffer;

	private ref readonly THeader Header => ref MemoryMarshal.GetReference<THeader>(HeaderBuffer.GetSpan<THeader>());

	private global::System.ReadOnlySpan<TEntry> Entries => global::System.Span<_003F>.op_Implicit((global::System.Span<_003F>)EntryBuffer.GetSpan<TEntry>());

	private global::System.ReadOnlySpan<byte> NameTable => global::System.Span<byte>.op_Implicit(NameTableBuffer.Span);

	public PartitionFileSystemMetaCore()
	{
		IsInitialized = false;
		MetaDataSize = 0L;
		Allocator = null;
		MetaDataBuffer = default(Buffer);
	}

	public virtual void Dispose()
	{
		DeallocateBuffer();
	}

	protected void DeallocateBuffer()
	{
		if (!MetaDataBuffer.IsNull)
		{
			Allocator.Deallocate(ref MetaDataBuffer);
		}
	}

	public Result Initialize(IStorage baseStorage, Buffer metaBuffer, int metaDataSize)
	{
		if (metaBuffer.Length < metaDataSize)
		{
			return ResultFs.InvalidSize.Log();
		}
		global::System.Span<byte> destination = metaBuffer.Span.Slice(0, metaDataSize);
		if (metaDataSize < global::System.Runtime.CompilerServices.Unsafe.SizeOf<THeader>())
		{
			return ResultFs.InvalidSize.Log();
		}
		Result result = baseStorage.Read(0L, destination);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		HeaderBuffer = metaBuffer.GetSegment(0, global::System.Runtime.CompilerServices.Unsafe.SizeOf<THeader>());
		global::System.Span<byte> span = HeaderBuffer.Span;
		ref THeader reference = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, THeader>(ref MemoryMarshal.GetReference<byte>(span));
		if (!CryptoUtil.IsSameBytes(global::System.Span<byte>.op_Implicit(span), TFormat.VersionSignature, TFormat.VersionSignature.Length))
		{
			return ResultFs.PartitionSignatureVerificationFailed.Log();
		}
		result = QueryMetaDataSize(out MetaDataSize, in reference);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		THeader val = reference;
		int num = val.EntryCount * global::System.Runtime.CompilerServices.Unsafe.SizeOf<TEntry>();
		int num2 = global::System.Runtime.CompilerServices.Unsafe.SizeOf<THeader>() + num;
		val = reference;
		if (metaDataSize < num2 + val.NameTableSize)
		{
			return ResultFs.InvalidSize.Log();
		}
		EntryBuffer = metaBuffer.GetSegment(global::System.Runtime.CompilerServices.Unsafe.SizeOf<THeader>(), num);
		int start = global::System.Runtime.CompilerServices.Unsafe.SizeOf<THeader>() + num;
		val = reference;
		NameTableBuffer = metaBuffer.GetSegment(start, val.NameTableSize);
		int num3 = global::System.Runtime.CompilerServices.Unsafe.SizeOf<THeader>();
		val = reference;
		global::System.Span<byte> destination2 = destination.Slice(num3, num + val.NameTableSize);
		result = baseStorage.Read(global::System.Runtime.CompilerServices.Unsafe.SizeOf<THeader>(), destination2);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		IsInitialized = true;
		return Result.Success;
	}

	public Result Initialize(IStorage baseStorage, MemoryResource allocator)
	{
		Result result = QueryMetaDataSize(out MetaDataSize, baseStorage);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		DeallocateBuffer();
		Allocator = allocator;
		MetaDataBuffer = Allocator.Allocate(MetaDataSize);
		if (MetaDataBuffer.IsNull)
		{
			return ResultFs.AllocationMemoryFailedInPartitionFileSystemMetaA.Log();
		}
		result = Initialize(baseStorage, MetaDataBuffer, (int)MetaDataSize);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	/// <summary>
	/// Queries the size of the metadata by reading the metadata header from the provided storage
	/// </summary>
	/// <param name="outSize">If the operation returns successfully, contains the size of the metadata.</param>
	/// <param name="storage">The <see cref="T:LibHac.Fs.IStorage" /> containing the metadata.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.FsSystem.IPartitionFileSystemFormat.ResultSignatureVerificationFailed" />: The header doesn't have
	/// the correct file signature.</returns>
	public static Result QueryMetaDataSize(out long outSize, IStorage storage)
	{
		UnsafeHelpers.SkipParamInit<long>(out outSize);
		THeader reference = default(THeader);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<THeader>(ref reference);
		Result result = storage.Read(0L, SpanHelpers.AsByteSpan(ref reference));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = QueryMetaDataSize(out outSize, in reference);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	/// <summary>
	/// Queries the size of the metadata with the provided header.
	/// </summary>
	/// <param name="outSize">If the operation returns successfully, contains the size of the metadata.</param>
	/// <param name="header">The metadata header.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.FsSystem.IPartitionFileSystemFormat.ResultSignatureVerificationFailed" />: The header doesn't have
	/// the correct file signature.</returns>
	protected static Result QueryMetaDataSize(out long outSize, in THeader header)
	{
		UnsafeHelpers.SkipParamInit<long>(out outSize);
		if (!CryptoUtil.IsSameBytes(SpanHelpers.AsReadOnlyByteSpan(ref header), TFormat.VersionSignature, TFormat.VersionSignature.Length))
		{
			return TFormat.ResultSignatureVerificationFailed.Log();
		}
		int num = global::System.Runtime.CompilerServices.Unsafe.SizeOf<THeader>();
		THeader val = header;
		int num2 = num + val.EntryCount * global::System.Runtime.CompilerServices.Unsafe.SizeOf<TEntry>();
		val = header;
		outSize = num2 + val.NameTableSize;
		return Result.Success;
	}

	/// <summary>
	/// Returns the size of the meta data header.
	/// </summary>
	/// <returns>The size of <typeparamref name="THeader" />.</returns>
	public static int GetHeaderSize()
	{
		return global::System.Runtime.CompilerServices.Unsafe.SizeOf<THeader>();
	}

	public int GetMetaDataSize()
	{
		return (int)MetaDataSize;
	}

	public unsafe int GetEntryIndex(U8Span entryName)
	{
		if (!IsInitialized)
		{
			return Result.ConvertResultToReturnType<int>(ResultFs.PreconditionViolation.Value);
		}
		ref readonly THeader header = ref Header;
		global::System.ReadOnlySpan<TEntry> entries = Entries;
		global::System.ReadOnlySpan<byte> nameTable = NameTable;
		int num = 0;
		while (true)
		{
			int num2 = num;
			THeader val = header;
			if (num2 >= val.EntryCount)
			{
				break;
			}
			TEntry val2 = *(TEntry*)(*(global::System.ReadOnlySpan<_003F>*)(&entries))[num];
			int nameOffset = val2.NameOffset;
			val = header;
			if (nameOffset >= val.NameTableSize)
			{
				return Result.ConvertResultToReturnType<int>(ResultFs.InvalidPartitionEntryOffset.Value);
			}
			val = header;
			int nameTableSize = val.NameTableSize;
			val2 = *(TEntry*)(*(global::System.ReadOnlySpan<_003F>*)(&entries))[num];
			int maxLen = nameTableSize - val2.NameOffset;
			val2 = *(TEntry*)(*(global::System.ReadOnlySpan<_003F>*)(&entries))[num];
			if (StringUtils.Compare(nameTable.Slice(val2.NameOffset), entryName, maxLen) == 0)
			{
				return num;
			}
			num++;
		}
		return -1;
	}

	public ref readonly TEntry GetEntry(int entryIndex)
	{
		Abort.DoAbortUnless(IsInitialized, ResultFs.PreconditionViolation.Value);
		int condition;
		if (entryIndex >= 0)
		{
			THeader header = Header;
			condition = ((entryIndex < header.EntryCount) ? 1 : 0);
		}
		else
		{
			condition = 0;
		}
		Abort.DoAbortUnless((byte)condition != 0, ResultFs.PreconditionViolation.Value);
		return ((global::System.ReadOnlySpan<_003F>)Entries)[entryIndex];
	}

	public int GetEntryCount()
	{
		if (!IsInitialized)
		{
			return Result.ConvertResultToReturnType<int>(ResultFs.PreconditionViolation.Value);
		}
		THeader header = Header;
		return header.EntryCount;
	}

	public U8Span GetEntryName(int entryIndex)
	{
		Abort.DoAbortUnless(IsInitialized, ResultFs.PreconditionViolation.Value);
		THeader header = Header;
		Abort.DoAbortUnless(entryIndex < header.EntryCount, ResultFs.PreconditionViolation.Value);
		global::System.ReadOnlySpan<byte> nameTable = NameTable;
		TEntry entry = GetEntry(entryIndex);
		return new U8Span(nameTable.Slice(entry.NameOffset));
	}
}
