namespace Wrblo.SAL.Core.Implementation.Services;

public sealed class EmailOptions
{
    public string ApiKey { get; set; } = string.Empty;
    public string From { get; set; } = string.Empty;
    public string DisplayName { get; set; } = "Wrblo SAL";
}