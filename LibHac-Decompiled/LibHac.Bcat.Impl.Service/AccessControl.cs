using System;

namespace LibHac.Bcat.Impl.Service;

[Flags]
internal enum AccessControl
{
	None = 0,
	MountOwnDeliveryCacheStorage = 2,
	MountOthersDeliveryCacheStorage = 4,
	DeliveryTaskManagement = 8,
	Debug = 0x10,
	All = -1
}
