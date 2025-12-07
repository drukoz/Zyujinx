using LibHac.Common;
using LibHac.Fs.Fsa;

namespace LibHac.FsSystem;

/// <summary>
/// Wraps an <see cref="T:LibHac.Fs.Fsa.IDirectory" />, converting its returned <see cref="T:LibHac.Result" />s
/// to save-data-specific <see cref="T:LibHac.Result" />s.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class SaveDataResultConvertDirectory : IResultConvertDirectory
{
	private bool _isReconstructible;

	public SaveDataResultConvertDirectory(ref UniqueRef<IDirectory> baseDirectory, bool isReconstructible)
		: base(ref baseDirectory)
	{
		_isReconstructible = isReconstructible;
	}

	protected override Result ConvertResult(Result result)
	{
		return SaveDataResultConverter.ConvertSaveDataFsResult(result, _isReconstructible).Ret();
	}
}
