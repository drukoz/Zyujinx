using System.Runtime.CompilerServices;

namespace LibHac.Common;

public static class ResultLibHac
{
	public const int ModuleLibHac = 428;

	/// <summary>Error code: 2428-0001; Range: 1-49; Inner value: 0x3ac</summary>
	public static Result.Base InvalidArgument => new Result.Base(428, 1, 49);

	/// <summary>Error code: 2428-0002; Inner value: 0x5ac</summary>
	public static Result.Base NullArgument => new Result.Base(428, 2);

	/// <summary>Error code: 2428-0003; Inner value: 0x7ac</summary>
	public static Result.Base ArgumentOutOfRange => new Result.Base(428, 3);

	/// <summary>Error code: 2428-0004; Inner value: 0x9ac</summary>
	public static Result.Base BufferTooSmall => new Result.Base(428, 4);

	/// <summary>Error code: 2428-0051; Inner value: 0x67ac</summary>
	public static Result.Base ServiceNotInitialized => new Result.Base(428, 51);

	/// <summary>Error code: 2428-0101; Inner value: 0xcbac</summary>
	public static Result.Base NotImplemented => new Result.Base(428, 101);

	/// <summary>Error code: 2428-1000; Range: 1000-1999; Inner value: 0x7d1ac</summary>
	public static Result.Base InvalidData
	{
		[MethodImpl(256)]
		get
		{
			return new Result.Base(428, 1000, 1999);
		}
	}

	/// <summary>Error code: 2428-1001; Range: 1001-1019; Inner value: 0x7d3ac</summary>
	public static Result.Base InvalidInitialProcessData
	{
		[MethodImpl(256)]
		get
		{
			return new Result.Base(428, 1001, 1019);
		}
	}

	/// <summary>Error code: 2428-1002; Range: 1002-1009; Inner value: 0x7d5ac</summary>
	public static Result.Base InvalidKip
	{
		[MethodImpl(256)]
		get
		{
			return new Result.Base(428, 1002, 1009);
		}
	}

	/// <summary>The size of the KIP file was smaller than expected.<br />Error code: 2428-1003; Inner value: 0x7d7ac</summary>
	public static Result.Base InvalidKipFileSize => new Result.Base(428, 1003);

	/// <summary>The magic value of the KIP file was not KIP1.<br />Error code: 2428-1004; Inner value: 0x7d9ac</summary>
	public static Result.Base InvalidKipMagic => new Result.Base(428, 1004);

	/// <summary>The size of the compressed KIP segment was smaller than expected.<br />Error code: 2428-1005; Inner value: 0x7dbac</summary>
	public static Result.Base InvalidKipSegmentSize => new Result.Base(428, 1005);

	/// <summary>An error occurred while decompressing a KIP segment.<br />Error code: 2428-1006; Inner value: 0x7ddac</summary>
	public static Result.Base KipSegmentDecompressionFailed => new Result.Base(428, 1006);

	/// <summary>Error code: 2428-1010; Range: 1010-1019; Inner value: 0x7e5ac</summary>
	public static Result.Base InvalidIni
	{
		[MethodImpl(256)]
		get
		{
			return new Result.Base(428, 1010, 1019);
		}
	}

	/// <summary>The size of the INI file was smaller than expected.<br />Error code: 2428-1011; Inner value: 0x7e7ac</summary>
	public static Result.Base InvalidIniFileSize => new Result.Base(428, 1011);

	/// <summary>The magic value of the INI file was not INI1.<br />Error code: 2428-1012; Inner value: 0x7e9ac</summary>
	public static Result.Base InvalidIniMagic => new Result.Base(428, 1012);

	/// <summary>The INI had an invalid process count.<br />Error code: 2428-1013; Inner value: 0x7ebac</summary>
	public static Result.Base InvalidIniProcessCount => new Result.Base(428, 1013);

	/// <summary>Error code: 2428-1020; Range: 1020-1039; Inner value: 0x7f9ac</summary>
	public static Result.Base InvalidPackage2
	{
		[MethodImpl(256)]
		get
		{
			return new Result.Base(428, 1020, 1039);
		}
	}

	/// <summary>Error code: 2428-1021; Inner value: 0x7fbac</summary>
	public static Result.Base InvalidPackage2HeaderSignature => new Result.Base(428, 1021);

