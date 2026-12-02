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
        // page
        [P + "Title"] = "Pushover alerts",
        [P + "Unsaved"] = "Unsaved changes",
        [P + "Unsaved.Leave"] = "You have unsaved changes. Leave the page?",

        // status
        [P + "Status"] = "Status",
        [P + "Status.Active"] = "Active",
        [P + "Status.Active.Text"] = "Alerts are being sent",
        [P + "Status.Off"] = "Off",
        [P + "Status.Off.Text"] = "Nothing is queued or sent",
        [P + "Status.MissingKeys"] = "Not set up",
        [P + "Status.MissingKeys.Text"] = "Enter the token and the key below",
        [P + "Status.Paused"] = "Paused",
        [P + "Status.Paused.Text"] = "Monthly quota used up, until {0}",
        [P + "Status.KeysRejected"] = "Keys refused",
        [P + "Status.KeysRejected.Text"] = "Pushover refused the token or the key; correct them, or send a successful test message",
        [P + "Quota"] = "Monthly messages left",
        [P + "Quota.Value"] = "{0} of {1}",
        [P + "Quota.Resets"] = "Resets {0}",
        [P + "Quota.Unknown"] = "Shown after the first push",
        [P + "Last24h"] = "Last 24 hours",
        [P + "Last24h.Sent"] = "{0} sent",
        [P + "Last24h.Details"] = "{0} failed · {1} suppressed · {2} waiting",
        [P + "LastError"] = "Last send error",
        [P + "LastError.None"] = "None",

        // connection
        [P + "Connection"] = "Connection",
        [P + "Setup.Title"] = "Connect the plugin to Pushover",
        [P + "Setup.Step1"] = "Sign in at <a href=\"https://pushover.net\" target=\"_blank\" rel=\"noopener\">pushover.net</a> and copy <b>Your User Key</b> from the front page. To reach several people, create a group and use its key.",
        [P + "Setup.Step2"] = "<a href=\"https://pushover.net/apps/build\" target=\"_blank\" rel=\"noopener\">Create an application</a> (for example \"Shop alerts\") and copy its <b>API token</b>.",
        [P + "Setup.Step3"] = "Paste both below, click <b>Send test message</b>, then <b>Save</b>.",
        [P + "Fields.AppToken"] = "Application token",
        [P + "Fields.AppToken.Hint"] = "API token of the Pushover application that sends the alerts (pushover.net, Your Applications).",
        [P + "Fields.UserKey"] = "User or group key",
        [P + "Fields.UserKey.Hint"] = "Pushover user key of the recipient, or a group key to reach several people.",
        [P + "Fields.Enabled"] = "Send alerts",
        [P + "Fields.Enabled.Hint"] = "Master switch. When off, nothing is queued and nothing is sent.",
        [P + "ShowKey"] = "Show or hide",
        [P + "Test"] = "Send test message",
        [P + "Test.Hint"] = "Sends a message at once with the token and key in the form, without saving them.",
        [P + "Test.Sending"] = "Sending...",
        [P + "Test.Text"] = "Pushover alerts for {0} are set up correctly.",
        [P + "Test.Sent"] = "Sent. Check your phone.",
        [P + "Test.Failed"] = "Failed: {0}",
        [P + "Test.MissingKeys"] = "Enter the application token and the user key first.",

        // event alerts
        [P + "Alerts"] = "Order and customer alerts",
        [P + "Fields.IncludeCustomerName"] = "Include customer names in notifications",
        [P + "Fields.IncludeCustomerName.Hint"] = "Adds the customer's full name (the billing name for a guest order). No e-mail, phone or address is ever sent.",
        [P + "EventAlerts.Alert"] = "Alert type",
        [P + "EventAlerts.Priority"] = "Priority",
        [P + "EventAlerts.Sound"] = "Sound",
        [P + "Sound.Default"] = "Recipient's default",
        [P + "Sound.NoEffect"] = "No sound at this priority",
        [P + "Sound.ListUnavailable"] = "The list of sounds could not be read from Pushover ({0}); saved choices are shown as they are.",

        // log rules
        [P + "LogRules"] = "Log alerts",
        [P + "LogRules.Info"] = "Forwards system logs as push notifications. First matching rule decides, a log entry matching no rules is not sent.",
        [P + "LogRules.More"] = "More information",
        [P + "LogRules.Details"] = "The log is read about once a minute; only entries added since the last run are checked, never older than 1 hour. Any plugin's entries can be pushed: give the rule a \"Message contains\" text, such as the plugin's prefix \"[GoPay]\". To silence a known noisy message, put a rule with priority \"Do not send\" above a broader one. The plugin's own entries start with \"[Pushover]\" and are never pushed.",
        [P + "Fields.SkipNotFoundErrors"] = "Skip \"page not found\" errors",
        [P + "Fields.SkipNotFoundErrors.Hint"] = "Skips the entries nopCommerce writes for a missing page (\"Error 404...\") before any rule is checked.",
        [P + "LogRules.Name"] = "Name",
        [P + "LogRules.MinLevel"] = "Level at least",
        [P + "LogRules.Contains"] = "Message contains",
        [P + "LogRules.Contains.Any"] = "any message",
        [P + "LogRules.Priority"] = "Priority",
        [P + "LogRules.Sound"] = "Sound",
        [P + "LogRules.Add"] = "Add rule",
        [P + "LogRules.AddPreset"] = "Add rule for {0}",
        [P + "LogRules.NewName"] = "New rule",
        [P + "LogRules.Remove"] = "Remove",
        [P + "LogRules.MoveUp"] = "Move up",
        [P + "LogRules.MoveDown"] = "Move down",
        [P + "LogRules.None"] = "No rules: nothing from the system log is sent.",
        [P + "LogRules.NameRequired"] = "Every rule needs a name.",
        [P + "LogRules.TooLong"] = "The rules are too long to be saved; remove some or shorten their texts.",

        // limits
        [P + "Limits"] = "Flood protection and history",
        [P + "Fields.PushesPerRun"] = "Pushes per minute",
        [P + "Fields.PushesPerRun.Hint"] = "At most this many pushes each time the sender runs (about every minute). Higher priority goes first; the rest are suppressed and one more push says how many.",
        [P + "Fields.PushesPerRun.Help"] = "More are held back; one extra push says how many. Identical log alerts arriving together are always sent as one with a count.",
        [P + "Fields.RepeatWindowMinutes"] = "Repeat window",
        [P + "Fields.RepeatWindowMinutes.Hint"] = "A log alert identical to one sent within this many minutes is not sent again. 0 turns this off.",
        [P + "Fields.RepeatWindowMinutes.Help"] = "A log alert identical to one already sent within this time is not sent again. 0 turns this off.",
        [P + "Fields.RepeatWindowMinutes.OverHistory"] = "The repeat window cannot be longer than the history is kept.",
        [P + "Fields.HistoryDays"] = "Keep history",
        [P + "Fields.HistoryDays.Hint"] = "History rows older than this many days are deleted.",
        [P + "Unit.Pushes"] = "pushes",
        [P + "Unit.Minutes"] = "minutes",
        [P + "Unit.Days"] = "days",
        [P + "Fields.Range"] = "Enter a whole number from {0} to {1}.",

        // history
        [P + "History"] = "History",
        [P + "History.AllStatuses"] = "All statuses",
        [P + "History.CreatedOn"] = "Created",
        [P + "History.Alert"] = "Alert",
        [P + "History.Kind"] = "Kind",
        [P + "History.Priority"] = "Priority",
        [P + "History.Status"] = "Status",
        [P + "History.Attempts"] = "{0} attempts",
        [P + "History.Open"] = "Open",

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
        [P + "Error.KeysRejected"] = "Pushover refused the application token or the user key; sending stopped until they are corrected",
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
