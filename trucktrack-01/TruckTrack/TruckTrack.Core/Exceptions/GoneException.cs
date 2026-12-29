namespace TruckTrack.Core.Exceptions;

public class GoneException : AppException
{
    public GoneException(string message) : base(message, 410) { }
}