using LibHac.Common;
using LibHac.Ncm;
using LibHac.Os;

namespace LibHac.Lr;

public static class LrService
{
	public static void Initialize(this LrClient lr)
	{
		ref LrServiceGlobals lrService = ref lr.Globals.LrService;
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref lr.Globals.LrService.InitializationMutex);
		try
		{
			if (lrService.LocationResolver.HasValue)
			{
				return;
			}
			using SharedRef<ILocationResolverManager> sharedRef = lr.GetLocationResolverManagerServiceObject();
			lrService.LocationResolver.SetByMove(ref sharedRef.Ref);
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public static Result OpenLocationResolver(this LrClient lr, out LocationResolver outResolver, StorageId storageId)
	{
		UnsafeHelpers.SkipParamInit<LocationResolver>(out outResolver);
		using SharedRef<ILocationResolver> sharedRef = default(SharedRef<ILocationResolver>);
		Result result = lr.Globals.LrService.LocationResolver.Get.OpenLocationResolver(ref sharedRef.Ref, storageId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outResolver = new LocationResolver(ref sharedRef.Ref);
		return Result.Success;
	}

	public static Result OpenRegisteredLocationResolver(this LrClient lr, out RegisteredLocationResolver outResolver)
	{
		UnsafeHelpers.SkipParamInit<RegisteredLocationResolver>(out outResolver);
		using SharedRef<IRegisteredLocationResolver> sharedRef = default(SharedRef<IRegisteredLocationResolver>);
		Result result = lr.Globals.LrService.LocationResolver.Get.OpenRegisteredLocationResolver(ref sharedRef.Ref);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outResolver = new RegisteredLocationResolver(ref sharedRef.Ref);
		return Result.Success;
	}

	public static Result OpenAddOnContentLocationResolver(this LrClient lr, out AddOnContentLocationResolver outResolver)
	{
		UnsafeHelpers.SkipParamInit<AddOnContentLocationResolver>(out outResolver);
		using SharedRef<IAddOnContentLocationResolver> sharedRef = default(SharedRef<IAddOnContentLocationResolver>);
		Result result = lr.Globals.LrService.LocationResolver.Get.OpenAddOnContentLocationResolver(ref sharedRef.Ref);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outResolver = new AddOnContentLocationResolver(ref sharedRef.Ref);
		return Result.Success;
	}

	public static Result RefreshLocationResolver(this LrClient lr, StorageId storageId)
	{
		Result result = lr.Globals.LrService.LocationResolver.Get.RefreshLocationResolver(storageId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	private static SharedRef<ILocationResolverManager> GetLocationResolverManagerServiceObject(this LrClient lr)
	{
		using SharedRef<ILocationResolverManager> sharedRef = default(SharedRef<ILocationResolverManager>);
		Result service = lr.Hos.Sm.GetService(ref sharedRef.Ref, string.op_Implicit("lr"));
		if (service.IsFailure())
		{
			throw new HorizonResultException(service, "Failed to get lr service object.");
		}
		return SharedRef<ILocationResolverManager>.CreateMove(ref sharedRef.Ref);
	}
}
