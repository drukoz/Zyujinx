using System;
using System.Runtime.CompilerServices;
using LibHac.Bcat.Impl.Ipc;
using LibHac.Bcat.Impl.Service.Core;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Util;

namespace LibHac.Bcat.Impl.Service;

internal class DeliveryCacheStorageService : IDeliveryCacheStorageService, global::System.IDisposable
{
	private const int MaxOpenCount = 8;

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
	private int FileServiceOpenCount
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private int DirectoryServiceOpenCount
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	public DeliveryCacheStorageService(BcatServer server, ulong applicationId, AccessControl accessControl)
	{
		Server = server;
		ApplicationId = applicationId;
		Access = accessControl;
	}

	public Result CreateFileService(ref SharedRef<IDeliveryCacheFileService> outService)
	{
		lock (Locker)
		{
			if (FileServiceOpenCount >= 8)
			{
				return ResultBcat.ServiceOpenLimitReached.Log();
			}
			outService.Reset(new DeliveryCacheFileService(Server, this, ApplicationId, Access));
			FileServiceOpenCount++;
			return Result.Success;
		}
	}

	public Result CreateDirectoryService(ref SharedRef<IDeliveryCacheDirectoryService> outService)
	{
		lock (Locker)
		{
			if (DirectoryServiceOpenCount >= 8)
			{
				return ResultBcat.ServiceOpenLimitReached.Log();
			}
			outService.Reset(new DeliveryCacheDirectoryService(Server, this, ApplicationId, Access));
			DirectoryServiceOpenCount++;
			return Result.Success;
		}
	}

	public Result EnumerateDeliveryCacheDirectory(out int namesRead, global::System.Span<DirectoryName> nameBuffer)
	{
		UnsafeHelpers.SkipParamInit<int>(out namesRead);
		lock (Locker)
		{
			DeliveryCacheDirectoryMetaAccessor deliveryCacheDirectoryMetaAccessor = new DeliveryCacheDirectoryMetaAccessor(Server);
			Result result = deliveryCacheDirectoryMetaAccessor.ReadApplicationDirectoryMeta(ApplicationId, allowMissingMetaFile: true);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			int i;
			for (i = 0; i < nameBuffer.Length; i++)
			{
				result = deliveryCacheDirectoryMetaAccessor.GetEntry(out var entry, i);
				if (result.IsFailure())
				{
					if (ResultBcat.NotFound.Includes(result))
					{
						break;
					}
					return result;
				}
				StringUtils.Copy(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<byte>, byte>(ref nameBuffer[i].Value, 32), _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array32<byte>, byte>(in entry.Name.Value, 32));
			}
			namesRead = i;
			return Result.Success;
		}
	}

	internal void NotifyCloseFile()
	{
		lock (Locker)
		{
			FileServiceOpenCount--;
		}
	}

	internal void NotifyCloseDirectory()
	{
		lock (Locker)
		{
			DirectoryServiceOpenCount--;
		}
	}

	public void Dispose()
	{
		Server.GetStorageManager().Release(ApplicationId);
	}
}
