using LibHac.Common;

namespace LibHac.Fs.Impl;

internal readonly struct SaveDataMetaPolicy
{
	internal const int ThumbnailFileSize = 262240;

	private readonly SaveDataType _type;

	public SaveDataMetaPolicy(SaveDataType saveType)
	{
		_type = saveType;
	}

	public void GenerateMetaInfo(out SaveDataMetaInfo metaInfo)
	{
		UnsafeHelpers.SkipParamInit<SaveDataMetaInfo>(out metaInfo);
		if (_type == SaveDataType.Account || _type == SaveDataType.Device)
		{
			metaInfo.Type = SaveDataMetaType.Thumbnail;
			metaInfo.Size = 262240;
		}
		else
		{
			metaInfo.Type = SaveDataMetaType.None;
			metaInfo.Size = 0;
		}
	}

	public long GetSaveDataMetaSize()
	{
		GenerateMetaInfo(out var metaInfo);
		return metaInfo.Size;
	}

	public SaveDataMetaType GetSaveDataMetaType()
	{
		GenerateMetaInfo(out var metaInfo);
		return metaInfo.Type;
	}
}
