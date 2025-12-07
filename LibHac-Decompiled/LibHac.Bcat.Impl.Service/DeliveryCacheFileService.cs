using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Bcat.Impl.Ipc;
using LibHac.Bcat.Impl.Service.Core;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.Bcat.Impl.Service;

internal class DeliveryCacheFileService : IDeliveryCacheFileService, global::System.IDisposable
{
	private FileHandle _handle;

	private DeliveryCacheFileMetaEntry _metaEntry;

	[field: CompilerGenerated]
	private BcatServer Server
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private object Locker
	{
		[CompilerGenerated]
		get;
	} = new object();


	[field: CompilerGenerated]
	private DeliveryCacheStorageService Parent
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private AccessControl Access
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private ulong ApplicationId
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private bool IsFileOpen
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	public DeliveryCacheFileService(BcatServer server, DeliveryCacheStorageService parent, ulong applicationId, AccessControl accessControl)
	{
		Server = server;
		Parent = parent;
		ApplicationId = applicationId;
		Access = accessControl;
	}

	public Result Open([In][RequiresLocation] ref DirectoryName directoryName, [In][RequiresLocation] ref FileName fileName)
	{
		if (!directoryName.IsValid())
		{
			return ResultBcat.InvalidArgument.Log();
		}
		if (!fileName.IsValid())
		{
			return ResultBcat.InvalidArgument.Log();
		}
		lock (Locker)
		{
			if (IsFileOpen)
			{
				return ResultBcat.AlreadyOpen.Log();
			}
			DeliveryCacheFileMetaAccessor deliveryCacheFileMetaAccessor = new DeliveryCacheFileMetaAccessor(Server);
			Result result = deliveryCacheFileMetaAccessor.ReadApplicationFileMeta(ApplicationId, ref directoryName, allowMissingMetaFile: true);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = deliveryCacheFileMetaAccessor.FindEntry(out var entry, ref fileName);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			global::System.Span<byte> span = stackalloc byte[128];
			Server.GetStorageManager().GetFilePath(span, ApplicationId, ref directoryName, ref fileName);
			result = Server.GetFsClient().OpenFile(out _handle, new U8Span(global::System.Span<byte>.op_Implicit(span)), OpenMode.Read);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_metaEntry = entry;
			IsFileOpen = true;
			return Result.Success;
		}
	}

	public Result Read(out long bytesRead, long offset, global::System.Span<byte> destination)
	{
		lock (Locker)
		{
			bytesRead = 0L;
			if (!IsFileOpen)
			{
				return ResultBcat.NotOpen.Log();
			}
			long bytesRead2;
			Result result = Server.GetFsClient().ReadFile(out bytesRead2, _handle, offset, destination);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			bytesRead = bytesRead2;
			return Result.Success;
		}
	}

	public Result GetSize(out long size)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		lock (Locker)
		{
			if (!IsFileOpen)
			{
				return ResultBcat.NotOpen.Log();
			}
			return Server.GetFsClient().GetFileSize(out size, _handle);
		}
	}

	public Result GetDigest(out Digest digest)
	{
		UnsafeHelpers.SkipParamInit<Digest>(out digest);
		lock (Locker)
		{
			if (!IsFileOpen)
			{
				return ResultBcat.NotOpen.Log();
			}
			digest = _metaEntry.Digest;
			return Result.Success;
		}
	}

	public void Dispose()
	{
		if (IsFileOpen)
		{
			Server.GetFsClient().CloseFile(_handle);
		}
		Parent.NotifyCloseFile();
	}

	Result IDeliveryCacheFileService.Open([In][RequiresLocation] ref DirectoryName directoryName, [In][RequiresLocation] ref FileName fileName)
	{
		return Open(ref directoryName, ref fileName);
	}
}
