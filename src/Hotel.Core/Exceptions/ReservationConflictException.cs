#nullable enable

using System;

namespace Hotel.Core.Exceptions;

public class ReservationConflictException : Exception
{
    public ReservationConflictException()
    {
    }

    public ReservationConflictException(string message) : base(message)
    {
    }

    public ReservationConflictException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
