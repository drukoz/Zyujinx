using System.Runtime.InteropServices;

namespace LibHac.Ncm;

[StructLayout(0, Pack = 1, Size = 24)]
public struct ContentInfo
{
	public ContentId contentId;

	public uint size1;

	public ushort size2;

	private ContentType contentType;

	private byte IdOffset;
}
