using Microsoft.Extensions.Configuration;
using Xunit;

public class DemoAccessTests
{
    [Theory]
    [InlineData(false, "admin@stockflow.demo", "Admin", false)]
    [InlineData(true, "admin@stockflow.demo", "Admin", true)]
    [InlineData(true, "other@example.org", "Admin", false)]
    [InlineData(true, "admin@stockflow.demo", "Staff", false)]
    [InlineData(true, "viewer@stockflow.demo", "Viewer", true)]
    [InlineData(false, "viewer@stockflow.demo", "Viewer", true)]
    public void DemoLimitsAccess(bool enabled, string email, string role, bool expected)
    {
        var config = new ConfigurationManager { ["PublicDemo"] = "true", ["EnableAdminLogin"] = enabled.ToString() };
        Assert.Equal(expected, DemoAccess.Allows(config, email, role));
    }
}
