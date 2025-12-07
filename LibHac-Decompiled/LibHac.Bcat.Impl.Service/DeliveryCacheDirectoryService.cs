using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Bcat.Impl.Ipc;
using LibHac.Bcat.Impl.Service.Core;
using LibHac.Common;

namespace LibHac.Bcat.Impl.Service;

internal class DeliveryCacheDirectoryService : IDeliveryCacheDirectoryService, global::System.IDisposable
{
	private DirectoryName _name;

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
	private bool IsDirectoryOpen
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private int Count
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	public DeliveryCacheDirectoryService(BcatServer server, DeliveryCacheStorageService parent, ulong applicationId, AccessControl accessControl)
	{
		Server = server;
		Parent = parent;
		ApplicationId = applicationId;
		Access = accessControl;
	}

	public Result Open([In][RequiresLocation] ref DirectoryName name)
	{
		if (!name.IsValid())
		{
			return ResultBcat.InvalidArgument.Log();
		}
		lock (Locker)
		{
			if (IsDirectoryOpen)
			{
				return ResultBcat.AlreadyOpen.Log();
			}
			DeliveryCacheFileMetaAccessor deliveryCacheFileMetaAccessor = new DeliveryCacheFileMetaAccessor(Server);
			Result result = deliveryCacheFileMetaAccessor.ReadApplicationFileMeta(ApplicationId, ref name, allowMissingMetaFile: false);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			Count = deliveryCacheFileMetaAccessor.Count;
			_name = name;
			IsDirectoryOpen = true;
			return Result.Success;
		}
	}

	public Result Read(out int entriesRead, global::System.Span<DeliveryCacheDirectoryEntry> entryBuffer)
	{
		UnsafeHelpers.SkipParamInit<int>(out entriesRead);
		lock (Locker)
		{
			if (!IsDirectoryOpen)
			{
				return ResultBcat.NotOpen.Log();
			}
			DeliveryCacheFileMetaAccessor deliveryCacheFileMetaAccessor = new DeliveryCacheFileMetaAccessor(Server);
			Result result = deliveryCacheFileMetaAccessor.ReadApplicationFileMeta(ApplicationId, ref _name, allowMissingMetaFile: true);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			int i;
			for (i = 0; i < entryBuffer.Length; i++)
			{
				result = deliveryCacheFileMetaAccessor.GetEntry(out var entry, i);
				if (result.IsFailure())
				{
					if (ResultBcat.NotFound.Includes(result))
					{
						break;
					}
					return result;
				}
				entryBuffer[i] = new DeliveryCacheDirectoryEntry(ref entry.Name, entry.Size, ref entry.Digest);
			}
			entriesRead = i;
			return Result.Success;
		}
	}

	public Result GetCount(out int count)
	{
		UnsafeHelpers.SkipParamInit<int>(out count);
		lock (Locker)
		{
			if (!IsDirectoryOpen)
			{
				return ResultBcat.NotOpen.Log();
			}
			count = Count;
			return Result.Success;
		}
	}

	public void Dispose()
	{
		Parent.NotifyCloseDirectory();
	}

	Result IDeliveryCacheDirectoryService.Open([In][RequiresLocation] ref DirectoryName name)
	{
		return Open(ref name);
	}
}
