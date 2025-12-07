using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LibHac.Bcat;

public struct DeliveryCacheDirectoryEntry
{
	public FileName Name;

	public long Size;

	public Digest Digest;

	public DeliveryCacheDirectoryEntry([In][RequiresLocation] ref FileName name, long size, [In][RequiresLocation] ref Digest digest)
	{
		Name = name;
		Size = size;
		Digest = digest;
	}
}
