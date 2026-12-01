namespace Nop.Plugin.Misc.Pushover.Domain;

/// <summary>
/// Pushover priority; the values are Pushover's. DoNotSend exists only for log rules (LOG-3)
/// </summary>
public enum AlertPriority
{
    DoNotSend = -99,
    Lowest = -2,
    Low = -1,
    Normal = 0,
    High = 1
}

public enum MessageKind
{
    Event = 1,
    Log = 2,
    Test = 3,

    /// <summary>
    /// "N more alerts suppressed" (FLD-3)
    /// </summary>
    Summary = 4
}

public enum MessageStatus
{
    Queued = 1,
    Sent = 2,
    Failed = 3,
    Suppressed = 4
}

/// <summary>
/// The event alerts of EVT-1
/// </summary>
public enum EventAlertType
{
    OrderPlaced = 1,
    OrderPaid = 2,
    OrderCancelled = 3,
    OrderRefunded = 4,
    ShipmentSent = 5,
    ShipmentDelivered = 6,
    CustomerRegistered = 7
}
