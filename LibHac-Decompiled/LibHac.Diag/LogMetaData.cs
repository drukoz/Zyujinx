using System;
using System.Runtime.CompilerServices;
using LibHac.Common;

namespace LibHac.Diag;

[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
public ref struct LogMetaData
{
	public SourceInfo SourceInfo;

	public U8Span ModuleName;

	public LogSeverity Severity;

	public int Verbosity;

	public bool UseDefaultLocaleCharset;

	public global::System.Span<byte> AdditionalData;
}
