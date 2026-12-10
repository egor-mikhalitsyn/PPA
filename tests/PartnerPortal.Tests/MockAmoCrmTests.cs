using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PartnerPortal.Application.AmoCrm;
using PartnerPortal.Infrastructure.AmoCrm;
using Xunit;

namespace PartnerPortal.Tests;

public sealed class MockAmoCrmTests
{
    [Theory]
    [InlineData("CustomField")]
    [InlineData("Tag")]
    public async Task PartnersReceiveSeparateLeadCollections(string mode)
    {
        using var provider = CreateProvider(mode);
        using var scope = provider.CreateScope();
        var service = new MockAmoCrmService(mode == "Tag" ? new TagPartnerLeadMatcher() : new CustomFieldPartnerLeadMatcher());
        var first = await service.GetPartnerLeadsAsync(new AmoPartnerReference("17", "PARTNER_VPSVILLE"), default);
        var second = await service.GetPartnerLeadsAsync(new AmoPartnerReference("18", "PARTNER_X"), default);
        Assert.Equal(6, first.Count);
        Assert.Equal(4, second.Count);
        Assert.Empty(first.Select(lead => lead.Id).Intersect(second.Select(lead => lead.Id)));
        Assert.Contains(first, lead => lead.CustomerName == "Romashka LLC" && lead.Service == "SEO");
        Assert.Contains(second, lead => lead.CustomerName == "Orbit Systems");
    }

    [Theory]
    [InlineData("CustomField")]
    [InlineData("Tag")]
    public async Task Partner17CannotRetrievePartner18LeadById(string mode)
    {
        using var provider = CreateProvider(mode);
        using var scope = provider.CreateScope();
        var service = new MockAmoCrmService(mode == "Tag" ? new TagPartnerLeadMatcher() : new CustomFieldPartnerLeadMatcher());
        var partner17 = new AmoPartnerReference("17", "PARTNER_VPSVILLE");
        var partner18 = new AmoPartnerReference("18", "PARTNER_X");
        Assert.Null(await service.GetPartnerLeadByIdAsync(18001, partner17, default));
        Assert.Null(await service.GetPartnerLeadByIdAsync(17001, partner18, default));
        Assert.Equal("Romashka LLC", (await service.GetPartnerLeadByIdAsync(17001, partner17, default))!.CustomerName);
        Assert.Equal("Orbit Systems", (await service.GetPartnerLeadByIdAsync(18001, partner18, default))!.CustomerName);
        Assert.Null(await service.GetPartnerLeadByIdAsync(long.MaxValue, partner17, default));
    }

    [Theory]
    [InlineData("170")]
    [InlineData("7")]
    [InlineData("19")]
    [InlineData("017")]
    public async Task UnknownIdentifiersDoNotPartiallyMatchKnownPartners(string identifier)
    {
        var service = new MockAmoCrmService(new CustomFieldPartnerLeadMatcher());
        Assert.Empty(await service.GetPartnerLeadsAsync(new AmoPartnerReference(identifier), default));
        Assert.Null(await service.GetPartnerLeadByIdAsync(17001, new AmoPartnerReference(identifier), default));
    }

    [Fact]
    public async Task MissingOrUnknownTagDoesNotFallBackToCustomField()
    {
        var service = new MockAmoCrmService(new TagPartnerLeadMatcher());
        foreach (var tag in new string?[] { null, "", "PARTNER_VPS", "partner_vpsville", "PARTNER_UNKNOWN" })
        {
            Assert.Empty(await service.GetPartnerLeadsAsync(new AmoPartnerReference("17", tag), default));
            Assert.Null(await service.GetPartnerLeadByIdAsync(17001, new AmoPartnerReference("17", tag), default));
        }
    }

    [Fact]
    public async Task CustomFieldModeDoesNotTrustTagWhenIdentifiersDisagree()
    {
        var service = new MockAmoCrmService(new CustomFieldPartnerLeadMatcher());
        var leads = await service.GetPartnerLeadsAsync(new AmoPartnerReference("17", "PARTNER_X"), default);
        Assert.Equal(6, leads.Count);
        Assert.Null(await service.GetPartnerLeadByIdAsync(18001, new AmoPartnerReference("17", "PARTNER_X"), default));
    }

