namespace AssistenteInstagram.Infrastructure.Options;

public sealed class StorageOptions
{
    public string ConnectionString { get; set; } = string.Empty;
    public string ContainerName { get; set; } = string.Empty;
}
