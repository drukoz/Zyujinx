using System;
using LibHac.Common;

namespace LibHac.Sm;

public interface IServiceObject : global::System.IDisposable
{
	Result GetServiceObject(ref SharedRef<global::System.IDisposable> outServiceObject);
}
