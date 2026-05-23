namespace FacebookApiBackend.Configuration;

public class FacebookConfig
{
    public string AppId { get; set; } = string.Empty;
    public string AppSecret { get; set; } = string.Empty;
    public string PageAccessToken { get; set; } = string.Empty;
    public string PageId { get; set; } = string.Empty;
    public string GraphApiBaseUrl { get; set; } = "https://graph.facebook.com/v18.0";
}

public class JwtConfig
{
    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpirationHours { get; set; } = 24;
}

public class AppConfig
{
    public FacebookConfig Facebook { get; set; } = new();
    public JwtConfig Jwt { get; set; } = new();
}
