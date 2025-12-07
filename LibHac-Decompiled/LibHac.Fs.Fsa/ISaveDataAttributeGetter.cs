using System;

namespace LibHac.Fs.Fsa;

public interface ISaveDataAttributeGetter : global::System.IDisposable
{
	Result GetSaveDataAttribute(out SaveDataAttribute attribute);
}
