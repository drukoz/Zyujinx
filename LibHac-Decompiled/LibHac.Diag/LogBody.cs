using System;
using System.Runtime.CompilerServices;
using LibHac.Common;

namespace LibHac.Diag;

[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
public ref struct LogBody
{
	public U8Span Message;

	public bool IsHead;

	public bool IsTail;
}
