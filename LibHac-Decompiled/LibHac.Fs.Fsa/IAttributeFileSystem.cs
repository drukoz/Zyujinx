using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LibHac.Fs.Fsa;

public abstract class IAttributeFileSystem : IFileSystem
{
	public Result CreateDirectory([In][RequiresLocation] ref Path path, NxFileAttributes archiveAttribute)
	{
		return DoCreateDirectory(ref path, archiveAttribute);
	}

	public Result GetFileAttributes(out NxFileAttributes attributes, [In][RequiresLocation] ref Path path)
	{
		return DoGetFileAttributes(out attributes, ref path);
	}

	public Result SetFileAttributes([In][RequiresLocation] ref Path path, NxFileAttributes attributes)
	{
		return DoSetFileAttributes(ref path, attributes);
	}

	public Result GetFileSize(out long fileSize, [In][RequiresLocation] ref Path path)
	{
		return DoGetFileSize(out fileSize, ref path);
	}

	protected abstract Result DoCreateDirectory([In][RequiresLocation] ref Path path, NxFileAttributes archiveAttribute);

	protected abstract Result DoGetFileAttributes(out NxFileAttributes attributes, [In][RequiresLocation] ref Path path);

	protected abstract Result DoSetFileAttributes([In][RequiresLocation] ref Path path, NxFileAttributes attributes);

	protected abstract Result DoGetFileSize(out long fileSize, [In][RequiresLocation] ref Path path);
}
