namespace Philosophers.Shared;

public static class ExitCodes
{
    public const int Success = 0;
    public const int InvalidArguments = 1;
    public const int MissingDependency = 2;
    public const int StarvationDetected = 3;
    public const int UnexpectedError = 99;
}
