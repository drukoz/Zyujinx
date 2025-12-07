using System.Runtime.InteropServices;

namespace LibHac.FsSrv.Impl;

[StructLayout(0, Pack = 4)]
internal struct AccessControlDescriptor
{
	public byte Version;

	public byte ContentOwnerIdCount;

	public byte SaveDataOwnerIdCount;

	public ulong AccessFlags;

	public ulong ContentOwnerIdMin;

	public ulong ContentOwnerIdMax;

	public ulong SaveDataOwnerIdMin;

	public ulong SaveDataOwnerIdMax;
}
