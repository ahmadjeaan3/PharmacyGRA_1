using PharmacyProjectGRA.Domain.Common;

namespace PharmacyProjectGRA.Tests;

public sealed class MedicineNameNormalizerTests
{
    [Theory]
    [InlineData("أُوغْمِنْتِين", "اوغمنتين")]
    [InlineData("  أوجمنتين  625 mg ", "اوجمنتين 625 mg")]
    [InlineData("بـانادول", "بانادول")]
    [InlineData("ASPIRIN 100 mg", "aspirin 100 mg")]
    public void Normalize_ProducesStableArabicAndLatinSearchValue(string input, string expected)
    {
        Assert.Equal(expected, MedicineNameNormalizer.Normalize(input));
    }

    [Fact]
    public void Normalize_RemovesPunctuationWithoutJoiningWords()
    {
        Assert.Equal("panadol extra", MedicineNameNormalizer.Normalize("Panadol-Extra"));
    }
}
