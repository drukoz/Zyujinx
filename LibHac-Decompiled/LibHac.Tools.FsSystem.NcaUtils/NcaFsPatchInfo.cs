using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LibHac.Tools.FsSystem.NcaUtils;

public struct NcaFsPatchInfo
{
	[StructLayout(2)]
	private struct PatchInfoStruct
	{
		[FieldOffset(0)]
		public long RelocationTreeOffset;

		[FieldOffset(8)]
		public long RelocationTreeSize;

		[FieldOffset(32)]
		public long EncryptionTreeOffset;

		[FieldOffset(40)]
		public long EncryptionTreeSize;
	}

	private readonly global::System.Memory<byte> _data;

	private ref PatchInfoStruct Data => ref global::System.Runtime.CompilerServices.Unsafe.As<byte, PatchInfoStruct>(ref _data.Span[0]);

	public long RelocationTreeOffset
	{
		get
		{
			return Data.RelocationTreeOffset;
		}
		set
		{
			Data.RelocationTreeOffset = value;
		}
	}

	public long RelocationTreeSize
	{
		get
		{
			return Data.RelocationTreeSize;
		}
		set
		{
			Data.RelocationTreeSize = value;
		}
	}

	public long EncryptionTreeOffset
	{
		get
		{
			return Data.EncryptionTreeOffset;
		}
		set
		{
			Data.EncryptionTreeOffset = value;
		}
	}

	public long EncryptionTreeSize
	{
		get
		{
			return Data.EncryptionTreeSize;
		}
		set
		{
			Data.EncryptionTreeSize = value;
		}
	}

	public global::System.Span<byte> RelocationTreeHeader => _data.Span.Slice(16, 16);

	public global::System.Span<byte> EncryptionTreeHeader => _data.Span.Slice(48, 16);

	public NcaFsPatchInfo(global::System.Memory<byte> data)
	{
		_data = data;
	}
}
