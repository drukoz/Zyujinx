namespace LibHac.Ncm;

public enum ContentMetaType : byte
{
	SystemProgram = 1,
	SystemData = 2,
	SystemUpdate = 3,
	BootImagePackage = 4,
	BootImagePackageSafe = 5,
	Application = 128,
	Patch = 129,
	AddOnContent = 130,
	Delta = 131
}
