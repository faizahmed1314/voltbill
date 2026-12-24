using Notifications.Api;
using VoltBill.Messaging;
using VoltBill.Messaging.Contracts;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.AddRedisClient("cache");
builder.Services.AddSingleton<Notifier>();

builder.AddMessaging();
builder.AddEventConsumer<BillIssued, BillIssuedHandler>("notify.bills");
builder.AddEventConsumer<BillOverdue, BillOverdueHandler>("notify.bills-overdue");
builder.AddEventConsumer<PaymentSucceeded, PaymentSucceededHandler>("notify.payments-succeeded");
builder.AddEventConsumer<PaymentFailed, PaymentFailedHandler>("notify.payments-failed");

var app = builder.Build();

app.MapDefaultEndpoints();

app.Run();
