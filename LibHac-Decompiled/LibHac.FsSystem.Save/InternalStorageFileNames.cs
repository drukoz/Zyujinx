using System;

namespace LibHac.FsSystem.Save;

public static class InternalStorageFileNames
{
	public static global::System.ReadOnlySpan<byte> InternalStorageFileNameIntegrity => (global::System.ReadOnlySpan<byte>)new byte[32]
	{
		73, 110, 116, 101, 114, 110, 97, 108, 83, 116,
		111, 114, 97, 103, 101, 70, 105, 108, 101, 78,
		97, 109, 101, 73, 110, 116, 101, 103, 114, 105,
		116, 121
	};

	public static global::System.ReadOnlySpan<byte> InternalStorageFileNameIntegrityExtraData => (global::System.ReadOnlySpan<byte>)new byte[41]
	{
		73, 110, 116, 101, 114, 110, 97, 108, 83, 116,
		111, 114, 97, 103, 101, 70, 105, 108, 101, 78,
		97, 109, 101, 73, 110, 116, 101, 103, 114, 105,
		116, 121, 69, 120, 116, 114, 97, 68, 97, 116,
		97
	};

	public static global::System.ReadOnlySpan<byte> InternalStorageFileNameIntegrityHashAlgorithm => (global::System.ReadOnlySpan<byte>)new byte[36]
	{
		73, 110, 116, 101, 114, 110, 97, 108, 83, 116,
		111, 114, 97, 103, 101, 70, 105, 108, 101, 78,
		97, 109, 101, 72, 97, 115, 104, 65, 108, 103,
		111, 114, 105, 116, 104, 109
	};

	public static global::System.ReadOnlySpan<byte> InternalStorageFileNameIntegritySeed => (global::System.ReadOnlySpan<byte>)new byte[36]
	{
		73, 110, 116, 101, 114, 110, 97, 108, 83, 116,
		111, 114, 97, 103, 101, 70, 105, 108, 101, 78,
		97, 109, 101, 73, 110, 116, 101, 103, 114, 105,
		116, 121, 83, 101, 101, 100
	};

	public static global::System.ReadOnlySpan<byte> InternalStorageFileNameIntegritySeedEnabled => (global::System.ReadOnlySpan<byte>)new byte[32]
	{
		73, 110, 116, 101, 114, 110, 97, 108, 83, 116,
		111, 114, 97, 103, 101, 70, 105, 108, 101, 78,
		97, 109, 101, 73, 110, 116, 101, 103, 114, 105,
		116, 121
	};

	public static global::System.ReadOnlySpan<byte> InternalStorageFileNameIntegritySha2Salt => (global::System.ReadOnlySpan<byte>)new byte[40]
	{
		73, 110, 116, 101, 114, 110, 97, 108, 83, 116,
		111, 114, 97, 103, 101, 70, 105, 108, 101, 78,
		97, 109, 101, 73, 110, 116, 101, 103, 114, 105,
		116, 121, 83, 104, 97, 50, 83, 97, 108, 116
	};

	public static global::System.ReadOnlySpan<byte> InternalStorageFileNameIntegritySha2SaltWithZeroFree => (global::System.ReadOnlySpan<byte>)new byte[52]
	{
		73, 110, 116, 101, 114, 110, 97, 108, 83, 116,
		111, 114, 97, 103, 101, 70, 105, 108, 101, 78,
		97, 109, 101, 73, 110, 116, 101, 103, 114, 105,
		116, 121, 83, 104, 97, 50, 83, 97, 108, 116,
		87, 105, 116, 104, 90, 101, 114, 111, 70, 114,
		101, 101
	};

	public static global::System.ReadOnlySpan<byte> InternalStorageFileNameIntegrityWithZeroFree => (global::System.ReadOnlySpan<byte>)new byte[44]
	{
		73, 110, 116, 101, 114, 110, 97, 108, 83, 116,
		111, 114, 97, 103, 101, 70, 105, 108, 101, 78,
		97, 109, 101, 73, 110, 116, 101, 103, 114, 105,
		116, 121, 87, 105, 116, 104, 90, 101, 114, 111,
		70, 114, 101, 101
	};

	public static global::System.ReadOnlySpan<byte> InternalStorageFileNameJournal => (global::System.ReadOnlySpan<byte>)new byte[30]
	{
		73, 110, 116, 101, 114, 110, 97, 108, 83, 116,
		111, 114, 97, 103, 101, 70, 105, 108, 101, 78,
		97, 109, 101, 74, 111, 117, 114, 110, 97, 108
	};

	public static global::System.ReadOnlySpan<byte> InternalStorageFileNameMasterHeaderMac => (global::System.ReadOnlySpan<byte>)new byte[15]
	{
		77, 97, 115, 116, 101, 114, 72, 101, 97, 100,
		101, 114, 77, 97, 99
	};

	public static global::System.ReadOnlySpan<byte> InternalStorageFileNameSha2Salt => (global::System.ReadOnlySpan<byte>)new byte[31]
	{
		73, 110, 116, 101, 114, 110, 97, 108, 83, 116,
		111, 114, 97, 103, 101, 70, 105, 108, 101, 78,
		97, 109, 101, 83, 104, 97, 50, 83, 97, 108,
		116
	};
}
