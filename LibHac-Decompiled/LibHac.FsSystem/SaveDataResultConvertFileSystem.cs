using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSystem;

/// <summary>
/// Wraps an <see cref="T:LibHac.FsSystem.ISaveDataFileSystem" />, converting its returned <see cref="T:LibHac.Result" />s
/// to save-data-specific <see cref="T:LibHac.Result" />s.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class SaveDataResultConvertFileSystem : IResultConvertFileSystem<ISaveDataFileSystem>
{
	private bool _isReconstructible;

	public SaveDataResultConvertFileSystem([In][RequiresLocation] ref SharedRef<ISaveDataFileSystem> baseFileSystem, bool isReconstructible)
		: base(ref baseFileSystem)
	{
		_isReconstructible = isReconstructible;
	}

	public override Result WriteExtraData(in SaveDataExtraData extraData)
	{
		return SaveDataResultConverter.ConvertSaveDataFsResult(GetFileSystem().WriteExtraData(in extraData), _isReconstructible).Ret();
	}

	public override Result CommitExtraData(bool updateTimeStamp)
	{
		return SaveDataResultConverter.ConvertSaveDataFsResult(GetFileSystem().CommitExtraData(updateTimeStamp), _isReconstructible).Ret();
	}

	public override Result ReadExtraData(out SaveDataExtraData extraData)
	{
		return SaveDataResultConverter.ConvertSaveDataFsResult(GetFileSystem().ReadExtraData(out extraData), _isReconstructible).Ret();
	}

	public override Result RollbackOnlyModified()
	{
		return SaveDataResultConverter.ConvertSaveDataFsResult(GetFileSystem().RollbackOnlyModified(), _isReconstructible).Ret();
	}

	protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
		Result result = ConvertResult(GetFileSystem().OpenFile(ref uniqueRef.Ref, ref path, mode));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using UniqueRef<SaveDataResultConvertFile> uniqueRef2 = new UniqueRef<SaveDataResultConvertFile>(new SaveDataResultConvertFile(ref uniqueRef.Ref, _isReconstructible));
		outFile.Set(ref uniqueRef2.Ref);
		return Result.Success;
	}

	protected override Result DoOpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
	{
		using UniqueRef<IDirectory> uniqueRef = default(UniqueRef<IDirectory>);
		Result result = ConvertResult(GetFileSystem().OpenDirectory(ref uniqueRef.Ref, ref path, mode));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using UniqueRef<SaveDataResultConvertDirectory> uniqueRef2 = new UniqueRef<SaveDataResultConvertDirectory>(new SaveDataResultConvertDirectory(ref uniqueRef.Ref, _isReconstructible));
		outDirectory.Set(ref uniqueRef2.Ref);
		return Result.Success;
	}

	protected override Result ConvertResult(Result result)
	{
		return SaveDataResultConverter.ConvertSaveDataFsResult(result, _isReconstructible).Ret();
	}

	public override bool IsSaveDataFileSystemCacheEnabled()
	{
		return GetFileSystem().IsSaveDataFileSystemCacheEnabled();
	}

	public override void RegisterExtraDataAccessorObserver(ISaveDataExtraDataAccessorObserver observer, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		GetFileSystem().RegisterExtraDataAccessorObserver(observer, spaceId, saveDataId);
	}
}
