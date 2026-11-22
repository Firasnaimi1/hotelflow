#nullable enable

using System;

namespace Hotel.Core.Exceptions;

public class EntityInUseException : Exception
{
    public EntityInUseException()
    {
    }

    public EntityInUseException(string message) : base(message)
    {
    }

    public EntityInUseException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
