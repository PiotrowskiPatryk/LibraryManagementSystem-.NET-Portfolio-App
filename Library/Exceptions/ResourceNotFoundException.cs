namespace Library.Exceptions;

/// <summary>
/// Thrown when a requested resource cannot be found.
/// Maps to HTTP 404 Not Found.
/// </summary>
public class ResourceNotFoundException : Exception
{
    public ResourceNotFoundException(string message) : base(message)
    {
    }

    public ResourceNotFoundException(string resourceType, int resourceId)
        : base($"{resourceType} with ID {resourceId} not found")
    {
    }

    public ResourceNotFoundException(string resourceType, string resourceId)
        : base($"{resourceType} with ID {resourceId} not found")
    {
    }
}
