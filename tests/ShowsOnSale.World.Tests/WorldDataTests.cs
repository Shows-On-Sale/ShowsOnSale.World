using System.Reflection;
using ShowsOnSale.World.Models;
using Xunit;

namespace ShowsOnSale.World.Tests;

public class WorldDataTests
{
    [Fact]
    public void GetCountries_ReturnsNonEmptyList()
    {
        // Arrange
        var countries = WorldData.All;

        // Assert
        Assert.NotNull(countries);
        Assert.NotEmpty(countries);
    }

    [Fact]
    public void GetCountry_WithValidCode_ReturnsCountry()
    {
        // Arrange
        var countryCode = "US";

        // Act
        var country = WorldData.GetCountryByCode(countryCode);

        // Assert
        Assert.NotNull(country);
        Assert.Equal(countryCode, country.Iso2);
    }

    [Fact]
    public void GetCountry_WithValidIso3Code_ReturnsCountry()
    {
        // Arrange
        var iso3Code = "USA";

        // Act
        var country = WorldData.GetCountryByCode(iso3Code);

        // Assert
        Assert.NotNull(country);
        Assert.Equal(iso3Code, country.Iso3);
    }

    [Fact]
    public void GetCountry_WithInvalidCode_ReturnsNull()
    {
        // Arrange
        var countryCode = "XX";

        // Act
        var country = WorldData.GetCountryByCode(countryCode);

        // Assert
        Assert.Null(country);
    }

    [Fact]
    public void Country_CoordinateAccessors_ParseStrings()
    {
        var us = WorldData.GetCountryByCode("US")!;

        Assert.NotNull(us.LatitudeValue);
        Assert.NotNull(us.LongitudeValue);
        Assert.Equal(double.Parse(us.Latitude, System.Globalization.CultureInfo.InvariantCulture),
            us.LatitudeValue!.Value, 6);
    }

    [Fact]
    public void StateAndCity_CoordinateAccessors_ParseStrings()
    {
        var ny = WorldData.GetStateByName("US", "New York")!;
        Assert.NotNull(ny.LatitudeValue);
        Assert.NotNull(ny.LongitudeValue);

        var city = ny.Cities.First();
        Assert.NotNull(city.LatitudeValue);
        Assert.NotNull(city.LongitudeValue);
    }

    [Theory]
    [InlineData("US", "NY", "New York")]
    [InlineData("USA", "ca", "California")]
    [InlineData("CA", "ON", "Ontario")]
    [InlineData("AU", "NSW", "New South Wales")]
    public void GetStateByCode_ReturnsState(string countryCode, string stateCode, string expectedName)
    {
        var state = WorldData.GetStateByCode(countryCode, stateCode);

        Assert.NotNull(state);
        Assert.Equal(expectedName, state.Name);
    }

    [Fact]
    public void State_ExposesIso3166_2AndTimeZone()
    {
        var ny = WorldData.GetStateByCode("US", "NY")!;

        Assert.Equal("US-NY", ny.Iso3166_2);
        Assert.Equal("America/New_York", ny.TimeZoneId);
    }

    [Fact]
    public void Countries_HaveValidIsoCodes()
    {
        var invalid = WorldData.All
            .Where(c => !IsUpperLetters(c.Iso2, 2) || !IsUpperLetters(c.Iso3, 3))
            .Select(c => $"{c.Name} (Iso2 \"{c.Iso2}\", Iso3 \"{c.Iso3}\")")
            .ToList();

        Assert.True(invalid.Count == 0, $"Countries with an invalid ISO code: {string.Join(", ", invalid)}");
    }

    [Fact]
    public void Countries_HaveUniqueIsoCodes()
    {
        var duplicates = WorldData.All.GroupBy(c => c.Iso2)
            .Concat(WorldData.All.GroupBy(c => c.Iso3))
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        Assert.True(duplicates.Count == 0, $"ISO codes used by more than one country: {string.Join(", ", duplicates)}");
    }

