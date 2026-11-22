#nullable enable

using System;

namespace Hotel.Core.Exceptions;

public class ValidationFailedException : Exception
{
    public ValidationFailedException()
    {
    }

    public ValidationFailedException(string message) : base(message)
    {
    }

    public ValidationFailedException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
