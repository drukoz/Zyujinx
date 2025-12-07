using System;
using System.Runtime.CompilerServices;

namespace LibHac.Diag.Impl;

[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
internal ref struct LogObserverContext
{
	public LogMetaData MetaData;

	public LogBody Body;
}