    [Fact]
    public void States_AllHaveStateCode()
    {
        // Regression guard: an upstream schema rename once blanked every StateCode.
        var missing = WorldData.All
            .SelectMany(c => c.States.Where(s => string.IsNullOrWhiteSpace(s.StateCode)).Select(s => $"{c.Iso2}: {s.Name}"))
            .ToList();

        Assert.True(missing.Count == 0, $"{missing.Count} states have no StateCode: {string.Join(", ", missing.Take(20))}");
    }

    [Fact]
    public void States_HaveUniqueStateCodesWithinCountry()
    {
        // GetStateByCode returns the first match, so a duplicate code would hide the other state.
        var duplicates = WorldData.All
            .SelectMany(c => c.States
                .GroupBy(s => s.StateCode, StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1)
                .Select(g => $"{c.Iso2}-{g.Key} ({string.Join(" / ", g.Select(s => s.Name))})"))
            .ToList();

        Assert.True(duplicates.Count == 0, $"Duplicate state codes: {string.Join(", ", duplicates)}");
    }

    [Fact]
    public void GetCountryByName_WithAlias_Czechia_ReturnsCountry()
    {
        // Arrange
        var alias = "Czechia";

        // Act
        var country = WorldData.GetCountryByName(alias);

        // Assert
        Assert.NotNull(country);
        Assert.Equal("CZ", country.Iso2);
        Assert.Equal("Czech Republic", country.Name);
    }

    [Theory]
    [InlineData("UK", "GB")]
    [InlineData("u.k.", "GB")]
    [InlineData("Britain", "GB")]
    [InlineData("U.S.A.", "US")]
    [InlineData("The Netherlands", "NL")]
    [InlineData("Republic of Ireland", "IE")]
    [InlineData("UAE", "AE")]
    public void GetCountryByName_WithFeedAlias_ReturnsCountry(string alias, string expectedIso2)
    {
        Assert.Equal(expectedIso2, WorldData.GetCountryByName(alias)?.Iso2);
    }

