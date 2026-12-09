namespace InvoiceX.Api.Security;

public sealed class SecurityOptions
{
    public string ApiKeyPepper { get; set; } = "";
}
public sealed class BootstrapOptions
{
    public string AdminKey { get; set; } = "";
}
