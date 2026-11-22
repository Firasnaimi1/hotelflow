#nullable enable

using System;

namespace Hotel.Core.Exceptions;

public class ReservationStateException : Exception
{
    public ReservationStateException()
    {
    }

    public ReservationStateException(string message) : base(message)
    {
    }

    public ReservationStateException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
