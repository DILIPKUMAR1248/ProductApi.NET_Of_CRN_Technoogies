namespace ProductApi.Domain.Entities;

public class RefreshToken
{
    public int Id { get; set; }
    public string Token { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public DateTime ExpiresOn { get; set; }
    public bool Revoked { get; set; }
    public DateTime CreatedOn { get; set; }
}
