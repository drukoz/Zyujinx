using System;
using System.Runtime.CompilerServices;
using LibHac.Arp;
using LibHac.Bcat.Impl.Ipc;
using LibHac.Common;

namespace LibHac.Bcat.Impl.Service;

internal class ServiceCreator : IServiceCreator, global::System.IDisposable
{
	[field: CompilerGenerated]
	private BcatServer Server
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private string ServiceName
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private AccessControl AccessControl
	{
		[CompilerGenerated]
		get;
	}

	public ServiceCreator(BcatServer server, string serviceName, AccessControl accessControl)
	{
		Server = server;
		ServiceName = serviceName;
		AccessControl = accessControl;
	}

	public void Dispose()
	{
	}

	public Result CreateDeliveryCacheStorageService(ref SharedRef<IDeliveryCacheStorageService> outService, ulong processId)
	{
		ApplicationLaunchProperty launchProperty;
		Result applicationLaunchProperty = Server.Hos.Arp.GetApplicationLaunchProperty(out launchProperty, processId);
		if (applicationLaunchProperty.IsFailure())
		{
			return ResultBcat.NotFound.LogConverted(applicationLaunchProperty);
		}
		return CreateDeliveryCacheStorageServiceImpl(ref outService, launchProperty.ApplicationId);
	}

	public Result CreateDeliveryCacheStorageServiceWithApplicationId(ref SharedRef<IDeliveryCacheStorageService> outService, ApplicationId applicationId)
	{
		if (!((global::System.Enum)AccessControl).HasFlag((global::System.Enum)AccessControl.MountOthersDeliveryCacheStorage))
		{
			return ResultBcat.PermissionDenied.Log();
		}
		return CreateDeliveryCacheStorageServiceImpl(ref outService, applicationId);
	}

	private Result CreateDeliveryCacheStorageServiceImpl(ref SharedRef<IDeliveryCacheStorageService> outService, ApplicationId applicationId)
	{
		Result result = Server.GetStorageManager().Open(applicationId.Value);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outService.Reset(new DeliveryCacheStorageService(Server, applicationId.Value, AccessControl));
		return Result.Success;
	}
}
