using System;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace LibHac.FsSrv;

[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
[DefaultMember("Item")]
internal ref struct _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SpanArray3<T>
{
	private global::System.ReadOnlySpan<T> _0;

	private global::System.ReadOnlySpan<T> _1;

	private global::System.ReadOnlySpan<T> _2;

	public int Length => 3;

	public global::System.ReadOnlySpan<T> this[int index] => index switch
	{
		0 => _0, 
		1 => _1, 
		2 => _2, 
		_ => throw new IndexOutOfRangeException("index"), 
	};

	public _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SpanArray3(global::System.ReadOnlySpan<T> span0, global::System.ReadOnlySpan<T> span1, global::System.ReadOnlySpan<T> span2)
	{
		_0 = span0;
		_1 = span1;
		_2 = span2;
	}
}
