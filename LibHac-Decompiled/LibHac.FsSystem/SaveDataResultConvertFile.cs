using LibHac.Common;
using LibHac.Fs.Fsa;

namespace LibHac.FsSystem;

/// <summary>
/// Wraps an <see cref="T:LibHac.Fs.Fsa.IFile" />, converting its returned <see cref="T:LibHac.Result" />s
/// to save-data-specific <see cref="T:LibHac.Result" />s.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class SaveDataResultConvertFile : IResultConvertFile
{
	private bool _isReconstructible;

	public SaveDataResultConvertFile(ref UniqueRef<IFile> baseFile, bool isReconstructible)
		: base(ref baseFile)
	{
		_isReconstructible = isReconstructible;
	}

	protected override Result ConvertResult(Result result)
	{
		return SaveDataResultConverter.ConvertSaveDataFsResult(result, _isReconstructible).Ret();
	}
}
