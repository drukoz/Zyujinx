using System;

namespace LibHac.Fs.Impl;

internal static class AccessLogStrings
{
	/// <summary>"<c>$fs</c>"</summary>
	public static global::System.ReadOnlySpan<byte> FsModuleName => (global::System.ReadOnlySpan<byte>)new byte[3] { 36, 102, 115 };

	/// <summary>"<c>0.21.0</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogLibHacVersion => (global::System.ReadOnlySpan<byte>)new byte[6] { 48, 46, 50, 49, 46, 48 };

	/// <summary>"<c>"</c>"</summary>
	public static byte LogQuote => 34;

	/// <summary>"<c>true</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogTrue => (global::System.ReadOnlySpan<byte>)new byte[4] { 116, 114, 117, 101 };

	/// <summary>"<c>false</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogFalse => (global::System.ReadOnlySpan<byte>)new byte[5] { 102, 97, 108, 115, 101 };

	/// <summary>"<c>, entry_buffer_count: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogEntryBufferCount => (global::System.ReadOnlySpan<byte>)new byte[22]
	{
		44, 32, 101, 110, 116, 114, 121, 95, 98, 117,
		102, 102, 101, 114, 95, 99, 111, 117, 110, 116,
		58, 32
	};

	/// <summary>"<c>, entry_count: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogEntryCount => (global::System.ReadOnlySpan<byte>)new byte[15]
	{
		44, 32, 101, 110, 116, 114, 121, 95, 99, 111,
		117, 110, 116, 58, 32
	};

	/// <summary>"<c>, offset: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogOffset => (global::System.ReadOnlySpan<byte>)new byte[10] { 44, 32, 111, 102, 102, 115, 101, 116, 58, 32 };

	/// <summary>"<c>, size: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogSize => (global::System.ReadOnlySpan<byte>)new byte[8] { 44, 32, 115, 105, 122, 101, 58, 32 };

	/// <summary>"<c>, read_size: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogReadSize => (global::System.ReadOnlySpan<byte>)new byte[13]
	{
		44, 32, 114, 101, 97, 100, 95, 115, 105, 122,
		101, 58, 32
	};

	/// <summary>"<c>, write_option: Flush</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogWriteOptionFlush => (global::System.ReadOnlySpan<byte>)new byte[21]
	{
		44, 32, 119, 114, 105, 116, 101, 95, 111, 112,
		116, 105, 111, 110, 58, 32, 70, 108, 117, 115,
		104
	};

	/// <summary>"<c>, open_mode: 0x</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogOpenMode => (global::System.ReadOnlySpan<byte>)new byte[15]
	{
		44, 32, 111, 112, 101, 110, 95, 109, 111, 100,
		101, 58, 32, 48, 120
	};

	/// <summary>"<c>, path: "</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogPath => (global::System.ReadOnlySpan<byte>)new byte[9] { 44, 32, 112, 97, 116, 104, 58, 32, 34 };

	/// <summary>"<c>", new_path: "</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogNewPath => (global::System.ReadOnlySpan<byte>)new byte[14]
	{
		34, 44, 32, 110, 101, 119, 95, 112, 97, 116,
		104, 58, 32, 34
	};

	/// <summary>"<c>", entry_type: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogEntryType => (global::System.ReadOnlySpan<byte>)new byte[15]
	{
		34, 44, 32, 101, 110, 116, 114, 121, 95, 116,
		121, 112, 101, 58, 32
	};

	/// <summary>"<c>, name: "</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogName => (global::System.ReadOnlySpan<byte>)new byte[9] { 44, 32, 110, 97, 109, 101, 58, 32, 34 };

	/// <summary>"<c>", commit_option: 0x</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogCommitOption => (global::System.ReadOnlySpan<byte>)new byte[20]
	{
		34, 44, 32, 99, 111, 109, 109, 105, 116, 95,
		111, 112, 116, 105, 111, 110, 58, 32, 48, 120
	};

	/// <summary>"<c>", is_mounted: "</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogIsMounted => (global::System.ReadOnlySpan<byte>)new byte[16]
	{
		34, 44, 32, 105, 115, 95, 109, 111, 117, 110,
		116, 101, 100, 58, 32, 34
	};

	/// <summary>"<c>, applicationid: 0x</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogApplicationId => (global::System.ReadOnlySpan<byte>)new byte[19]
	{
		44, 32, 97, 112, 112, 108, 105, 99, 97, 116,
		105, 111, 110, 105, 100, 58, 32, 48, 120
	};

	/// <summary>"<c>, programid: 0x</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogProgramId => (global::System.ReadOnlySpan<byte>)new byte[15]
	{
		44, 32, 112, 114, 111, 103, 114, 97, 109, 105,
		100, 58, 32, 48, 120
	};

	/// <summary>"<c>, dataid: 0x</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogDataId => (global::System.ReadOnlySpan<byte>)new byte[12]
	{
		44, 32, 100, 97, 116, 97, 105, 100, 58, 32,
		48, 120
	};

