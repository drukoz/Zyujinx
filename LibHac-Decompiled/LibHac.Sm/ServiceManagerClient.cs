using System;
using System.Runtime.CompilerServices;
using LibHac.Common;

namespace LibHac.Sm;

public class ServiceManagerClient
{
	[field: CompilerGenerated]
	private ServiceManager Server
	{
		[CompilerGenerated]
		get;
	}

	internal ServiceManagerClient(ServiceManager server)
	{
		Server = server;
	}

	public Result GetService<T>(ref SharedRef<T> outServiceObject, global::System.ReadOnlySpan<char> name) where T : class, global::System.IDisposable
	{
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		using SharedRef<global::System.IDisposable> sharedRef = default(SharedRef<global::System.IDisposable>);
		Result service = Server.GetService(ref sharedRef.Ref, ServiceName.Encode(name));
		if (service.IsFailure())
		{
			return service.Miss();
		}
		if (outServiceObject.TryCastSet(ref sharedRef.Ref))
		{
			return Result.Success;
		}
		throw new InvalidCastException("The service object is not of the specified type.");
	}

	public Result RegisterService(IServiceObject serviceObject, global::System.ReadOnlySpan<char> name)
	{
		return Server.RegisterService(serviceObject, ServiceName.Encode(name));
	}

	public Result UnregisterService(global::System.ReadOnlySpan<char> name)
	{
		return Server.UnregisterService(ServiceName.Encode(name));
	}
}
