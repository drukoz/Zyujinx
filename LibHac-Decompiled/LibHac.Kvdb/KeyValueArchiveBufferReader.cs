using System;
using System.Runtime.CompilerServices;
using LibHac.Common;

namespace LibHac.Kvdb;

[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
internal ref struct KeyValueArchiveBufferReader
{
	private global::System.ReadOnlySpan<byte> _buffer;

	private int _offset;

	public KeyValueArchiveBufferReader(global::System.ReadOnlySpan<byte> buffer)
	{
		_buffer = buffer;
		_offset = 0;
	}

	public Result ReadEntryCount(out int count)
	{
		UnsafeHelpers.SkipParamInit<int>(out count);
		KeyValueArchiveHeader reference = default(KeyValueArchiveHeader);
		Result result = Read(SpanHelpers.AsByteSpan(ref reference));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (!reference.IsValid())
		{
			return ResultKvdb.InvalidKeyValue.Log();
		}
		count = reference.EntryCount;
		return Result.Success;
	}

	public Result GetKeyValueSize(out int keySize, out int valueSize)
	{
		UnsafeHelpers.SkipParamInit<int, int>(out keySize, out valueSize);
		KeyValueArchiveEntryHeader reference = default(KeyValueArchiveEntryHeader);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<KeyValueArchiveEntryHeader>(ref reference);
		Result result = Peek(SpanHelpers.AsByteSpan(ref reference));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (!reference.IsValid())
		{
			return ResultKvdb.InvalidKeyValue.Log();
		}
		keySize = reference.KeySize;
		valueSize = reference.ValueSize;
		return Result.Success;
	}

	public Result ReadKeyValue([ScopedRef] global::System.Span<byte> keyBuffer, [ScopedRef] global::System.Span<byte> valueBuffer)
	{
		KeyValueArchiveEntryHeader reference = default(KeyValueArchiveEntryHeader);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<KeyValueArchiveEntryHeader>(ref reference);
		Result result = Read(SpanHelpers.AsByteSpan(ref reference));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (!reference.IsValid())
		{
			return ResultKvdb.InvalidKeyValue.Log();
		}
		result = Read(keyBuffer);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = Read(valueBuffer);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	private Result Peek([ScopedRef] global::System.Span<byte> destBuffer)
	{
		if (_offset + destBuffer.Length > _buffer.Length || _offset + destBuffer.Length <= _offset)
		{
			return ResultKvdb.InvalidKeyValue.Log();
		}
		_buffer.Slice(_offset, destBuffer.Length).CopyTo(destBuffer);
		return Result.Success;
	}

	private Result Read([ScopedRef] global::System.Span<byte> destBuffer)
	{
		Result result = Peek(destBuffer);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		_offset += destBuffer.Length;
		return Result.Success;
	}
}
