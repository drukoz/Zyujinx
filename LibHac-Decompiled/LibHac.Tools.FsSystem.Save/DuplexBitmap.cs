using System;
using System.Collections;
using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem.Save;

public class DuplexBitmap
{
	[field: CompilerGenerated]
	private IStorage Data
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public BitArray Bitmap
	{
		[CompilerGenerated]
		get;
	}

	public DuplexBitmap(IStorage bitmapStorage, int lengthBits)
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Expected O, but got Unknown
		Data = bitmapStorage;
		Bitmap = new BitArray(lengthBits);
		ReadBitmap(lengthBits);
	}

	private void ReadBitmap(int lengthBits)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Expected O, but got Unknown
		uint num = 2147483648u;
		BinaryReader val = new BinaryReader(Data.AsStream());
		int num2 = lengthBits;
		int num3 = 0;
		while (num2 > 0)
		{
			int num4 = Math.Min(num2, 32);
			uint num5 = val.ReadUInt32();
			for (int i = 0; i < num4; i++)
			{
				Bitmap[num3] = (num5 & num) != 0;
				num3++;
				num2--;
				num5 <<= 1;
			}
		}
	}
}
