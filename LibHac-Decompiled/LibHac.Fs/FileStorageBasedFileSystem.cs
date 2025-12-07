using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs.Fsa;

namespace LibHac.Fs;

/// <summary>
/// Opens a file from an <see cref="T:LibHac.Fs.Fsa.IFileSystem" /> and allows interacting with it through an
/// <see cref="T:LibHac.Fs.IStorage" /> interface. The opened file will automatically be closed when the
/// <see cref="T:LibHac.Fs.FileStorageBasedFileSystem" /> is disposed.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0 (FS 14.1.0)</remarks>
public class FileStorageBasedFileSystem : FileStorage
{
	private SharedRef<IFileSystem> _baseFileSystem;

	private UniqueRef<IFile> _baseFile;

	public override void Dispose()
	{
		_baseFile.Destroy();
		_baseFileSystem.Destroy();
		base.Dispose();
	}

	/// <summary>
	/// Initializes this <see cref="T:LibHac.Fs.FileStorageBasedFileSystem" /> with the file at the specified path.
	/// </summary>
	/// <param name="baseFileSystem">The <see cref="T:LibHac.Fs.Fsa.IFileSystem" /> containing the file to open.</param>
	/// <param name="path">The full path of the file to open.</param>
	/// <param name="mode">Specifies the access permissions of the opened file.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PathNotFound" />: The specified path does not exist or is a directory.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.TargetLocked" />: When opening as <see cref="F:LibHac.Fs.OpenMode.Write" />,
	/// the file is already opened as <see cref="F:LibHac.Fs.OpenMode.Write" />.</returns>
	public Result Initialize([In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
		Result result = baseFileSystem.Get.OpenFile(ref uniqueRef.Ref, ref path, mode);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		SetFile(uniqueRef.Get);
		_baseFileSystem.SetByCopy(ref baseFileSystem);
		_baseFile.Set(ref uniqueRef.Ref);
		return Result.Success;
	}
}
