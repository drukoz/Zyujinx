using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Common;

namespace LibHac.Tools.Npdm;

public class ServiceAccessControl
{
	[field: CompilerGenerated]
	public List<Tuple<string, bool>> Services
	{
		[CompilerGenerated]
		get;
	} = new List<Tuple<string, bool>>();


	public ServiceAccessControl(Stream stream, int offset, int size)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Expected O, but got Unknown
		stream.Seek((long)offset, (SeekOrigin)0);
		BinaryReader val = new BinaryReader(stream);
		int num;
		for (int i = 0; i != size; i += num + 1)
		{
			byte b = val.ReadByte();
			if (b != 0)
			{
				num = (b & 7) + 1;
				bool flag = (b & 0x80) != 0;
				Services.Add(new Tuple<string, bool>(val.ReadAscii(num), flag));
				continue;
			}
			break;
		}
	}
}
