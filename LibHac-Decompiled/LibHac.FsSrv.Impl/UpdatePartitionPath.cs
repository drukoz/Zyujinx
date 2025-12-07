using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Impl;
using LibHac.Os;

namespace LibHac.FsSrv.Impl;

public class UpdatePartitionPath : global::System.IDisposable
{
	private Path.Stored _path;

	private ContentAttributes _contentAttributes;

	private ulong _updaterProgramId;

	private SdkMutexType _mutex;

	public UpdatePartitionPath()
	{
		_path = new Path.Stored();
		_mutex = new SdkMutexType();
		_path.InitializeAsEmpty();
	}

	public void Dispose()
	{
		_path.Dispose();
	}

	public Result Set(ulong updaterProgramId, [In][RequiresLocation] ref Path path, ContentAttributes contentAttributes)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		Result result;
		try
		{
			if (path.IsEmpty())
			{
				result = _path.InitializeAsEmpty();
				result = result.Ret();
			}
			else if (path.IsMatchHead(CommonMountNames.RegisteredUpdatePartitionMountName, CommonMountNames.RegisteredUpdatePartitionMountName.Length))
			{
				result = ResultFs.InvalidPath.Log();
			}
			else
			{
				Result result2 = _path.Initialize(ref path);
				if (result2.IsFailure())
				{
					result = result2.Miss();
				}
				else
				{
					_updaterProgramId = updaterProgramId;
					_contentAttributes = contentAttributes;
					result = Result.Success;
				}
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
		return result;
	}

	public Result Get(ref Path outPath, out ContentAttributes outContentAttributes, out ulong outUpdaterProgramId)
	{
		UnsafeHelpers.SkipParamInit<ContentAttributes>(out outContentAttributes);
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			Path path = _path.DangerousGetPath();
			try
			{
				outUpdaterProgramId = _updaterProgramId;
				Result result = _path.Initialize(ref path);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				outContentAttributes = _contentAttributes;
				return Result.Success;
			}
			finally
			{
				path.Dispose();
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}
}
