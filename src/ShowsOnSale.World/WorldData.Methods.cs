namespace ShowsOnSale.World;

/// <summary>
/// Static, compile-time geographical data and lookup methods: countries, states/regions, cities,
/// timezones, currencies, ISO codes, plus US metro areas (<see cref="MetroAreas"/>) and combined
/// statistical areas (<see cref="CombinedStatisticalAreas"/>). All data is embedded — no external
/// API or database calls.
/// </summary>
public static partial class WorldData
{
    /// <summary>
    /// Gets a list of all unique timezones across all countries.
    /// </summary>
    /// <returns>A list of unique timezones.</returns>
    public static IEnumerable<Models.Timezone> Timezones
    {
        get
        {
            return All
                .SelectMany(c => c.Timezones)
                .GroupBy(t => t.ZoneName)
                .Select(g => g.First())
                .OrderBy(t => t.ZoneName);
        }
    }

    /// <summary>
    /// Gets a country by its ISO2 or ISO3 code.
    /// </summary>
    /// <param name="code">The ISO2 or ISO3 code of the country.</param>
    /// <returns>The country if found; otherwise, null.</returns>
    public static Models.Country? GetCountryByCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        code = code.Trim().ToUpperInvariant();

        return All.FirstOrDefault(c =>
            string.Equals(c.Iso2, code, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(c.Iso3, code, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Resolves a free-form country value: an ISO2 or ISO3 code first, then a name, translation or alias.
    /// </summary>
    /// <param name="codeOrName">The code, name, translation or alias of the country (e.g. <c>"GB"</c>, <c>"UK"</c>, <c>"Denmark"</c>).</param>
    /// <returns>The country if found; otherwise, null.</returns>
    public static Models.Country? ResolveCountry(string? codeOrName)
    {
        if (string.IsNullOrWhiteSpace(codeOrName))
        {
            return null;
        }

        return GetCountryByCode(codeOrName) ?? GetCountryByName(codeOrName);
    }

    /// <summary>
    /// Gets a country by its name, including aliases.
    /// </summary>
    /// <param name="name">The name of the country (English name, translation, or alias).</param>
    /// <returns>The country if found; otherwise, null.</returns>
    public static Models.Country? GetCountryByName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        name = name.Trim();

        return All.FirstOrDefault(c =>
            string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase) ||
            c.Aliases.Any(a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase)) ||
            c.Translations.Values.Any(t => string.Equals(t, name, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>
    /// Gets a state by its code. This method accepts an ISO2 or ISO3 country code and an ISO2 state code.
    /// Returns null if the state is not found.
    /// </summary>
    /// <param name="countryCode">The ISO2 or ISO3 code of the country.</param>
    /// <param name="stateCode">The ISO2 code of the state.</param>
    /// <returns>The state if found; otherwise, null.</returns>
    public static Models.State? GetStateByCode(string countryCode, string stateCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode) || string.IsNullOrWhiteSpace(stateCode))
        {
            return null;
        }

        countryCode = countryCode.Trim().ToUpperInvariant();
        stateCode = stateCode.Trim().ToUpperInvariant();

        var country = WorldData.GetCountryByCode(countryCode);
        if (country == null)
        {
            return null;
        }

        return country.States.FirstOrDefault(s =>
            string.Equals(s.StateCode, stateCode, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Gets a state by its name. This method accepts an ISO2 or ISO3 country code and the state's name or one
    /// of its <see cref="Models.State.AlternateNames"/>, matched exactly and case-insensitively (after
    /// trimming) against every state of the country, at any level. The name wins over an alternate name, so
    /// <c>GetStateByName("ES", "Madrid")</c> is still the province of Madrid; use
    /// <see cref="ResolveState(string, string)"/> for the first-level region of a free-form value.
    /// Returns null if the state is not found.
    /// </summary>
    /// <param name="countryCode">The ISO2 or ISO3 code of the country.</param>
    /// <param name="stateName">The name or an alternate name of the state.</param>
    /// <returns>The state if found; otherwise, null.</returns>
    public static Models.State? GetStateByName(string countryCode, string stateName)
    {
        if (string.IsNullOrWhiteSpace(countryCode) || string.IsNullOrWhiteSpace(stateName))
        {
            return null;
        }

        countryCode = countryCode.Trim().ToUpperInvariant();
        stateName = stateName.Trim().ToUpperInvariant();

        var country = GetCountryByCode(countryCode);

        return country?.States.FirstOrDefault(s =>
                   string.Equals(s.Name, stateName, StringComparison.OrdinalIgnoreCase))
               ?? country?.States.FirstOrDefault(s =>
                   s.AlternateNames.Any(a => string.Equals(a, stateName, StringComparison.OrdinalIgnoreCase)));
    }
}
