namespace Wrblo.SAL.Shared.Entities;

public static class PaymentStatusExtensions
{
    public static bool CanTransitionTo(this PaymentStatus current, PaymentStatus next) =>
        current switch
        {
            PaymentStatus.Pending => next is PaymentStatus.Succeeded
                or PaymentStatus.Failed
                or PaymentStatus.Cancelled,
            PaymentStatus.Succeeded => next == PaymentStatus.Refunded,
            _ => false
        };
}