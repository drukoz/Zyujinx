using System;
using System.Runtime.CompilerServices;

namespace LibHac.Diag;

[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
public ref struct AssertionInfo
{
	public AssertionType AssertionType;

	public string Message;

	public string Condition;

	public string FunctionName;

	public string FileName;

	public int LineNumber;
}
