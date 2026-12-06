namespace MedCare.Domain.FollowUps;

public enum FollowUpStatus
{
    /// <summary>The doctor asked for a follow-up and it has not been fulfilled yet.</summary>
    Open = 1,
    /// <summary>An appointment has been booked for it.</summary>
    Scheduled = 2,
    Completed = 3,
    Cancelled = 4
}

public enum FollowUpPriceType
{
    Free = 1,
    /// <summary>A fixed price replaces the service price.</summary>
    Fixed = 2,
    /// <summary>A percentage (0-100) is taken off the service price.</summary>
    Discount = 3
}
