namespace MedCare.Domain.Queues;
public enum QueueStatus
{
    Waiting = 1,
    Called = 2,
    InProgress = 3,
    Completed = 4,
    Skipped = 5,
    Cancelled = 6
}
