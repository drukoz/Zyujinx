using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Diag;

namespace LibHac.Kvdb;

[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
internal ref struct KeyValueArchiveBufferWriter
{
	private global::System.Span<byte> _buffer;

	private int _offset;

	public KeyValueArchiveBufferWriter(global::System.Span<byte> buffer)
	{
		_buffer = buffer;
		_offset = 0;
	}

	private void Write([ScopedRef] global::System.ReadOnlySpan<byte> source)
	{
		Abort.DoAbortUnless(_offset + source.Length <= _buffer.Length && _offset + source.Length > _offset);
		source.CopyTo(_buffer.Slice(_offset));
		_offset += source.Length;
	}

	public void WriteHeader(int entryCount)
	{
		KeyValueArchiveHeader reference = new KeyValueArchiveHeader(entryCount);
		Write(global::System.Span<byte>.op_Implicit(SpanHelpers.AsByteSpan(ref reference)));
	}

	public void WriteEntry([ScopedRef] global::System.ReadOnlySpan<byte> key, [ScopedRef] global::System.ReadOnlySpan<byte> value)
	{
		KeyValueArchiveEntryHeader reference = new KeyValueArchiveEntryHeader(key.Length, value.Length);
		Write(global::System.Span<byte>.op_Implicit(SpanHelpers.AsByteSpan(ref reference)));
		Write(key);
		Write(value);
	}
}
