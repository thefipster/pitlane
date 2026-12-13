using Microsoft.Extensions.DependencyInjection;
using Pitlane.Application;
using Pitlane.Application.Formatting;

namespace Pitlane.Tests.Formatting;

public class FormattingRegistrationTests
{
    [Fact]
    public void Registered_formatter_uses_the_configured_currency_and_culture()
    {
        using var provider = new ServiceCollection()
            .AddPitlaneFormatting(currency: "USD", culture: "en-US")
            .BuildServiceProvider();

        Assert.Equal("$1,234.56", provider.GetRequiredService<PitlaneFormatter>().Money(1234.56m));
    }
}
