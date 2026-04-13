namespace DevTrack.Application.Services;

public sealed class RequestError(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}
