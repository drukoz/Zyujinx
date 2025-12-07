using LibHac.Common;
using LibHac.FsSrv.Sf;
using LibHac.Ncm;
using LibHac.Spl;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains functions for working with rights IDs and external keys for NCA encryption.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
public static class RightsIdShim
{
	public static Result GetRightsId(this FileSystemClient fs, out RightsId rightsId, ProgramId programId, StorageId storageId)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result rightsId2 = sharedRef.Get.GetRightsId(out rightsId, programId, storageId);
		fs.Impl.AbortIfNeeded(rightsId2, "GetRightsId");
		if (rightsId2.IsFailure())
		{
			return rightsId2.Miss();
		}
		return Result.Success;
	}

	public static Result GetRightsId(this FileSystemClient fs, out RightsId rightsId, U8Span path, ContentAttributes attributes)
	{
		byte keyGeneration;
		return fs.GetRightsId(out rightsId, out keyGeneration, path, attributes);
	}

	public static Result GetRightsId(this FileSystemClient fs, out RightsId rightsId, out byte keyGeneration, U8Span path, ContentAttributes attributes)
	{
		UnsafeHelpers.SkipParamInit<RightsId, byte>(out rightsId, out keyGeneration);
		Result result = PathUtility.ConvertToFspPath(out var fspPath, path);
		fs.Impl.AbortIfNeeded(result, "GetRightsId");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		result = sharedRef.Get.GetRightsIdAndKeyGenerationByPath(out rightsId, out keyGeneration, ref fspPath, attributes);
		fs.Impl.AbortIfNeeded(result, "GetRightsId");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result RegisterExternalKey(this FileSystemClient fs, in RightsId rightsId, in AccessKey key)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.RegisterExternalKey(in rightsId, in key);
		fs.Impl.AbortIfNeeded(result, "RegisterExternalKey");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result UnregisterExternalKey(this FileSystemClient fs, ref RightsId rightsId)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.UnregisterExternalKey(in rightsId);
		fs.Impl.AbortIfNeeded(result, "UnregisterExternalKey");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result UnregisterAllExternalKey(this FileSystemClient fs)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.UnregisterAllExternalKey();
		fs.Impl.AbortIfNeeded(result, "UnregisterAllExternalKey");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}
}
