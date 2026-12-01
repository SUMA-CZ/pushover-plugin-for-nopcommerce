using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Shipping;
using Nop.Plugin.Misc.Pushover.Domain;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Events;
using Nop.Services.Logging;
using Nop.Services.Orders;

namespace Nop.Plugin.Misc.Pushover.Services;

/// <summary>
/// The seven event alerts (EVT-1). Each handler only adds a row to the outbox; a failure is logged and swallowed,
/// so it never reaches the customer or stops the order (EVT-6, Q-1)
/// </summary>
public class EventConsumer :
    IConsumer<OrderPlacedEvent>,
    IConsumer<OrderPaidEvent>,
    IConsumer<OrderStatusChangedEvent>,
    IConsumer<OrderRefundedEvent>,
    IConsumer<ShipmentSentEvent>,
    IConsumer<ShipmentDeliveredEvent>,
    IConsumer<CustomerRegisteredEvent>
{
    private readonly AlertQueue _alertQueue;
    private readonly AlertTexts _texts;
    private readonly IAddressService _addressService;
    private readonly ICustomerService _customerService;
    private readonly ILogger _logger;
    private readonly IOrderService _orderService;
    private readonly IPriceFormatter _priceFormatter;
    private readonly ISettingService _settingService;

    public EventConsumer(AlertQueue alertQueue,
        AlertTexts texts,
        IAddressService addressService,
        ICustomerService customerService,
        ILogger logger,
        IOrderService orderService,
        IPriceFormatter priceFormatter,
        ISettingService settingService)
    {
        _alertQueue = alertQueue;
        _texts = texts;
        _addressService = addressService;
        _customerService = customerService;
        _logger = logger;
        _orderService = orderService;
        _priceFormatter = priceFormatter;
        _settingService = settingService;
    }

    public Task HandleEventAsync(OrderPlacedEvent eventMessage) =>
        QueueOrderAlertAsync(EventAlertType.OrderPlaced, eventMessage.Order, null);

    public Task HandleEventAsync(OrderPaidEvent eventMessage) =>
        QueueOrderAlertAsync(EventAlertType.OrderPaid, eventMessage.Order, null);

    public Task HandleEventAsync(OrderStatusChangedEvent eventMessage)
    {
        // EVT-2: every change to Cancelled, whoever made it
        if (eventMessage.Order?.OrderStatus != OrderStatus.Cancelled || eventMessage.PreviousOrderStatus == OrderStatus.Cancelled)
            return Task.CompletedTask;
        return QueueOrderAlertAsync(EventAlertType.OrderCancelled, eventMessage.Order, null);
    }

    public Task HandleEventAsync(OrderRefundedEvent eventMessage) =>
        QueueOrderAlertAsync(EventAlertType.OrderRefunded, eventMessage.Order, eventMessage.Amount);

    public Task HandleEventAsync(ShipmentSentEvent eventMessage) =>
        QueueShipmentAlertAsync(EventAlertType.ShipmentSent, eventMessage.Shipment);

    public Task HandleEventAsync(ShipmentDeliveredEvent eventMessage) =>
        QueueShipmentAlertAsync(EventAlertType.ShipmentDelivered, eventMessage.Shipment);

    public Task HandleEventAsync(CustomerRegisteredEvent eventMessage) =>
        SafeAsync(EventAlertType.CustomerRegistered, async (settings, alert) =>
        {
            var customer = eventMessage.Customer;
            if (customer == null)
                return;

            var store = await _texts.GetStoreAsync(customer.RegisteredInStoreId);
            var text = await _texts.GetAsync("Alert.CustomerRegistered");
            if (settings.IncludeCustomerName)
                text = await WithNameAsync(text, await _customerService.GetCustomerFullNameAsync(customer));

            await _alertQueue.QueueAsync(MessageKind.Event, store?.Name, text,
                AlertTexts.AdminUrl(store, $"Customer/Edit/{customer.Id}"), alert.Priority, alert.Sound);
        });

    private Task QueueShipmentAlertAsync(EventAlertType type, Shipment shipment) =>
        SafeAsync(type, async (settings, alert) =>
        {
            if (shipment == null)
                return;
            var order = await _orderService.GetOrderByIdAsync(shipment.OrderId);
            if (order == null)
                return;

            await QueueAsync(settings, alert, order, null, $"Order/ShipmentDetails/{shipment.Id}");
        });

    private Task QueueOrderAlertAsync(EventAlertType type, Order order, decimal? refundedAmount) =>
        SafeAsync(type, async (settings, alert) =>
        {
            if (order == null)
                return;

            await QueueAsync(settings, alert, order, refundedAmount, $"Order/Edit/{order.Id}");
        });

    private async Task QueueAsync(PushoverSettings settings, EventAlertConfig alert, Order order, decimal? refundedAmount, string adminPath)
    {
        var store = await _texts.GetStoreAsync(order.StoreId);

        // amounts in the currency the customer paid in
        var amount = (refundedAmount ?? order.OrderTotal) * order.CurrencyRate;
        var formatted = await _priceFormatter.FormatPriceAsync(amount, true, order.CustomerCurrencyCode, false, await _texts.GetLanguageIdAsync());

        var text = await _texts.GetAsync($"Alert.{alert.Type}", order.CustomOrderNumber, formatted);
        if (settings.IncludeCustomerName)
            text = await WithNameAsync(text, await GetCustomerNameAsync(order));

        await _alertQueue.QueueAsync(MessageKind.Event, store?.Name, text, AlertTexts.AdminUrl(store, adminPath), alert.Priority, alert.Sound);
    }

    /// <summary>
    /// Full name of the customer; for a guest order, or a customer without a name, the billing name (EVT-4)
    /// </summary>
    private async Task<string> GetCustomerNameAsync(Order order)
    {
        var customer = await _customerService.GetCustomerByIdAsync(order.CustomerId);
        if (customer != null && !await _customerService.IsGuestAsync(customer))
        {
            var name = await _customerService.GetCustomerFullNameAsync(customer);
            if (!string.IsNullOrWhiteSpace(name))
                return name;
        }

        var address = await _addressService.GetAddressByIdAsync(order.BillingAddressId);
        return address == null ? string.Empty : $"{address.FirstName} {address.LastName}".Trim();
    }

    private async Task<string> WithNameAsync(string text, string name) =>
        string.IsNullOrWhiteSpace(name) ? text : await _texts.GetAsync("Alert.WithCustomerName", text, name.Trim());

    /// <summary>
    /// Runs the handler when the plugin is active and the alert is switched on; never throws
    /// </summary>
    private async Task SafeAsync(EventAlertType type, Func<PushoverSettings, EventAlertConfig, Task> handler)
    {
        try
        {
            var settings = await _settingService.LoadSettingAsync<PushoverSettings>();
            if (!settings.IsActive())
                return;
            var alert = settings.GetEventAlerts().FirstOrDefault(a => a.Type == type);
            if (alert?.Enabled != true)
                return;

            await handler(settings, alert);
        }
        catch (Exception exception)
        {
            try
            {
                await _logger.ErrorAsync($"{PushoverDefaults.LogPrefix} Alert '{type}' could not be queued: {exception.Message}", exception);
            }
            catch
            {
                // the order must go on
            }
        }
    }
}