	/// <summary>"<c>, bispartitionid: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogBisPartitionId => (global::System.ReadOnlySpan<byte>)new byte[18]
	{
		44, 32, 98, 105, 115, 112, 97, 114, 116, 105,
		116, 105, 111, 110, 105, 100, 58, 32
	};

	/// <summary>"<c>, content_type: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogContentType => (global::System.ReadOnlySpan<byte>)new byte[16]
	{
		44, 32, 99, 111, 110, 116, 101, 110, 116, 95,
		116, 121, 112, 101, 58, 32
	};

	/// <summary>"<c>, contentstorageid: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogContentStorageId => (global::System.ReadOnlySpan<byte>)new byte[20]
	{
		44, 32, 99, 111, 110, 116, 101, 110, 116, 115,
		116, 111, 114, 97, 103, 101, 105, 100, 58, 32
	};

	/// <summary>"<c>, imagedirectoryid: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogImageDirectoryId => (global::System.ReadOnlySpan<byte>)new byte[20]
	{
		44, 32, 105, 109, 97, 103, 101, 100, 105, 114,
		101, 99, 116, 111, 114, 121, 105, 100, 58, 32
	};

	/// <summary>"<c>, gamecard_handle: 0x</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogGameCardHandle => (global::System.ReadOnlySpan<byte>)new byte[21]
	{
		44, 32, 103, 97, 109, 101, 99, 97, 114, 100,
		95, 104, 97, 110, 100, 108, 101, 58, 32, 48,
		120
	};

	/// <summary>"<c>, gamecard_partition: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogGameCardPartition => (global::System.ReadOnlySpan<byte>)new byte[22]
	{
		44, 32, 103, 97, 109, 101, 99, 97, 114, 100,
		95, 112, 97, 114, 116, 105, 116, 105, 111, 110,
		58, 32
	};

	/// <summary>"<c>, mount_host_option: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogMountHostOption => (global::System.ReadOnlySpan<byte>)new byte[21]
	{
		44, 32, 109, 111, 117, 110, 116, 95, 104, 111,
		115, 116, 95, 111, 112, 116, 105, 111, 110, 58,
		32
	};

	/// <summary>"<c>, root_path: "</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogRootPath => (global::System.ReadOnlySpan<byte>)new byte[14]
	{
		44, 32, 114, 111, 111, 116, 95, 112, 97, 116,
		104, 58, 32, 34
	};

	/// <summary>"<c>, userid: 0x</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogUserId => (global::System.ReadOnlySpan<byte>)new byte[12]
	{
		44, 32, 117, 115, 101, 114, 105, 100, 58, 32,
		48, 120
	};

	/// <summary>"<c>, index: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogIndex => (global::System.ReadOnlySpan<byte>)new byte[9] { 44, 32, 105, 110, 100, 101, 120, 58, 32 };

	/// <summary>"<c>, save_data_owner_id: 0x</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogSaveDataOwnerId => (global::System.ReadOnlySpan<byte>)new byte[24]
	{
		44, 32, 115, 97, 118, 101, 95, 100, 97, 116,
		97, 95, 111, 119, 110, 101, 114, 95, 105, 100,
		58, 32, 48, 120
	};

	/// <summary>"<c>, save_data_size: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogSaveDataSize => (global::System.ReadOnlySpan<byte>)new byte[18]
	{
		44, 32, 115, 97, 118, 101, 95, 100, 97, 116,
		97, 95, 115, 105, 122, 101, 58, 32
	};

	/// <summary>"<c>, save_data_journal_size: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogSaveDataJournalSize => (global::System.ReadOnlySpan<byte>)new byte[26]
	{
		44, 32, 115, 97, 118, 101, 95, 100, 97, 116,
		97, 95, 106, 111, 117, 114, 110, 97, 108, 95,
		115, 105, 122, 101, 58, 32
	};

	/// <summary>"<c>, save_data_flags: 0x</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogSaveDataFlags => (global::System.ReadOnlySpan<byte>)new byte[21]
	{
		44, 32, 115, 97, 118, 101, 95, 100, 97, 116,
		97, 95, 102, 108, 97, 103, 115, 58, 32, 48,
		120
	};

	/// <summary>"<c>, savedataid: 0x</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogSaveDataId => (global::System.ReadOnlySpan<byte>)new byte[16]
	{
		44, 32, 115, 97, 118, 101, 100, 97, 116, 97,
		105, 100, 58, 32, 48, 120
	};

	/// <summary>"<c>, savedataspaceid: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogSaveDataSpaceId => (global::System.ReadOnlySpan<byte>)new byte[19]
	{
		44, 32, 115, 97, 118, 101, 100, 97, 116, 97,
		115, 112, 97, 99, 101, 105, 100, 58, 32
	};

	/// <summary>"<c>, save_data_format_type: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogSaveDataFormatType => (global::System.ReadOnlySpan<byte>)new byte[25]
	{
		44, 32, 115, 97, 118, 101, 95, 100, 97, 116,
		97, 95, 102, 111, 114, 109, 97, 116, 95, 116,
		121, 112, 101, 58, 32
	};

