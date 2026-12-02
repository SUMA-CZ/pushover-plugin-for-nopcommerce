# Pushover alerts for nopCommerce

A nopCommerce 5.00 plugin (`Misc.Pushover`) that sends [Pushover](https://pushover.net) alerts to the shop owner:

- about orders, shipments and new customers (nopCommerce events), and
- about problems written to nopCommerce's system log, by the shop or by any plugin.

Alerts go to the owner only, never to customers. Other plugins need no reference to this one: whatever they write to
the system log can be pushed.

## Features

- Alerts for orders (placed, paid, cancelled, refunded), shipments (sent, delivered) and new customers, each with its
  own on/off switch, priority and sound
- System-log alerts by ordered rules: level, message text, priority and sound, or "Do not send" to mute known noise
- Ready-made log rules for known plugins
- Custom Pushover sounds and group keys
- Links from order, shipment and customer alerts to their admin pages
- Customer names in alerts are optional; no e-mail, phone or address is sent
- Flood protection: identical alerts merged, repeats suppressed, pushes per run capped
- Retries when Pushover does not answer; sending pauses when the monthly quota is used up
- Configuration page with status, remaining quota, test message and history of all alerts

## Requirements

- nopCommerce 5.00
- a [Pushover](https://pushover.net) account

## Install

1. Build `Nop.Plugin.Misc.Pushover` below the `src` folder of nopCommerce (for example
   `src/Plugins/Nop.Plugin.Misc.Pushover`), or pass `-p:NopSrcDir=<path to src>`. The output goes to
   `Presentation/Nop.Web/Plugins/Misc.Pushover`.
2. Admin → Configuration → Local plugins → "Pushover alerts" → Install, then restart.
3. Configure (below). The page opens from Configuration → Local plugins, or from the "Pushover alerts" link in
   the Configuration menu.

Installing creates the `PushoverMessage` table, the schedule task "Pushover alerts", the settings with one log rule
("Errors") and the texts. Uninstalling removes all of them.

## Pushover setup

1. Sign in at pushover.net. Your **user key** is on the front page. To reach several people, create a group and
   use its **group key** instead.
2. Under "Your Applications", create an application (for example "Shop alerts") and copy its **API token**.
3. In the plugin's configuration page: paste the token and the key, leave "Send alerts" on, click **Send test
   message** (it uses the values in the form and shows Pushover's own error text if it fails), then **Save**.

The Status section shows the plugin's status, the remaining monthly messages as Pushover reports them, the alerts of
the last 24 hours by status and the last send error.

Sounds: each alert and each log rule has a sound. "Recipient's default" sends none, so the phone's own Pushover
setting applies. The other choices are read from Pushover for the token, including custom sounds uploaded to the
account that owns the application. A sound has no effect at lowest and low priority.

## How alerts are sent

Handling an event or reading the log only adds a row to the outbox. The schedule task "Pushover alerts" runs every
60 seconds and sends; an alert therefore arrives up to about a minute after its cause. The period can be changed
under System → Schedule tasks (applied after an application restart).

- Pushover refuses a message (wrong key, …): marked failed with Pushover's text, not repeated.
- No answer or a server error: repeated on the next runs, 5 attempts in all.
- Monthly quota used up: sending pauses until Pushover's reset time; alerts meanwhile are marked failed.
- Flood guard, per run: identical alerts (same title and text) are sent as one with a count; an alert identical to
  one sent within the repeat window (10 minutes) is suppressed; at most 10 pushes per run, higher priority first,
  the rest suppressed and summarised in one more push.
- History: every alert with its status, on the configuration page. Rows older than 30 days are deleted.

The cap, the repeat window and the history days are settings on the page.

## Event alerts

| Alert | Installed |
| --- | --- |
| Order placed | on, normal |
| Order paid | on, normal |
| Order cancelled (by the admin, the customer or auto-cancel) | on, normal |
| Order refunded (full or partial; the text gives the amount) | on, normal |
| Shipment sent | off, normal |
| Shipment delivered | off, normal |
| Customer registered | off, normal |

Title: the store's name. Text: e.g. "New order 1234, 2 490 Kč". With "Include customer names in
notifications" on, the customer's full name is added (the billing name for a guest order); no e-mail, phone or address
is ever sent. Each alert links to its admin page. Texts are language resources (`Plugins.Misc.Pushover.Alert.*`) in
the default admin language; the plugin ships English only.

## Log rules

Each run reads the system-log entries added since the previous run (never entries older than 1 hour) and checks
them against an ordered list of rules: name, minimum level, optional "message contains" text (case is ignored),
priority, sound, on/off. The first enabled rule that matches decides; an entry matching no rule is not sent.

- Priority "Do not send" mutes what a rule matches: place it above a broader rule to silence a known noisy message.
- "Skip 'page not found' errors" (on by default) skips nopCommerce's `Error 404…` entries before any rule.
- The plugin's own entries start with `[Pushover]` and are never pushed.
- Installed rule: "Errors" — level Error and above, high priority.

### Prefixes for other plugins

A plugin whose problems should be pushed writes them to the system log with a fixed prefix at the start of the
message. For known plugins, the rule list offers a ready-made rule with the prefix filled in, shown only while that
plugin is installed:

| Plugin (system name) | Prefix |
| --- | --- |
| GoPay (`Payments.GoPay`) | `[GoPay]` |
| Zaslat (`Suma.Shipping.Zaslat`) | `[Zaslat]` |

For example `[GoPay] Payment 3051234567 for order 1234 failed: …`. Any other prefix works with a manually added rule.

## Tests

`Nop.Plugin.Misc.Pushover.Tests` (NUnit) covers rule matching, the flood guard, text cutting, send results and the
Pushover client against a fake HTTP handler. Build it below nopCommerce's `src` folder like the plugin (for example
`src/Tests/Nop.Plugin.Misc.Pushover.Tests`) and run `dotnet test`.

The requirements are in [SPEC.md](SPEC.md); comments in the code refer to them by ID.

## Licence

[MIT](LICENSE), © SUMA. The Pushover name and logo belong to Pushover, LLC and are not covered by it.
