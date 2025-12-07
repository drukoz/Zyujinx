namespace LibHac.Fs;

public enum OperationId
{
	FillZero = 0,
	DestroySignature = 1,
	InvalidateCache = 2,
	QueryRange = 3,
	QueryUnpreparedRange = 4,
	QueryLazyLoadCompletionRate = 5,
	SetLazyLoadPriority = 6,
	ReadyLazyLoadFile = 10001
}
