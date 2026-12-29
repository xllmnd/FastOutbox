using System.Diagnostics;

namespace FastOutbox.Core.Diagnostics;

public static class FastOutboxDiagnostics {
    public const string ActivitySourceName = "FastOutbox";
    public static readonly ActivitySource ActivitySource = new(ActivitySourceName, "1.0.0");

    public static Activity? StartPublishActivity(string eventType, Guid messageId) {
        var activity = ActivitySource.StartActivity("FastOutbox.Publish", ActivityKind.Producer);
        activity?.SetTag("messaging.system", "fastoutbox");
        activity?.SetTag("messaging.message.id", messageId.ToString());
        activity?.SetTag("messaging.destination.name", eventType);
        return activity;
    }

    public static Activity? StartProcessActivity(string eventType, Guid messageId, string? parentCorrelationId) {
        // Veritabanından gelen parentId varsa W3C TraceContext olarak bağlar, böylece zincir kopmaz
        ActivityContext.TryParse(parentCorrelationId, null, out var parentContext);

        var activity = ActivitySource.StartActivity(
            "FastOutbox.Process",
            ActivityKind.Consumer,
            parentContext);

        activity?.SetTag("messaging.system", "fastoutbox");
        activity?.SetTag("messaging.message.id", messageId.ToString());
        activity?.SetTag("messaging.destination.name", eventType);
        return activity;
    }
}
