using System.Runtime.CompilerServices;

namespace LibHac.Tools.Npdm;

public struct KernelAccessControlIrq
{
	[field: CompilerGenerated]
	public uint Irq0
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public uint Irq1
	{
		[CompilerGenerated]
		get;
	}

	public KernelAccessControlIrq(uint irq0, uint irq1)
	{
		Irq0 = irq0;
		Irq1 = irq1;
	}
}
