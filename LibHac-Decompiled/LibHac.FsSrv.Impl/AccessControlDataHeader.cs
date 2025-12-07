using System.Runtime.InteropServices;

namespace LibHac.FsSrv.Impl;

[StructLayout(0, Pack = 4)]
internal struct AccessControlDataHeader
{
	public byte Version;

	public ulong AccessFlags;

	public int ContentOwnerInfoOffset;

	public int ContentOwnerInfoSize;

	public int SaveDataOwnerInfoOffset;

	public int SaveDataOwnerInfoSize;
}
