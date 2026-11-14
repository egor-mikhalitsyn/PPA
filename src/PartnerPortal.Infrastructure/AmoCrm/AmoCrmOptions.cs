using PartnerPortal.Application.AmoCrm;

namespace PartnerPortal.Infrastructure.AmoCrm;

public sealed class AmoCrmOptions
{
    public bool UseMock { get; set; } = true;
    public PartnerIdentificationMode IdentificationMode { get; set; } = PartnerIdentificationMode.CustomField;
    public string BaseUrl { get; set; } = "";
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
    public string RedirectUri { get; set; } = "";
    public long PartnerFieldId { get; set; }
    public long ServiceFieldId { get; set; }
    public long CustomerNameFieldId { get; set; }
    // A textarea containing confirmed receipt records supports recurring payments without losing earlier receipts.
    public long PaymentRecordsFieldId { get; set; }
    // Alternative mapping for a single immutable receipt per deal. Never configure these as budget/expected-payment fields.
    public long PaymentAmountFieldId { get; set; }
    public long PaymentDateFieldId { get; set; }
    public long PaymentReferenceFieldId { get; set; }
    public int MaxPages { get; set; } = 100;
    public int PollIntervalSeconds { get; set; } = 300;
    public bool PaymentsConfigured => PaymentRecordsFieldId > 0 || PaymentAmountFieldId > 0 && PaymentDateFieldId > 0 && PaymentReferenceFieldId > 0;
    public bool ConnectionConfigured => Uri.TryCreate(BaseUrl, UriKind.Absolute, out var uri)
        && uri.Scheme == "https" && uri.IsDefaultPort && uri.UserInfo == "" && uri.AbsolutePath == "/" && uri.Query == "" && uri.Fragment == ""
        && System.Text.RegularExpressions.Regex.IsMatch(uri.Host, @"^[a-z0-9][a-z0-9-]*\.amocrm\.(ru|com)$")
        && !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret)
        && Uri.TryCreate(RedirectUri, UriKind.Absolute, out var redirect) && redirect.Scheme == "https" && redirect.UserInfo == "";
}
