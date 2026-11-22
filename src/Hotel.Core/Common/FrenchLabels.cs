#nullable enable

using System;
using System.Globalization;
using Hotel.Core.Enums;

namespace Hotel.Core.Common;

public static class FrenchLabels
{
    public static string Of(ReservationStatus status) => status switch
    {
        ReservationStatus.Pending => "En attente",
        ReservationStatus.Confirmed => "Confirmée",
        ReservationStatus.Cancelled => "Annulée",
        ReservationStatus.Completed => "Terminée",
        _ => status.ToString()
    };

    public static string Of(RoomStatus status) => status switch
    {
        RoomStatus.Available => "Disponible",
        RoomStatus.Maintenance => "En maintenance",
        RoomStatus.OutOfService => "Hors service",
        _ => status.ToString()
    };

    public static string Of(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "Espèces",
        PaymentMethod.Card => "Carte",
        PaymentMethod.Transfer => "Virement",
        PaymentMethod.Cheque => "Chèque",
        _ => method.ToString()
    };

    public static string Of(UserRole role) => role switch
    {
        UserRole.Admin => "Administrateur",
        UserRole.Employee => "Employé",
        _ => role.ToString()
    };

    public static string Of(AlertType type) => type switch
    {
        AlertType.ArrivalToday => "Arrivée aujourd'hui",
        AlertType.DepartureToday => "Départ aujourd'hui",
        AlertType.PendingPayment => "Paiement en attente",
        AlertType.UnconfirmedReservation => "Réservation non confirmée",
        _ => type.ToString()
    };

    public static string Money(decimal amount)
    {
        var culture = CultureInfo.GetCultureInfo("fr-FR");
        return amount.ToString("N2", culture) + " MAD";
    }

    public static string Date(DateOnly date) => date.ToString("dd/MM/yyyy", CultureInfo.GetCultureInfo("fr-FR"));
}
