using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;

namespace LibHac.Boot;

public struct Package1MetaData
{
	public uint LoaderHash;

	public uint SecureMonitorHash;

	public uint BootloaderHash;

	public uint Reserved;

	private Array14<byte> _buildDate;

	public byte KeyGeneration;

	public byte Version;

	[UnscopedRef]
	public U8Span BuildDate => new U8Span(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array14<byte>, byte>(in _buildDate, 14));

	[UnscopedRef]
	public global::System.ReadOnlySpan<byte> Iv => global::System.Span<byte>.op_Implicit(SpanHelpers.CreateSpan(ref MemoryMarshal.GetReference<byte>(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array14<byte>, byte>(ref _buildDate, 14)), 16));
}
