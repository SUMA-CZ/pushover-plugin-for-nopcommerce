namespace Nop.Plugin.Misc.Pushover;

/// <summary>
/// Every text an admin sees or receives (Q-3). English only
/// </summary>
public static class PushoverResources
{
    public const string EnumPrefix = "Enums.Nop.Plugin.Misc.Pushover";

    private const string P = PushoverDefaults.ResourcePrefix;

    public static Dictionary<string, string> English => new()
    {
        // connection
        [P + "Connection"] = "Connection",
        [P + "Fields.AppToken"] = "Application token",
        [P + "Fields.AppToken.Hint"] = "API token of the Pushover application that sends the alerts (pushover.net, Your Applications).",
        [P + "Fields.UserKey"] = "User or group key",
        [P + "Fields.UserKey.Hint"] = "Pushover user key of the recipient, or a group key to reach several people.",
        [P + "Fields.Enabled"] = "Enabled",
        [P + "Fields.Enabled.Hint"] = "Master switch. When off, nothing is queued and nothing is sent.",
        [P + "Fields.LastError"] = "Last send error",
        [P + "Fields.LastError.Hint"] = "The last error Pushover or the network reported while sending alerts.",
        [P + "Fields.Quota"] = "Remaining monthly messages",
        [P + "Fields.Quota.Hint"] = "As reported by Pushover with the last message sent.",
        [P + "Quota.Value"] = "{0} of {1}, resets {2}",
        [P + "Quota.Unknown"] = "Not reported yet",
        [P + "Quota.Paused"] = "Sending paused until {0}: monthly quota used up",
        [P + "LastError.None"] = "None",
        [P + "LastError.Value"] = "{0} ({1})",
        [P + "Test"] = "Send test message",
        [P + "Test.Hint"] = "Sends a message at once with the token and key in the form, without saving them.",
        [P + "Test.Title"] = "Test message",
        [P + "Test.Text"] = "Pushover alerts for {0} are set up correctly.",
        [P + "Test.Sent"] = "Test message sent.",
        [P + "Test.Failed"] = "Test message failed: {0}",
        [P + "Test.MissingKeys"] = "Enter the application token and the user key first.",

        // alerts
        [P + "Alerts"] = "Alerts",
        [P + "Fields.IncludeCustomerName"] = "Include customer name",
        [P + "Fields.IncludeCustomerName.Hint"] = "Adds the customer's full name (the billing name for a guest order) to order, shipment and customer alerts. No e-mail, phone or address is ever sent.",
        [P + "Fields.PushesPerRun"] = "Pushes per run",
        [P + "Fields.PushesPerRun.Hint"] = "At most this many pushes each time the sender runs (about every minute). Higher priority goes first; the rest are suppressed and one more push says how many.",
        [P + "Fields.RepeatWindowMinutes"] = "Repeat window (minutes)",
        [P + "Fields.RepeatWindowMinutes.Hint"] = "An alert identical to one sent within this many minutes is not sent again. 0 turns this off.",
        [P + "Fields.HistoryDays"] = "History days",
        [P + "Fields.HistoryDays.Hint"] = "History rows older than this many days are deleted.",
        [P + "Fields.Range"] = "Enter a whole number from {0} to {1}.",
        [P + "EventAlerts.Alert"] = "Alert",
        [P + "EventAlerts.Enabled"] = "On",
        [P + "EventAlerts.Priority"] = "Priority",
        [P + "EventAlerts.Sound"] = "Sound",
        [P + "Sound.Default"] = "Recipient's default",
        [P + "Sound.Note"] = "A sound has no effect at lowest and low priority.",
        [P + "Sound.ListUnavailable"] = "The list of sounds could not be read from Pushover ({0}); saved choices are shown as they are.",

        // log rules
        [P + "LogRules"] = "Log rules",
        [P + "Fields.SkipNotFoundErrors"] = "Do not send 'Not found' 404 error logs",
        [P + "Fields.SkipNotFoundErrors.Hint"] = "Skips the error entries nopCommerce writes for a missing page (\"Error 404...\") before any rule is checked.",
        [P + "LogRules.Info"] = "Each run of the sender reads the system-log entries added since the previous run. Rules are checked from the top; the first enabled rule that matches decides, and an entry matching no rule is not sent. Priority \"Do not send\" mutes what a rule matches, so a rule placed above a broader one can silence a known noisy message.",
        [P + "LogRules.Name"] = "Name",
        [P + "LogRules.MinLevel"] = "Minimum level",
        [P + "LogRules.Contains"] = "Message contains",
        [P + "LogRules.Priority"] = "Priority",
        [P + "LogRules.Sound"] = "Sound",
        [P + "LogRules.Enabled"] = "On",
        [P + "LogRules.Add"] = "Add rule",
        [P + "LogRules.AddPreset"] = "Add rule for {0}",
        [P + "LogRules.Remove"] = "Remove",
        [P + "LogRules.MoveUp"] = "Move up",
        [P + "LogRules.MoveDown"] = "Move down",
        [P + "LogRules.None"] = "No rules: nothing from the system log is sent.",
        [P + "LogRules.NameRequired"] = "Every rule needs a name.",
        [P + "LogRules.TooLong"] = "The rules are too long to be saved; remove some or shorten their texts.",

        // history
        [P + "History"] = "History",
        [P + "History.CreatedOn"] = "Created",
        [P + "History.Kind"] = "Kind",
        [P + "History.Title"] = "Title",
        [P + "History.Text"] = "Text",
        [P + "History.Priority"] = "Priority",
        [P + "History.Status"] = "Status",
        [P + "History.Attempts"] = "Attempts",
        [P + "History.Count"] = "Count",
        [P + "History.Error"] = "Error",

        // texts of the pushes
        [P + "Alert.OrderPlaced"] = "New order {0}, {1}",
        [P + "Alert.OrderPaid"] = "Order {0} paid, {1}",
        [P + "Alert.OrderCancelled"] = "Order {0} cancelled, {1}",
        [P + "Alert.OrderRefunded"] = "Order {0} refunded, {1}",
        [P + "Alert.ShipmentSent"] = "Order {0} shipped, {1}",
        [P + "Alert.ShipmentDelivered"] = "Order {0} delivered, {1}",
        [P + "Alert.CustomerRegistered"] = "New customer registered",
        [P + "Alert.WithCustomerName"] = "{0}, {1}",
        [P + "Alert.WithCount"] = "{0} ({1}×)",
        [P + "LogAlert.Title"] = "{0} – {1}",
        [P + "Summary.Text"] = "{0} more alerts suppressed",
        [P + "Suppressed.Repeat"] = "Same alert already sent within the repeat window",
        [P + "Suppressed.Cap"] = "Over the limit of pushes per run",
        [P + "Error.QuotaPaused"] = "Monthly Pushover quota used up; sending paused until {0} UTC",

        // enums
        [EnumPrefix + ".Domain.AlertPriority.DoNotSend"] = "Do not send",
        [EnumPrefix + ".Domain.AlertPriority.Lowest"] = "Lowest (no notification)",
        [EnumPrefix + ".Domain.AlertPriority.Low"] = "Low (silent)",
        [EnumPrefix + ".Domain.AlertPriority.Normal"] = "Normal",
        [EnumPrefix + ".Domain.AlertPriority.High"] = "High (bypasses quiet hours)",
        [EnumPrefix + ".Domain.MessageKind.Event"] = "Event",
        [EnumPrefix + ".Domain.MessageKind.Log"] = "Log",
        [EnumPrefix + ".Domain.MessageKind.Test"] = "Test",
        [EnumPrefix + ".Domain.MessageKind.Summary"] = "Summary",
        [EnumPrefix + ".Domain.MessageStatus.Queued"] = "Queued",
        [EnumPrefix + ".Domain.MessageStatus.Sent"] = "Sent",
        [EnumPrefix + ".Domain.MessageStatus.Failed"] = "Failed",
        [EnumPrefix + ".Domain.MessageStatus.Suppressed"] = "Suppressed",
        [EnumPrefix + ".Domain.EventAlertType.OrderPlaced"] = "Order placed",
        [EnumPrefix + ".Domain.EventAlertType.OrderPaid"] = "Order paid",
        [EnumPrefix + ".Domain.EventAlertType.OrderCancelled"] = "Order cancelled",
        [EnumPrefix + ".Domain.EventAlertType.OrderRefunded"] = "Order refunded",
        [EnumPrefix + ".Domain.EventAlertType.ShipmentSent"] = "Shipment sent",
        [EnumPrefix + ".Domain.EventAlertType.ShipmentDelivered"] = "Shipment delivered",
        [EnumPrefix + ".Domain.EventAlertType.CustomerRegistered"] = "Customer registered"
    };
}
