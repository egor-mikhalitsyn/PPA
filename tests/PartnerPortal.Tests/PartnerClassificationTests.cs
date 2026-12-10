using System.ComponentModel.DataAnnotations;
using PartnerPortal.Application.Partners;
using PartnerPortal.Domain.Entities;
using Xunit;

namespace PartnerPortal.Tests;

public sealed class PartnerClassificationTests
{
    [Theory]
    [InlineData("Company")]
    [InlineData("Specialist")]
    [InlineData("Referrer")]
    public void PartnerTypeDoesNotRequireCompanyMetrics(string type)
    {
        var request = new UpdatePartnerRequest
        {
            Name = "Synthetic partner", Login = "synthetic",
            AmoPartnerIdentifier = "synthetic", PartnerType = type,
            Category = "Key", Segment = "D",
            CooperationModels = ["Referrals", "Audience"]
        };
        Assert.True(Validator.TryValidateObject(request, new ValidationContext(request), [], true));
    }

    [Fact]
    public void UnsupportedClassificationsAreRejected()
    {
        var request = new UpdatePartnerRequest
        {
            Name = "Synthetic", Login = "synthetic", AmoPartnerIdentifier = "synthetic",
            PartnerType = "Other", Category = "Gold", Segment = "E"
        };
        var errors = new List<ValidationResult>();
        Assert.False(Validator.TryValidateObject(request, new ValidationContext(request), errors, true));
        Assert.Contains(errors, e => e.MemberNames.Contains("PartnerType"));
        Assert.Contains(errors, e => e.MemberNames.Contains("Category"));
        Assert.Contains(errors, e => e.MemberNames.Contains("Segment"));
    }

    [Fact]
    public void LegacyPartnerRemainsUnclassifiedAndChangingTypePreservesOtherDimensions()
    {
        var partner = new Partner();
        Assert.Null(partner.PartnerType);
        Assert.Null(partner.Category);
        Assert.Null(partner.Segment);
        Assert.Empty(partner.CooperationModels);
        partner.Category = "Key"; partner.Segment = "C";
        partner.CooperationModels = ["Products", "Resale"];
        partner.PartnerType = "Referrer";
        Assert.Equal("Key", partner.Category);
        Assert.Equal("C", partner.Segment);
        Assert.Equal(new[] { "Products", "Resale" }, partner.CooperationModels);
    }
}
