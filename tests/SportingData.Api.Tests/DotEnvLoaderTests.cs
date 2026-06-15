using Microsoft.Extensions.Configuration;
using SportingData.Api.Configuration;
using Xunit;

namespace SportingData.Api.Tests;

public sealed class DotEnvLoaderTests
{
    [Fact]
    public void Load_ReadsValuesAndPreservesExistingEnvironmentVariables()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var sectionName = $"SPORTINGDATA_ENV_LOADED_{suffix}";
        var loadedKey = $"{sectionName}__ApiToken";
        var existingKey = $"SPORTINGDATA_ENV_EXISTING_{suffix}";
        var path = Path.Combine(Path.GetTempPath(), $"sportingdata-{suffix}.env");

        File.WriteAllLines(path,
        [
            "# ignored comment",
            $"{loadedKey}=\"loaded value\"",
            $"export {existingKey}=file value",
            "INVALID_LINE"
        ]);

        Environment.SetEnvironmentVariable(existingKey, "system value");

        try
        {
            DotEnvLoader.Load(path);
            var configuration = new ConfigurationBuilder()
                .AddEnvironmentVariables()
                .Build();

            Assert.Equal("loaded value", Environment.GetEnvironmentVariable(loadedKey));
            Assert.Equal("loaded value", configuration[$"{sectionName}:ApiToken"]);
            Assert.Equal("system value", Environment.GetEnvironmentVariable(existingKey));
        }
        finally
        {
            Environment.SetEnvironmentVariable(loadedKey, null);
            Environment.SetEnvironmentVariable(existingKey, null);
            File.Delete(path);
        }
    }
}
