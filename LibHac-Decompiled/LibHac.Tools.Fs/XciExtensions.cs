using System;

namespace LibHac.Tools.Fs;

public static class XciExtensions
{
	public static string GetFileName(this XciPartitionType type)
	{
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		return type switch
		{
			XciPartitionType.Update => "update", 
			XciPartitionType.Normal => "normal", 
			XciPartitionType.Secure => "secure", 
			XciPartitionType.Logo => "logo", 
			XciPartitionType.Root => "root", 
			_ => throw new ArgumentOutOfRangeException("type", (object)type, (string)null), 
		};
	}
}
