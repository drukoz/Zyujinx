using System;

namespace LibHac.Fs.Save;

public static class InternalStorageFileNames
{
	public static global::System.ReadOnlySpan<byte> InternalStorageFileNameAllocationTableMeta => (global::System.ReadOnlySpan<byte>)new byte[19]
	{
		65, 108, 108, 111, 99, 97, 116, 105, 111, 110,
		84, 97, 98, 108, 101, 77, 101, 116, 97
	};

	public static global::System.ReadOnlySpan<byte> InternalStorageFileNameRawSaveData => (global::System.ReadOnlySpan<byte>)new byte[11]
	{
		82, 97, 119, 83, 97, 118, 101, 68, 97, 116,
		97
	};

	public static global::System.ReadOnlySpan<byte> InternalStorageFileNameRawSaveDataWithZeroFree => (global::System.ReadOnlySpan<byte>)new byte[23]
	{
		82, 97, 119, 83, 97, 118, 101, 68, 97, 116,
		97, 87, 105, 116, 104, 90, 101, 114, 111, 70,
		114, 101, 101
	};

	public static global::System.ReadOnlySpan<byte> InternalStorageFileNameSaveDataControlArea => (global::System.ReadOnlySpan<byte>)new byte[19]
	{
		83, 97, 118, 101, 68, 97, 116, 97, 67, 111,
		110, 116, 114, 111, 108, 65, 114, 101, 97
	};
}
