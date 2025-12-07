using System;

namespace LibHac.FsSystem;

[Flags]
internal enum StorageLayoutType
{
	Bis = 1,
	SdCard = 2,
	GameCard = 4,
	Usb = 8,
	NonGameCard = 0xB,
	All = 0xF
}
