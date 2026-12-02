# Pushover alerts plugin for nopCommerce — specification

Version 1.0, for nopCommerce 5.00. Built on the [Pushover Message API](https://pushover.net/api).

Requirements carry an ID (EVT-1, LOG-3…); comments in the code point at them.

## 1. Purpose

A free, open-source nopCommerce plugin that sends Pushover alerts to the shop owner: about orders, shipments and new
customers, and about problems written to nopCommerce's system log by the shop or by any plugin.

- Alerts go to the owner only. Customers never receive anything from this plugin.
- No other plugin has to know this one exists. A plugin that wants its problems pushed writes them to the system log.

## 2. Terms

- **Owner** — whoever receives the pushes: one Pushover user key or group key, the same for all stores.
- **Alert** — one message the plugin wants to push. It has a title, a text, a priority and optionally a link and a
  sound.
- **Event alert** — an alert raised by something happening in the shop (section 4).
- **Log alert** — an alert raised by an entry in nopCommerce's system log (section 5).
- **Outbox** — the plugin's table of alerts waiting to be sent and already handled. It is also the history (section 8).
- **Sender** — the scheduled task that reads the system log, applies the flood guard and sends the outbox.
- **Priority** — Pushover's: lowest (no notification), low (silent), normal, high (bypasses quiet hours).

## 3. Settings

One set of settings for the whole installation; no per-store overrides.

- **SET-1** Application token, user/group key, and a master on/off switch. Keys live in nopCommerce settings,
  never in code, and are never written to the system log or the history.
- **SET-2** "Send test message" button. It uses the values currently in the form, sends at once (not through
  the outbox) and shows Pushover's own error text when the send fails.
- **SET-3** With the master switch off, or the token or key missing, nothing is queued and nothing is sent.
- **SET-4** The configuration page shows the plugin's status, the last send error, the remaining monthly Pushover
  quota as reported by Pushover, and the number of alerts of the last 24 hours by status.
- **SET-5** Sounds. Every event alert (EVT-1) and every log rule (LOG-2) has a sound dropdown. Its first
  choice, the default, is "recipient's default": no sound is sent and the owner's own Pushover setting applies. The
  other choices are read from Pushover for the configured application token: the built-in sounds and any custom
  sounds uploaded to the Pushover account that owns the application. When the list cannot be read, saved choices are
  kept and shown as they are; the page waits for it 3 seconds at most. The page notes that a sound has no effect at lowest and low priority.
- **SET-6** The configuration page opens from Local plugins and from a link in the admin's Configuration menu.

## 4. Event alerts

- **EVT-1** The alerts below, each with its own on/off switch, its own priority (lowest to high) and its own
  sound (SET-5).

| Alert | nopCommerce event | Default |
| --- | --- | --- |
| Order placed | `OrderPlacedEvent` | on, normal |
| Order paid | `OrderPaidEvent` | on, normal |
| Order cancelled | `OrderStatusChangedEvent`, when the status changes to Cancelled | on, normal |
| Order refunded | `OrderRefundedEvent` (full or partial; the text gives the amount) | on, normal |
| Shipment sent | `ShipmentSentEvent` | off, normal |
| Shipment delivered | `ShipmentDeliveredEvent` | off, normal |
| Customer registered | `CustomerRegisteredEvent` | off, normal |

- **EVT-2** "Order cancelled" fires for every cancellation: by the admin, by the customer, and by
  nopCommerce's auto-cancel of unpaid orders. The event does not say who cancelled.
- **EVT-3** Title: the store's name. Text: one fixed sentence per alert; for orders and shipments with the order
  number and the order total (or refunded amount), e.g. "New order 1234, 2 490 Kč". Texts are nopCommerce
  language resources, in the default admin language.
- **EVT-4** A setting "Include customer name", off by default. When on, event alerts add the customer's full
  name (the billing name for a guest order). No e-mail, phone or address is ever sent.
- **EVT-5** Each event alert links to the matching admin page (order, shipment, customer).
- **EVT-6** Handling an event only adds a row to the outbox. It makes no call to Pushover, and a failure in
  it never reaches the customer or stops the order.

## 5. Log alerts

- **LOG-1** On each run the sender reads the system-log entries added since its previous run and checks them
  against the rules. It does not replace or wrap nopCommerce's logger.
- **LOG-2** Rules form an ordered list. Each rule has: a name, a minimum level (debug to fatal), an optional
  "message contains" text, a priority, a sound (SET-5), and an on/off switch. The first enabled rule that matches
  decides; an entry matching no rule is not sent.
- **LOG-3** A rule's priority can be "do not send", so that a known noisy message can be muted by a rule
  placed above a broader one.
- **LOG-4** Installed with one rule: "Errors" — level error and above, high priority, on.
- **LOG-5** Presets. When a plugin the Pushover plugin knows is installed, the rule list offers a ready-made
  rule for it, with that plugin's log prefix already filled in; the admin only sets level, priority and on/off.
  The known plugins are listed in the [README](README.md#prefixes-for-other-plugins). They are recognised by system
  name only; there is no code reference in either direction.
- **LOG-6** Title: the level and the default store's name. Text: the entry's short message, cut to Pushover's
  1024 characters. The link opens the entry in the admin system log.
- **LOG-7** The plugin's own log entries are never turned into alerts.
- **LOG-8** After installation, and after any pause of the sender, entries older than 1 hour are skipped, so
  a restart does not push a backlog. Deleting entries or clearing the log never pushes an entry again.
- **LOG-9** A checkbox above the rules, "Skip 'page not found' errors", on by default. When on, log entries starting
  with "Error 404" (nopCommerce's entry for a missing page, written at error level) are skipped before any rule is
  checked.

## 6. Sending

- **SND-1** The sender runs as a nopCommerce schedule task, every 60 seconds by default. An alert therefore
  arrives up to about a minute after its cause; the admin can change the period under Schedule tasks (nopCommerce
  applies a changed period after an application restart).
- **SND-2** An alert is sent when Pushover answers HTTP 200 with status 1. Pushover refuses the message (HTTP 4xx, or
  another status): the alert is marked failed with Pushover's error text and
  is not retried.
- **SND-3** Pushover does not answer, answers with a server error, or the answer is not Pushover's: the run stops. The
  alert stays queued and is retried on later runs, up to 5 attempts, then marked failed; alerts not attempted stay
  queued.
- **SND-4** Monthly quota used up (HTTP 429): sending pauses until the reset time Pushover reports. Alerts
  queued meanwhile are marked failed; one entry goes to the system log. Saving another token, or a successful test
  message with the saved one, ends the pause.
- **SND-5** A send failure is written to the system log at most once per run, and never produces an alert
  (LOG-7).
- **SND-6** Titles, texts and links longer than Pushover's limits (250, 1024, 512 characters) are cut, not
  rejected. The count of merged alerts (FLD-1) is never cut off. Messages are plain text.
- **SND-7** A run starts no push later than 30 seconds after its start; the rest stays queued for the next run. Each
  alert's result is saved right after its push.
- **SND-8** Pushover refuses the token or the user key: sending stops and alerts queued meanwhile are marked failed,
  until other keys are saved or a test message with the saved ones succeeds.

## 7. Flood guard

Counted per sender run. FLD-1 and FLD-2 do not apply to event alerts: each stands for a different event, even when the
texts are the same.

- **FLD-1** Identical alerts (same title and text) waiting in the same run are sent as one, with the count.
- **FLD-2** An alert identical to one sent in the last 10 minutes is not sent again; it is recorded as
  suppressed. The window is a setting; it cannot be longer than the history is kept (HIS-2).
- **FLD-3** At most 10 pushes per run; the number is a setting. Higher priority goes first, then older.
  The rest are recorded as suppressed and one push says "N more alerts suppressed", linking to the history. While
  Pushover does not answer, nothing is suppressed by the cap. A summary not yet sent takes the next number in.

## 8. History

- **HIS-1** A read-only list on the plugin's admin page: created, kind (event, log, test, summary), title, text,
  priority, status (queued, sent, failed, suppressed), attempts, error text.
- **HIS-2** Rows older than 30 days are deleted by the sender. The number of days is a setting.

## 9. Install, uninstall, qualities

- **INS-1** Installing creates the outbox table, the schedule task, the default settings and rule, and the
  language resources. Uninstalling removes all of them.
- **Q-1** The plugin never affects the shop: an unreachable Pushover, a wrong key or a full quota costs
  alerts, nothing else.
- **Q-2** It replaces no nopCommerce service, so it cannot conflict with another plugin doing so.
- **Q-3** Every text an admin sees or receives is a nopCommerce language resource. The plugin ships English only.
- **Q-4** The numbers in this spec (cap, repeat window, attempts, backlog limit, history days, task period) are
  named constants in one file. Three of them are also settings on the configuration page: the cap (FLD-3), the
  repeat window (FLD-2) and the history days (HIS-2).

## 10. Out of scope

- Pushes to customers.
- Different recipients per store or per alert; several recipients other than through a Pushover group.
- Pushover's emergency priority, device targeting, attachments, HTML.
- Uploading or managing custom sounds; that is done in the Pushover dashboard.
- An editor for alert texts beyond nopCommerce's language resources.
- Other services (Telegram, ntfy, Slack, e-mail, SMS).
- An interface for other plugins to send a push directly.