	/// <summary>Error code: 2428-1022; Inner value: 0x7fdac</summary>
	public static Result.Base InvalidPackage2MetaSizeA => new Result.Base(428, 1022);

	/// <summary>Error code: 2428-1023; Inner value: 0x7ffac</summary>
	public static Result.Base InvalidPackage2MetaSizeB => new Result.Base(428, 1023);

	/// <summary>Error code: 2428-1024; Inner value: 0x801ac</summary>
	public static Result.Base InvalidPackage2MetaKeyGeneration => new Result.Base(428, 1024);

	/// <summary>Error code: 2428-1025; Inner value: 0x803ac</summary>
	public static Result.Base InvalidPackage2MetaMagic => new Result.Base(428, 1025);

	/// <summary>Error code: 2428-1026; Inner value: 0x805ac</summary>
	public static Result.Base InvalidPackage2MetaEntryPointAlignment => new Result.Base(428, 1026);

	/// <summary>Error code: 2428-1027; Inner value: 0x807ac</summary>
	public static Result.Base InvalidPackage2MetaPayloadAlignment => new Result.Base(428, 1027);

	/// <summary>Error code: 2428-1028; Inner value: 0x809ac</summary>
	public static Result.Base InvalidPackage2MetaPayloadSizeAlignment => new Result.Base(428, 1028);

	/// <summary>Error code: 2428-1029; Inner value: 0x80bac</summary>
	public static Result.Base InvalidPackage2MetaTotalSize => new Result.Base(428, 1029);

	/// <summary>Error code: 2428-1030; Inner value: 0x80dac</summary>
	public static Result.Base InvalidPackage2MetaPayloadSize => new Result.Base(428, 1030);

	/// <summary>Error code: 2428-1031; Inner value: 0x80fac</summary>
	public static Result.Base InvalidPackage2MetaPayloadsOverlap => new Result.Base(428, 1031);

	/// <summary>Error code: 2428-1032; Inner value: 0x811ac</summary>
	public static Result.Base InvalidPackage2MetaEntryPointNotFound => new Result.Base(428, 1032);

	/// <summary>Error code: 2428-1033; Inner value: 0x813ac</summary>
	public static Result.Base InvalidPackage2PayloadCorrupted => new Result.Base(428, 1033);

	/// <summary>Error code: 2428-1040; Range: 1040-1059; Inner value: 0x821ac</summary>
	public static Result.Base InvalidPackage1
	{
		[MethodImpl(256)]
		get
		{
			return new Result.Base(428, 1040, 1059);
		}
	}

	/// <summary>Error code: 2428-1041; Inner value: 0x823ac</summary>
	public static Result.Base InvalidPackage1SectionSize => new Result.Base(428, 1041);

	/// <summary>Error code: 2428-1042; Inner value: 0x825ac</summary>
	public static Result.Base InvalidPackage1MarikoBodySize => new Result.Base(428, 1042);

	/// <summary>Error code: 2428-1043; Inner value: 0x827ac</summary>
	public static Result.Base InvalidPackage1Pk11Size => new Result.Base(428, 1043);

	/// <summary>Error code: 2428-2000; Range: 2000-2199; Inner value: 0xfa1ac</summary>
	public static Result.Base PreconditionViolation
	{
		[MethodImpl(256)]
		get
		{
			return new Result.Base(428, 2000, 2199);
		}
	}

	/// <summary>Error code: 2428-2001; Range: 2001-2019; Inner value: 0xfa3ac</summary>
	public static Result.Base UnsupportedOperation
	{
		[MethodImpl(256)]
		get
		{
			return new Result.Base(428, 2001, 2019);
		}
	}

	/// <summary>The package1 type doesn't support calculating a MAC over its pk11. Only modern Erista package1s support this.<br />Error code: 2428-2002; Inner value: 0xfa5ac</summary>
	public static Result.Base UnsupportedCalculateMacForPackage1 => new Result.Base(428, 2002);

	/// <summary>Error code: 2428-2050; Range: 2050-2069; Inner value: 0x1005ac</summary>
	public static Result.Base KeyNotFound
	{
		[MethodImpl(256)]
		get
		{
			return new Result.Base(428, 2050, 2069);
		}
	}

	/// <summary>Error code: 2428-2051; Inner value: 0x1007ac</summary>
	public static Result.Base Package1MacKeyNotFound => new Result.Base(428, 2051);
}