    [Fact]
    public void EmptyOrAmbiguousCustomFieldOwnershipFailsClosed()
    {
        var matcher = new CustomFieldPartnerLeadMatcher();
        var partner = new AmoPartnerReference("17", "PARTNER_VPSVILLE");
        foreach (var identifiers in new[] { Array.Empty<string>(), new[] { "17", "18" }, new[] { "17", "17" }, new[] { "" } })
            Assert.False(matcher.BelongsToPartner(new AmoLeadOwnership(identifiers, ["PARTNER_VPSVILLE"]), partner));
        Assert.True(matcher.BelongsToPartner(new AmoLeadOwnership(["17"], []), partner));
        Assert.False(matcher.BelongsToPartner(new AmoLeadOwnership(["17"], []), new AmoPartnerReference("")));
    }

    [Fact]
    public async Task MockHasDeterministicDatesPricesAndStatusReferences()
    {
        var service = new MockAmoCrmService(new CustomFieldPartnerLeadMatcher());
        var leads = await service.GetPartnerLeadsAsync(new AmoPartnerReference("17"), default);
        var again = await service.GetPartnerLeadsAsync(new AmoPartnerReference("17"), default);
        Assert.Equal(leads, again);
        Assert.Equal(leads.OrderByDescending(lead => lead.CreatedAt).Select(lead => lead.Id), leads.Select(lead => lead.Id));
        var statuses = await service.GetStatusesAsync(default);
        Assert.Contains(statuses, status => status.Id == 142);
        Assert.Contains(statuses, status => status.Id == 143);
        Assert.Contains(leads, lead => lead.Price is null);
        Assert.Contains(leads, lead => lead.Price > 0);
        Assert.All(leads, lead =>
        {
            Assert.Equal(DateTimeKind.Utc, lead.CreatedAt.Kind);
            Assert.Equal(DateTimeKind.Utc, lead.UpdatedAt.Kind);
            Assert.True(lead.UpdatedAt >= lead.CreatedAt);
            Assert.Contains(statuses, status => status.Id == lead.AmoStatusId);
        });
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task EmptyPartnerIdentifierIsRejected(string identifier)
    {
        var service = new MockAmoCrmService(new CustomFieldPartnerLeadMatcher());
        await Assert.ThrowsAsync<ArgumentException>(() => service.GetPartnerLeadsAsync(new AmoPartnerReference(identifier), default));
    }

    [Fact]
    public async Task CanceledRequestsAreNotProcessed()
    {
        var service = new MockAmoCrmService(new CustomFieldPartnerLeadMatcher());
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.GetPartnerLeadsAsync(new AmoPartnerReference("17"), cancellation.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.GetPartnerLeadByIdAsync(17001, new AmoPartnerReference("17"), cancellation.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.GetStatusesAsync(cancellation.Token));
    }

    [Fact]
    public void RealModeCannotSilentlyReturnMockDeals()
    {
        using var provider = CreateProvider("CustomField", useMock: false);
        using var scope = provider.CreateScope();
        Assert.Throws<OptionsValidationException>(() => scope.ServiceProvider.GetRequiredService<IOptions<AmoCrmOptions>>().Value);
    }

    [Fact]
    public void UnknownIdentificationModeIsRejected()
    {
        using var provider = CreateProvider("99");
        using var scope = provider.CreateScope();
        Assert.Throws<OptionsValidationException>(() => scope.ServiceProvider.GetRequiredService<IOptions<AmoCrmOptions>>().Value);
    }

    private static ServiceProvider CreateProvider(string mode, bool useMock = true)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["AmoCrm:UseMock"] = useMock.ToString(), ["AmoCrm:IdentificationMode"] = mode
        }).Build();
        return new ServiceCollection().AddAmoCrmIntegration(configuration).BuildServiceProvider();
    }
}
