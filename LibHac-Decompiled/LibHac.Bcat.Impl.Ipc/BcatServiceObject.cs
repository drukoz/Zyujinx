using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Sm;

namespace LibHac.Bcat.Impl.Ipc;

internal class BcatServiceObject : IServiceObject, global::System.IDisposable
{
	private SharedRef<IServiceCreator> _serviceCreator;

	public BcatServiceObject([In][RequiresLocation] ref SharedRef<IServiceCreator> serviceCreator)
	{
		_serviceCreator = SharedRef<IServiceCreator>.CreateCopy(ref serviceCreator);
	}

	public void Dispose()
	{
		_serviceCreator.Destroy();
	}

	public Result GetServiceObject(ref SharedRef<global::System.IDisposable> outServiceObject)
	{
		outServiceObject.SetByCopy(ref _serviceCreator);
		return Result.Success;
	}
}
