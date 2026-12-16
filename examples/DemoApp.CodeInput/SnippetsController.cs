using System.Text.Json;

namespace DemoApp.CodeInput;

/// <summary>
/// Backing state for compact form code fields, server JSON payload validation, and read-only snippet blocks.
/// </summary>
internal sealed partial class SnippetsController : UIControllerBase
{
    public const string FormId = "snippets-form";

    private const string DefaultWebhookJson = /*lang=json,strict*/ """
        {
          "event": "deploy.completed",
          "service": "billing-api",
          "region": "eu-west",
          "replicas": 12
        }
        """;

    private const string DefaultEnvText = """
        ORVANE_REGION=eu-west
        ORVANE_TIMEOUT_SECONDS=30
        ORVANE_LOG_LEVEL=Information
        """;

    [RecursiveMember]
    public partial string WebhookJson { get; set; } = DefaultWebhookJson;

    [RecursiveMember]
    public partial string EnvVariables { get; set; } = DefaultEnvText;

    [RecursiveMember]
    public partial UIPhrase Status { get; set; } = new("code-demo.snippets.status.ready");

    [RecursiveMember]
    public partial UIColorStyle StatusTone { get; set; } = UIColorStyle.Muted;

    [UICommand]
    public void ValidatePayload()
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(WebhookJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                StatusTone = UIColorStyle.Danger;
                Status = UIPhrase.Of("code-demo.snippets.status.invalid", ("reason", "Root element must be a JSON object."));
                return;
            }

            var count = 0;
            foreach (JsonProperty _ in document.RootElement.EnumerateObject())
                count++;

            StatusTone = UIColorStyle.Success;
            Status = UIPhrase.Of("code-demo.snippets.status.valid", ("keys", count));
        }
        catch (JsonException exception)
        {
            StatusTone = UIColorStyle.Danger;
            Status = UIPhrase.Of("code-demo.snippets.status.invalid", ("reason", exception.Message));
        }
    }

    [UICommand]
    public UICommandResult ResetDefaults()
    {
        WebhookJson = DefaultWebhookJson;
        EnvVariables = DefaultEnvText;
        StatusTone = UIColorStyle.Muted;
        Status = new UIPhrase("code-demo.snippets.status.ready");
        return UICommandResult.Ok([new DiscardFormEffect(FormId)]);
    }
}
