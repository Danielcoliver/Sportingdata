namespace SportingData.Api.Security;

public static class AppRoles
{
    public const string Administrator = "Administrator";
}

public static class AppPolicies
{
    public const string AuthenticatedUser = "AuthenticatedUser";
    public const string AdministratorOnly = "AdministratorOnly";
}
