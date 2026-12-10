using PartnerPortal.Application.Workspace;
using PartnerPortal.Domain.Entities;
using Xunit;

namespace PartnerPortal.Tests;

public sealed class RewardPolicyTests
{
    private static RewardTerms Rule(int id, int? partner, string service, int month, decimal percent) =>
        new() { Id = id, PartnerId = partner, Service = service, EffectiveFrom = new(2026, month, 1), Percent = percent };
    [Fact]
    public void PersonalAndServiceScopesTakePriorityBeforeVersionDate()
    {
        RewardTerms[] rules = [Rule(1, null, "", 1, 5), Rule(2, null, "WAREHOUSE", 1, 10), Rule(3, 17, "", 1, 12),
            Rule(4, 17, "WAREHOUSE", 1, 15), Rule(5, 17, "WAREHOUSE", 3, 20), Rule(6, 18, "WAREHOUSE", 1, 99)];
        var february = new DateTime(2026, 2, 10, 0, 0, 0, DateTimeKind.Utc);
        Assert.Equal(4, RewardPolicy.Select(rules, 17, "WAREHOUSE", february)!.Id);
        Assert.Equal(3, RewardPolicy.Select(rules, 17, "OTHER", february)!.Id);
        Assert.Equal(2, RewardPolicy.Select(rules, 19, "WAREHOUSE", february)!.Id);
        Assert.Equal(1, RewardPolicy.Select(rules, 19, null, february)!.Id);
        Assert.Equal(5, RewardPolicy.Select(rules, 17, "WAREHOUSE", february.AddMonths(2))!.Id);
        Assert.Null(RewardPolicy.Select(rules, 19, "WAREHOUSE", february.AddYears(-1)));
    }
    [Fact]
    public void AmountUsesConfirmedPaymentOrExplicitFixedSumWithFinancialRounding()
    {
        Assert.Equal(10.01m, RewardPolicy.Amount(new() { Percent = 10 }, 100.05m));
        Assert.Equal(250m, RewardPolicy.Amount(new() { Calculation = "Fixed", FixedAmount = 250 }, 1000));
    }
}
