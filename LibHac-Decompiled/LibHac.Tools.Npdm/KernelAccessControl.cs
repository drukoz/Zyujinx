using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;

namespace LibHac.Tools.Npdm;

public class KernelAccessControl
{
	[field: CompilerGenerated]
	public List<KernelAccessControlItem> Items
	{
		[CompilerGenerated]
		get;
	}

	public KernelAccessControl(Stream stream, int offset, int size)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Expected O, but got Unknown
		stream.Seek((long)offset, (SeekOrigin)0);
		BinaryReader val = new BinaryReader(stream);
		KernelAccessControlItem[] array = new KernelAccessControlItem[size / 4];
		for (int i = 0; i < size / 4; i++)
		{
			uint num = val.ReadUInt32();
			if (num == 4294967295u)
			{
				continue;
			}
			array[i] = new KernelAccessControlItem();
			int num2 = 0;
			while ((num & (true ? 1u : 0u)) != 0)
			{
				num >>= 1;
				num2++;
			}
			num >>= 1;
			switch (num2)
			{
			case 3:
				array[i].HasKernelFlags = true;
				array[i].HighestThreadPriority = num & 0x3Fu;
				array[i].LowestThreadPriority = (num >> 6) & 0x3Fu;
				array[i].LowestCpuId = (num >> 12) & 0xFFu;
				array[i].HighestCpuId = (num >> 20) & 0xFFu;
				break;
			case 4:
			{
				array[i].HasSvcFlags = true;
				array[i].AllowedSvcs = new bool[128];
				int num3 = (int)((num >> 24) * 24);
				for (int j = 0; j < 24 && num3 + j < 128; j++)
				{
					array[i].AllowedSvcs[num3 + j] = (num & 1) != 0;
					num >>= 1;
				}
				break;
			}
			case 6:
			{
				ulong address2 = (num & 0xFFFFFF) << 12;
				bool isro = num >> 24 != 0;
				if (i == size / 4 - 1)
				{
					throw new global::System.Exception("Invalid Kernel Access Control Descriptors!");
				}
				num = val.ReadUInt32();
				if ((num & 0x7F) != 63)
				{
					throw new global::System.Exception("Invalid Kernel Access Control Descriptors!");
				}
				num >>= 7;
				ulong size2 = ((ulong)num & 0xFFFFFFuL) << 12;
				bool isnormal = num >> 24 != 0;
				array[i].NormalMmio.Add(new KernelAccessControlMmio(address2, size2, isro, isnormal));
				i++;
				break;
			}
			case 7:
			{
				ulong address = (ulong)num << 12;
				array[i].PageMmio.Add(new KernelAccessControlMmio(address, 4096uL, isro: false, isnormal: false));
				break;
			}
			case 11:
				array[i].Irq.Add(new KernelAccessControlIrq(num & 0x3FFu, (num >> 10) & 0x3FFu));
				break;
			case 13:
				array[i].HasApplicationType = true;
				array[i].ApplicationType = (int)(num & 7);
				break;
			case 14:
				array[i].HasKernelVersion = true;
				array[i].KernelVersionRelease = (int)num;
				break;
			case 15:
				array[i].HasHandleTableSize = true;
				array[i].HandleTableSize = (int)num;
				break;
			case 16:
				array[i].HasDebugFlags = true;
				array[i].AllowDebug = (num & 1) != 0;
				array[i].ForceDebug = ((num >> 1) & 1) != 0;
				break;
			}
		}
		Items = Enumerable.ToList<KernelAccessControlItem>((global::System.Collections.Generic.IEnumerable<KernelAccessControlItem>)array);
	}
}
