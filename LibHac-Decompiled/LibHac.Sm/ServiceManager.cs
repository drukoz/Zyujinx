using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Svc;

namespace LibHac.Sm;

internal class ServiceManager
{
	[field: CompilerGenerated]
	private Dictionary<ServiceName, IServiceObject> Services
	{
		[CompilerGenerated]
		get;
	} = new Dictionary<ServiceName, IServiceObject>();


	internal Result GetService(ref SharedRef<global::System.IDisposable> outServiceObject, ServiceName serviceName)
	{
		Result result = ValidateServiceName(serviceName);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		IServiceObject serviceObject = default(IServiceObject);
		if (!Services.TryGetValue(serviceName, ref serviceObject))
		{
			return ResultSvc.NotFound.Log();
		}
		return serviceObject.GetServiceObject(ref outServiceObject);
	}

	internal Result RegisterService(IServiceObject service, ServiceName serviceName)
	{
		Result result = ValidateServiceName(serviceName);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (!Services.TryAdd(serviceName, service))
		{
			return ResultSm.AlreadyRegistered.Log();
		}
		return Result.Success;
	}

	internal Result UnregisterService(ServiceName serviceName)
	{
		Result result = ValidateServiceName(serviceName);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		IServiceObject serviceObject = default(IServiceObject);
		if (!Services.Remove(serviceName, ref serviceObject))
		{
			return ResultSm.NotRegistered.Log();
		}
		((global::System.IDisposable)serviceObject)?.Dispose();
		return Result.Success;
	}

	private unsafe Result ValidateServiceName(ServiceName name)
	{
		if (name.Name == 0L)
		{
			return ResultSm.InvalidServiceName.Log();
		}
		int i;
		for (i = 1; i < global::System.Runtime.CompilerServices.Unsafe.SizeOf<ServiceName>() && *(bool*)SpanHelpers.AsReadOnlyByteSpan(ref name)[i]; i++)
		{
		}
		for (; i < global::System.Runtime.CompilerServices.Unsafe.SizeOf<ServiceName>(); i++)
		{
			if (*(bool*)SpanHelpers.AsReadOnlyByteSpan(ref name)[i])
			{
				return ResultSm.InvalidServiceName.Log();
			}
		}
		return Result.Success;
	}
}
