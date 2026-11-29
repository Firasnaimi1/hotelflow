#nullable enable

using System;

namespace Hotel.Core.Exceptions;

public sealed class EmailAlreadyUsedException : Exception
{
    public EmailAlreadyUsedException()
    {
    }

    public EmailAlreadyUsedException(string message) : base(message)
    {
    }

    public EmailAlreadyUsedException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
