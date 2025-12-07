using System;

namespace LibHac.Fs.Impl;

public static class CommonMountNames
{
	public const char ReservedMountNamePrefixCharacter = '@';

	/// <summary>"<c>@Host</c>"</summary>
	public static global::System.ReadOnlySpan<byte> HostRootFileSystemMountName => (global::System.ReadOnlySpan<byte>)new byte[5] { 64, 72, 111, 115, 116 };

	/// <summary>"<c>@Local</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LocalRootFileSystemMountName => (global::System.ReadOnlySpan<byte>)new byte[6] { 64, 76, 111, 99, 97, 108 };

	/// <summary>"<c>@Sdcard</c>"</summary>
	public static global::System.ReadOnlySpan<byte> SdCardFileSystemMountName => (global::System.ReadOnlySpan<byte>)new byte[7] { 64, 83, 100, 99, 97, 114, 100 };

	/// <summary>"<c>@Gc</c>"</summary>
	public static global::System.ReadOnlySpan<byte> GameCardFileSystemMountName => (global::System.ReadOnlySpan<byte>)new byte[3] { 64, 71, 99 };

	/// <summary>"<c>U</c>"</summary>
	public static global::System.ReadOnlySpan<byte> GameCardFileSystemMountNameSuffixUpdate => (global::System.ReadOnlySpan<byte>)new byte[1] { 85 };

	/// <summary>"<c>N</c>"</summary>
	public static global::System.ReadOnlySpan<byte> GameCardFileSystemMountNameSuffixNormal => (global::System.ReadOnlySpan<byte>)new byte[1] { 78 };

	/// <summary>"<c>S</c>"</summary>
	public static global::System.ReadOnlySpan<byte> GameCardFileSystemMountNameSuffixSecure => (global::System.ReadOnlySpan<byte>)new byte[1] { 83 };

	/// <summary>"<c>@CalibFile</c>"</summary>
	public static global::System.ReadOnlySpan<byte> BisCalibrationFilePartitionMountName => (global::System.ReadOnlySpan<byte>)new byte[10] { 64, 67, 97, 108, 105, 98, 70, 105, 108, 101 };

	/// <summary>"<c>@Safe</c>"</summary>
	public static global::System.ReadOnlySpan<byte> BisSafeModePartitionMountName => (global::System.ReadOnlySpan<byte>)new byte[5] { 64, 83, 97, 102, 101 };

	/// <summary>"<c>@User</c>"</summary>
	public static global::System.ReadOnlySpan<byte> BisUserPartitionMountName => (global::System.ReadOnlySpan<byte>)new byte[5] { 64, 85, 115, 101, 114 };

	/// <summary>"<c>@System</c>"</summary>
	public static global::System.ReadOnlySpan<byte> BisSystemPartitionMountName => (global::System.ReadOnlySpan<byte>)new byte[7] { 64, 83, 121, 115, 116, 101, 109 };

	/// <summary>"<c>@System0</c>"</summary>
	public static global::System.ReadOnlySpan<byte> BisSystemPartition0MountName => (global::System.ReadOnlySpan<byte>)new byte[8] { 64, 83, 121, 115, 116, 101, 109, 48 };

	/// <summary>"<c>@SystemContent</c>"</summary>
	public static global::System.ReadOnlySpan<byte> ContentStorageSystemMountName => (global::System.ReadOnlySpan<byte>)new byte[14]
	{
		64, 83, 121, 115, 116, 101, 109, 67, 111, 110,
		116, 101, 110, 116
	};

	/// <summary>"<c>@UserContent</c>"</summary>
	public static global::System.ReadOnlySpan<byte> ContentStorageUserMountName => (global::System.ReadOnlySpan<byte>)new byte[12]
	{
		64, 85, 115, 101, 114, 67, 111, 110, 116, 101,
		110, 116
	};

	/// <summary>"<c>@SdCardContent</c>"</summary>
	public static global::System.ReadOnlySpan<byte> ContentStorageSdCardMountName => (global::System.ReadOnlySpan<byte>)new byte[14]
	{
		64, 83, 100, 67, 97, 114, 100, 67, 111, 110,
		116, 101, 110, 116
	};

	/// <summary>"<c>@RegUpdate</c>"</summary>
	public static global::System.ReadOnlySpan<byte> RegisteredUpdatePartitionMountName => (global::System.ReadOnlySpan<byte>)new byte[10] { 64, 82, 101, 103, 85, 112, 100, 97, 116, 101 };
}
