using System;
using System.Runtime.CompilerServices;

namespace LibHac.Loader;

[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
public ref struct Npdm
{
	[IsReadOnly]
	public ref Meta Meta;

	[IsReadOnly]
	public ref AcidHeaderData Acid;

	[IsReadOnly]
	public ref AciHeader Aci;

	public global::System.ReadOnlySpan<byte> FsAccessControlDescriptor;

	public global::System.ReadOnlySpan<byte> ServiceAccessControlDescriptor;

	public global::System.ReadOnlySpan<byte> KernelCapabilityDescriptor;

	public global::System.ReadOnlySpan<byte> FsAccessControlData;

	public global::System.ReadOnlySpan<byte> ServiceAccessControlData;

	public global::System.ReadOnlySpan<byte> KernelCapabilityData;
}
