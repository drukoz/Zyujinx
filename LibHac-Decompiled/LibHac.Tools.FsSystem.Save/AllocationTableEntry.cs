namespace LibHac.Tools.FsSystem.Save;

public struct AllocationTableEntry
{
	public int Prev;

	public int Next;

	public int GetPrev()
	{
		return Prev & 0x7FFFFFFF;
	}

	public int GetNext()
	{
		return Next & 0x7FFFFFFF;
	}

	public bool IsListStart()
	{
		return Prev == -2147483648;
	}

	public bool IsListEnd()
	{
		return (Next & 0x7FFFFFFF) == 0;
	}

	public bool IsMultiBlockSegment()
	{
		return Next < 0;
	}

	public void MakeMultiBlockSegment()
	{
		Next |= -2147483648;
	}

	public void MakeSingleBlockSegment()
	{
		Next &= 2147483647;
	}

	public bool IsSingleBlockSegment()
	{
		return Next >= 0;
	}

	public void MakeListStart()
	{
		Prev = -2147483648;
	}

	public bool IsRangeEntry()
	{
		if (Prev != -2147483648)
		{
			return Prev < 0;
		}
		return false;
	}

	public void MakeRangeEntry()
	{
		Prev |= -2147483648;
	}

	public void SetNext(int value)
	{
		Next = (Next & -2147483648) | value;
	}

	public void SetPrev(int value)
	{
		Prev = value;
	}

	public void SetRange(int startIndex, int endIndex)
	{
		Next = endIndex;
		Prev = startIndex;
		MakeRangeEntry();
	}
}
