using ShopFlow.Application.Common.Helpers;

namespace ShopFlow.UnitTests.Application;

public sealed class SlugHelperTests
{
    [Theory]
    [InlineData("Apple AirPods Pro 2. Nesil Şarj Kutusu", "apple-airpods-pro-2-nesil-sarj-kutusu")]
    [InlineData("Öğrenci İndirimli Çanta & Cüzdan", "ogrenci-indirimli-canta-cuzdan")]
    [InlineData("  Çoklu---Boşluk   Testi  ", "coklu-bosluk-testi")]
    public void Generate_ShouldNormalizeTurkishCharactersToSeoSlug(string input, string expected)
    {
        var result = SlugHelper.Generate(input);
        Assert.Equal(expected, result);
    }
}