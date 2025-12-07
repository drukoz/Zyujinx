using System.Runtime.InteropServices;

namespace LibHac.Tools.FsSystem.Save;

[StructLayout(0, Pack = 1, Size = 20)]
public struct SaveFileInfo
{
	public int StartBlock;

	public long Length;

	public long Reserved;
}
