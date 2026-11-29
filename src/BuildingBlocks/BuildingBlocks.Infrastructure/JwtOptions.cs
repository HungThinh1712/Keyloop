namespace BuildingBlocks.Infrastructure;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "keyloop-dev";

    public string Audience { get; set; } = "keyloop";

    public string SigningKey { get; set; } = "keyloop-dev-signing-key-change-me-32b";
}
