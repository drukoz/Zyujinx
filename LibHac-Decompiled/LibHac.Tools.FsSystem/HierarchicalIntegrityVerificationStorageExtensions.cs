using LibHac.Common;

namespace LibHac.Tools.FsSystem;

public static class HierarchicalIntegrityVerificationStorageExtensions
{
	internal static void SetLevelValidities(this HierarchicalIntegrityVerificationStorage stream, IvfcHeader header)
	{
		for (int i = 0; i < stream.Levels.Length - 1; i++)
		{
			Validity[] obj = stream.LevelValidities[i];
			Validity hashValidity = Validity.Valid;
			Validity[] array = obj;
			for (int j = 0; j < array.Length; j++)
			{
				switch (array[j])
				{
				case Validity.Invalid:
					break;
				case Validity.Unchecked:
					hashValidity = Validity.Unchecked;
					continue;
				default:
					continue;
				}
				hashValidity = Validity.Invalid;
				break;
			}
			header.LevelHeaders[i].HashValidity = hashValidity;
		}
	}
}
