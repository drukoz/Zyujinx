using System;
using System.Runtime.CompilerServices;
using LibHac.Bcat.Impl.Ipc;
using LibHac.Bcat.Impl.Service;
using LibHac.Bcat.Impl.Service.Core;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.Bcat;

public class BcatServer
{
	private const int ServiceTypeCount = 4;

	private SharedRef<ServiceCreator>[] _serviceCreators;

	private readonly object _bcatServiceInitLocker = new object();

	private readonly object _storageManagerInitLocker = new object();

	[field: CompilerGenerated]
	internal HorizonClient Hos
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private DeliveryCacheStorageManager StorageManager
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	public BcatServer(HorizonClient horizonClient)
	{
		Hos = horizonClient;
		_serviceCreators = new SharedRef<ServiceCreator>[4];
		InitBcatService(BcatServiceType.BcatU, "bcat:u", AccessControl.MountOwnDeliveryCacheStorage);
		InitBcatService(BcatServiceType.BcatS, "bcat:s", AccessControl.MountOthersDeliveryCacheStorage);
		InitBcatService(BcatServiceType.BcatM, "bcat:m", AccessControl.MountOthersDeliveryCacheStorage | AccessControl.DeliveryTaskManagement);
		InitBcatService(BcatServiceType.BcatA, "bcat:a", AccessControl.All);
	}

	private void InitBcatService(BcatServiceType type, string name, AccessControl accessControl)
	{
		InitServiceCreator(type, name, accessControl);
		SharedRef<IServiceCreator> serviceCreator = GetServiceCreator(type);
		try
		{
			Result result = Hos.Sm.RegisterService(new BcatServiceObject(ref serviceCreator), string.op_Implicit(name));
			if (result.IsFailure())
			{
				throw new HorizonResultException(result, "Abort");
			}
		}
		finally
		{
			((global::System.IDisposable)serviceCreator).Dispose();
		}
	}

	private void InitServiceCreator(BcatServiceType type, string name, AccessControl accessControl)
	{
		lock (_bcatServiceInitLocker)
		{
			_serviceCreators[(int)type].Reset(new ServiceCreator(this, name, accessControl));
		}
	}

	private SharedRef<IServiceCreator> GetServiceCreator(BcatServiceType type)
	{
		lock (_bcatServiceInitLocker)
		{
			return SharedRef<IServiceCreator>.CreateCopy(ref _serviceCreators[(int)type]);
		}
	}

	internal DeliveryCacheStorageManager GetStorageManager()
	{
		return StorageManager ?? InitStorageManager();
	}

	internal FileSystemClient GetFsClient()
	{
		return Hos.Fs;
	}

	private DeliveryCacheStorageManager InitStorageManager()
	{
		lock (_storageManagerInitLocker)
		{
			if (StorageManager != null)
			{
				return StorageManager;
			}
			StorageManager = new DeliveryCacheStorageManager(this);
			return StorageManager;
		}
	}
}
