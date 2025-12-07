using System;
using LibHac.Common;

namespace LibHac.Bcat.Impl.Ipc;

public interface IServiceCreator : global::System.IDisposable
{
	Result CreateDeliveryCacheStorageService(ref SharedRef<IDeliveryCacheStorageService> outService, ulong processId);

	Result CreateDeliveryCacheStorageServiceWithApplicationId(ref SharedRef<IDeliveryCacheStorageService> outService, ApplicationId applicationId);
}