	/// <summary>"<c>, save_data_time_stamp: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogSaveDataTimeStamp => (global::System.ReadOnlySpan<byte>)new byte[24]
	{
		44, 32, 115, 97, 118, 101, 95, 100, 97, 116,
		97, 95, 116, 105, 109, 101, 95, 115, 116, 97,
		109, 112, 58, 32
	};

	/// <summary>"<c>, save_data_commit_id: 0x</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogSaveDataCommitId => (global::System.ReadOnlySpan<byte>)new byte[25]
	{
		44, 32, 115, 97, 118, 101, 95, 100, 97, 116,
		97, 95, 99, 111, 109, 109, 105, 116, 95, 105,
		100, 58, 32, 48, 120
	};

	/// <summary>"<c>, restore_flag: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogRestoreFlag => (global::System.ReadOnlySpan<byte>)new byte[16]
	{
		44, 32, 114, 101, 115, 116, 111, 114, 101, 95,
		102, 108, 97, 103, 58, 32
	};

	/// <summary>"<c>sdk_version: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogSdkVersion => (global::System.ReadOnlySpan<byte>)new byte[13]
	{
		115, 100, 107, 95, 118, 101, 114, 115, 105, 111,
		110, 58, 32
	};

	/// <summary>"<c>, spec: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogSpec => (global::System.ReadOnlySpan<byte>)new byte[8] { 44, 32, 115, 112, 101, 99, 58, 32 };

	/// <summary>"<c>NX</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogNx => (global::System.ReadOnlySpan<byte>)new byte[2] { 78, 88 };

	/// <summary>"<c>, program_index: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogProgramIndex => (global::System.ReadOnlySpan<byte>)new byte[17]
	{
		44, 32, 112, 114, 111, 103, 114, 97, 109, 95,
		105, 110, 100, 101, 120, 58, 32
	};

	/// <summary>"<c>, for_system: true</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogForSystem => (global::System.ReadOnlySpan<byte>)new byte[18]
	{
		44, 32, 102, 111, 114, 95, 115, 121, 115, 116,
		101, 109, 58, 32, 116, 114, 117, 101
	};

	/// <summary>"<c>"FS_ACCESS: { </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogLineStart => (global::System.ReadOnlySpan<byte>)new byte[13]
	{
		70, 83, 95, 65, 67, 67, 69, 83, 83, 58,
		32, 123, 32
	};

	/// <summary>"<c> }\n</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogLineEnd => (global::System.ReadOnlySpan<byte>)new byte[3] { 32, 125, 10 };

	/// <summary>"<c>start: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogStart => (global::System.ReadOnlySpan<byte>)new byte[7] { 115, 116, 97, 114, 116, 58, 32 };

	/// <summary>"<c>, end: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogEnd => (global::System.ReadOnlySpan<byte>)new byte[7] { 44, 32, 101, 110, 100, 58, 32 };

	/// <summary>"<c>, result: 0x</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogResult => (global::System.ReadOnlySpan<byte>)new byte[12]
	{
		44, 32, 114, 101, 115, 117, 108, 116, 58, 32,
		48, 120
	};

	/// <summary>"<c>, handle: 0x</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogHandle => (global::System.ReadOnlySpan<byte>)new byte[12]
	{
		44, 32, 104, 97, 110, 100, 108, 101, 58, 32,
		48, 120
	};

	/// <summary>"<c>, priority: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogPriority => (global::System.ReadOnlySpan<byte>)new byte[12]
	{
		44, 32, 112, 114, 105, 111, 114, 105, 116, 121,
		58, 32
	};

	/// <summary>"<c>, function: "</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogFunction => (global::System.ReadOnlySpan<byte>)new byte[13]
	{
		44, 32, 102, 117, 110, 99, 116, 105, 111, 110,
		58, 32, 34
	};

	/// <summary>"<c>, cachestoragelist_handle: 0x</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogCacheStorageListHandle => (global::System.ReadOnlySpan<byte>)new byte[29]
	{
		44, 32, 99, 97, 99, 104, 101, 115, 116, 111,
		114, 97, 103, 101, 108, 105, 115, 116, 95, 104,
		97, 110, 100, 108, 101, 58, 32, 48, 120
	};

	/// <summary>"<c>, infobuffercount: 0x</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogInfoBufferCount => (global::System.ReadOnlySpan<byte>)new byte[25]
	{
		44, 32, 105, 110, 102, 111, 98, 117, 102, 102,
		101, 114, 99, 111, 117, 110, 116, 58, 32, 48,
		120, 60, 47, 99, 62
	};

	/// <summary>"<c>, cache_storage_count: </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogCacheStorageCount => (global::System.ReadOnlySpan<byte>)new byte[23]
	{
		44, 32, 99, 97, 99, 104, 101, 95, 115, 116,
		111, 114, 97, 103, 101, 95, 99, 111, 117, 110,
		116, 58, 32
	};
}