    [Theory]
    [InlineData("GB", "GB")]
    [InlineData(" gbr ", "GB")]
    [InlineData("UK", "GB")]
    [InlineData("Denmark", "DK")]
    [InlineData("Czechia", "CZ")]
    public void ResolveCountry_ReadsACodeThenANameOrAlias(string value, string expectedIso2)
    {
        Assert.Equal(expectedIso2, WorldData.ResolveCountry(value)?.Iso2);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Atlantis")]
    public void ResolveCountry_UnknownOrBlank_ReturnsNull(string? value)
    {
        Assert.Null(WorldData.ResolveCountry(value));
    }

    [Fact]
    public void GetCountryByName_WithAlias_Turkiye_ReturnsCountry()
    {
        // Arrange
        var alias = "Turkiye";

        // Act
        var country = WorldData.GetCountryByName(alias);

        // Assert
        Assert.NotNull(country);
        Assert.Equal("TR", country.Iso2);
        Assert.Equal("Turkey", country.Name);
    }

    [Fact]
    public void GetCountryByName_WithDiacriticTurkiye_ReturnsCountry()
    {
        // Arrange
        var diacriticName = "Türkiye";

        // Act
        var country = WorldData.GetCountryByName(diacriticName);

        // Assert
        Assert.NotNull(country);
        Assert.Equal("TR", country.Iso2);
        Assert.Equal("Turkey", country.Name);
    }

    [Fact]
    public void GetCountryByName_WithTrimAndCase_PreservesContract()
    {
        // Arrange
        var aliasWithWhitespaceAndCase = "  CZECHIA  ";

        // Act
        var country = WorldData.GetCountryByName(aliasWithWhitespaceAndCase);

        // Assert
        Assert.NotNull(country);
        Assert.Equal("CZ", country.Iso2);
    }

    [Fact]
    public void Countries_HaveUniqueAliases()
    {
        // Ensure that no alias collides with another country's name, translation, or alias.
        var allAliases = WorldData.All
            .SelectMany(c => c.Aliases.Select(a => new { Country = c, Alias = a }))
            .ToList();

        var duplicates = allAliases
            .GroupBy(a => a.Alias, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => $"{g.Key} ({string.Join(", ", g.Select(x => x.Country.Iso2))})")
            .ToList();

        Assert.True(duplicates.Count == 0, $"Aliases used by more than one country: {string.Join(", ", duplicates)}");

        // Also ensure no alias collides with any country name or translation
        var collidingWithNames = allAliases
            .Where(a => WorldData.All
                .Where(c => c.Iso2 != a.Country.Iso2)
                .Any(c => string.Equals(c.Name, a.Alias, StringComparison.OrdinalIgnoreCase)
                    || c.Translations.Values.Any(t => string.Equals(t, a.Alias, StringComparison.OrdinalIgnoreCase))))
            .Select(a => $"{a.Alias} (alias for {a.Country.Iso2}, collides with another country)")
            .ToList();

        Assert.True(collidingWithNames.Count == 0, $"Aliases colliding with other countries' names or translations: {string.Join(", ", collidingWithNames)}");
    }

    [Fact]
    public void CountryAliases_KeysAllMatchAKnownCountry()
    {
        // Typo guard: a misspelled ISO2 key in CountryAliases would otherwise be silently dropped.
        var known = WorldData.All.Select(c => c.Iso2).ToHashSet(StringComparer.Ordinal);

        var unknown = ShowsOnSale.World.Data.CountryAliases.Aliases.Keys
            .Where(key => !known.Contains(key))
            .ToList();

        Assert.True(unknown.Count == 0, $"CountryAliases keys matching no country: {string.Join(", ", unknown)}");
    }

    [Fact]
    public void CountryAliases_EveryAliasResolvesToItsKeyCountry()
    {
        // Catches an alias that is shadowed by another country's name or translation, and
        // confirms the table actually reached Country.Aliases.
        var wrong = ShowsOnSale.World.Data.CountryAliases.Aliases
            .SelectMany(entry => entry.Value.Select(alias => new { Iso2 = entry.Key, Alias = alias }))
            .Select(x => new { x.Iso2, x.Alias, Resolved = WorldData.GetCountryByName(x.Alias)?.Iso2 })
            .Where(x => x.Resolved != x.Iso2)
            .Select(x => $"\"{x.Alias}\" expected {x.Iso2} but got {x.Resolved ?? "null"}")
            .ToList();

        Assert.True(wrong.Count == 0, $"Aliases not resolving to their key country: {string.Join(", ", wrong)}");
    }

    [Fact]
    public void CountryAliases_ContainNoAliasEqualToItsCountryName()
    {
        // An alias equal to the canonical Name already matches without the alias — keep the table lean.
        var redundant = WorldData.All
            .SelectMany(c => c.Aliases
                .Where(a => string.Equals(a, c.Name, StringComparison.OrdinalIgnoreCase))
                .Select(a => $"{c.Iso2}: \"{a}\""))
            .ToList();

        Assert.True(redundant.Count == 0, $"Aliases duplicating the country Name: {string.Join(", ", redundant)}");
    }

    [Fact]
    public void All_IsAnnotatedNotNull()
    {
        // WorldData.cs is generated code, where nullable is off unless the file turns it on.
        var property = typeof(WorldData).GetProperty(nameof(WorldData.All))!;
        var nullability = new NullabilityInfoContext().Create(property);

        Assert.Equal(NullabilityState.NotNull, nullability.ReadState);
        Assert.Equal(NullabilityState.NotNull, nullability.GenericTypeArguments[0].ReadState);
    }

    private static bool IsUpperLetters(string value, int length) =>
        value.Length == length && value.All(ch => ch is >= 'A' and <= 'Z');
}
