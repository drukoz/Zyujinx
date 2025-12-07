namespace LibHac.Os.Impl;

public abstract class MultiWaitHolderOfNativeWaitObject : MultiWaitHolderBase
{
	public override TriBool AddToObjectList()
	{
		return TriBool.Undefined;
	}

	public override void RemoveFromObjectList()
	{
	}
}
