namespace LibHac.Lr;

public static class ResultLr
{
	public const int ModuleLr = 8;

	/// <summary>Error code: 2008-0001; Inner value: 0x208</summary>
	public static Result.Base ResolverNotFound => new Result.Base(8, 1);

	/// <summary>Error code: 2008-0002; Inner value: 0x408</summary>
	public static Result.Base ProgramNotFound => new Result.Base(8, 2);

	/// <summary>Error code: 2008-0003; Inner value: 0x608</summary>
	public static Result.Base DataNotFound => new Result.Base(8, 3);

	/// <summary>Error code: 2008-0004; Inner value: 0x808</summary>
	public static Result.Base UnknownResolver => new Result.Base(8, 4);

	/// <summary>Error code: 2008-0005; Inner value: 0xa08</summary>
	public static Result.Base ApplicationNotFound => new Result.Base(8, 5);

	/// <summary>Error code: 2008-0006; Inner value: 0xc08</summary>
	public static Result.Base HtmlDocumentNotFound => new Result.Base(8, 6);

	/// <summary>Error code: 2008-0007; Inner value: 0xe08</summary>
	public static Result.Base AddOnContentNotFound => new Result.Base(8, 7);

	/// <summary>Error code: 2008-0008; Inner value: 0x1008</summary>
	public static Result.Base ControlNotFound => new Result.Base(8, 8);

	/// <summary>Error code: 2008-0009; Inner value: 0x1208</summary>
	public static Result.Base LegalInformationNotFound => new Result.Base(8, 9);

	/// <summary>Error code: 2008-0010; Inner value: 0x1408</summary>
	public static Result.Base DebugProgramNotFound => new Result.Base(8, 10);

	/// <summary>Error code: 2008-0090; Inner value: 0xb408</summary>
	public static Result.Base TooManyRegisteredPaths => new Result.Base(8, 90);
}
