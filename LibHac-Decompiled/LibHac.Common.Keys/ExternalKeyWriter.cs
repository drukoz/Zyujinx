using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using LibHac.Fs;
using LibHac.Spl;
using LibHac.Util;

namespace LibHac.Common.Keys;

public static class ExternalKeyWriter
{
	public static void PrintKeys(KeySet keySet, StringBuilder sb, List<KeyInfo> keys, KeyInfo.KeyType filter, bool onlyPrintDifferentDevKeys)
	{
		if (keys.Count == 0)
		{
			return;
		}
		string text = (onlyPrintDifferentDevKeys ? "_dev" : string.Empty);
		int num = Enumerable.Max<KeyInfo>((global::System.Collections.Generic.IEnumerable<KeyInfo>)keys, (Func<KeyInfo, int>)((KeyInfo x) => x.NameLength));
		int num2 = 0;
		bool flag = true;
		global::System.Collections.Generic.IEnumerator<KeyInfo> enumerator = ((global::System.Collections.Generic.IEnumerable<KeyInfo>)Enumerable.ThenBy<KeyInfo, string>(Enumerable.OrderBy<KeyInfo, int>(Enumerable.Where<KeyInfo>(Enumerable.Where<KeyInfo>((global::System.Collections.Generic.IEnumerable<KeyInfo>)keys, (Func<KeyInfo, bool>)((KeyInfo x) => x.Group >= 0)), (Func<KeyInfo, bool>)FilterMatches), (Func<KeyInfo, int>)((KeyInfo x) => x.Group)), (Func<KeyInfo, string>)((KeyInfo x) => x.Name))).GetEnumerator();
		try
		{
			while (((global::System.Collections.IEnumerator)enumerator).MoveNext())
			{
				KeyInfo current = enumerator.Current;
				bool flag2 = false;
				if (current.Group == num2 + 1)
				{
					num2 = current.Group;
				}
				else if (current.Group > num2)
				{
					flag2 = !flag;
				}
				if (current.RangeType == KeyInfo.KeyRangeType.Single)
				{
					global::System.Span<byte> span = current.Getter(keySet, 0);
					if (!span.IsZeros())
					{
						if (flag2)
						{
							sb.AppendLine();
						}
						string text2 = (current.Name + text).PadRight(num) + " = " + span.ToHexString();
						sb.AppendLine(text2);
						flag = false;
						num2 = current.Group;
					}
				}
				else
				{
					if (current.RangeType != KeyInfo.KeyRangeType.Range)
					{
						continue;
					}
					bool flag3 = false;
					for (int i = current.RangeStart; i < current.RangeEnd; i++)
					{
						global::System.Span<byte> span2 = current.Getter(keySet, i);
						if (span2.IsZeros())
						{
							continue;
						}
						if (!flag3)
						{
							if (flag2)
							{
								sb.AppendLine();
							}
							flag3 = true;
						}
						string text3 = $"{current.Name}{text}_{i:x2}".PadRight(num) + " = " + span2.ToHexString();
						sb.AppendLine(text3);
						flag = false;
						num2 = current.Group;
					}
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator)?.Dispose();
		}
		bool FilterMatches(KeyInfo keyInfo)
		{
			if (onlyPrintDifferentDevKeys && !((global::System.Enum)keyInfo.Type).HasFlag((global::System.Enum)KeyInfo.KeyType.DifferentDev))
			{
				return false;
			}
			KeyInfo.KeyType keyType = filter & (KeyInfo.KeyType.Common | KeyInfo.KeyType.Device);
			KeyInfo.KeyType keyType2 = filter & (KeyInfo.KeyType.Root | KeyInfo.KeyType.Seed | KeyInfo.KeyType.Derived);
			bool num3 = keyType == (KeyInfo.KeyType)0 || (keyType & keyInfo.Type) != 0;
			bool flag4 = keyType2 == (KeyInfo.KeyType)0 || (keyType2 & keyInfo.Type) != 0;
			return num3 && flag4;
		}
	}

	public static string PrintTitleKeys(KeySet keySet)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Expected O, but got Unknown
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		StringBuilder val = new StringBuilder();
		global::System.Collections.Generic.IEnumerator<ValueTuple<RightsId, AccessKey>> enumerator = ((global::System.Collections.Generic.IEnumerable<ValueTuple<RightsId, AccessKey>>)Enumerable.OrderBy<ValueTuple<RightsId, AccessKey>, string>((global::System.Collections.Generic.IEnumerable<ValueTuple<RightsId, AccessKey>>)keySet.ExternalKeySet.ToList(), (Func<ValueTuple<RightsId, AccessKey>, string>)((ValueTuple<RightsId, AccessKey> x) => ((object)x.Item1).ToString()))).GetEnumerator();
		try
		{
			while (((global::System.Collections.IEnumerator)enumerator).MoveNext())
			{
				ValueTuple<RightsId, AccessKey> current = enumerator.Current;
				string text = $"{current.Item1} = {current.Item2}";
				val.AppendLine(text);
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator)?.Dispose();
		}
		return ((object)val).ToString();
	}

	public static string PrintCommonKeys(KeySet keySet)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Expected O, but got Unknown
		StringBuilder val = new StringBuilder();
		PrintKeys(keySet, val, DefaultKeySet.CreateKeyList(), KeyInfo.KeyType.Common, onlyPrintDifferentDevKeys: false);
		return ((object)val).ToString();
	}

	public static string PrintDeviceKeys(KeySet keySet)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Expected O, but got Unknown
		StringBuilder val = new StringBuilder();
		PrintKeys(keySet, val, DefaultKeySet.CreateKeyList(), KeyInfo.KeyType.Device, onlyPrintDifferentDevKeys: false);
		return ((object)val).ToString();
	}

	public static string PrintAllKeys(KeySet keySet)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Expected O, but got Unknown
		StringBuilder val = new StringBuilder();
		PrintKeys(keySet, val, DefaultKeySet.CreateKeyList(), (KeyInfo.KeyType)0, onlyPrintDifferentDevKeys: false);
		return ((object)val).ToString();
	}

	public static string PrintAllSeeds(KeySet keySet)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Expected O, but got Unknown
		StringBuilder val = new StringBuilder();
		PrintKeys(keySet, val, DefaultKeySet.CreateKeyList(), KeyInfo.KeyType.CommonSeed, onlyPrintDifferentDevKeys: false);
		if (keySet.CurrentMode == KeySet.Mode.Prod)
		{
			val.AppendLine();
			keySet.SetMode(KeySet.Mode.Dev);
			PrintKeys(keySet, val, DefaultKeySet.CreateKeyList(), KeyInfo.KeyType.CommonSeed, onlyPrintDifferentDevKeys: true);
			keySet.SetMode(KeySet.Mode.Prod);
		}
		return ((object)val).ToString();
	}

	public static string PrintCommonKeysWithDev(KeySet keySet)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Expected O, but got Unknown
		KeySet.Mode currentMode = keySet.CurrentMode;
		StringBuilder val = new StringBuilder();
		keySet.SetMode(KeySet.Mode.Prod);
		PrintKeys(keySet, val, DefaultKeySet.CreateKeyList(), KeyInfo.KeyType.Common, onlyPrintDifferentDevKeys: false);
		val.AppendLine();
		keySet.SetMode(KeySet.Mode.Dev);
		PrintKeys(keySet, val, DefaultKeySet.CreateKeyList(), KeyInfo.KeyType.Common, onlyPrintDifferentDevKeys: true);
		keySet.SetMode(currentMode);
		return ((object)val).ToString();
	}
}
