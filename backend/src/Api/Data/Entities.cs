namespace Api.Data;

public sealed class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public bool EmailVerified { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? DeletedAt { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public string PasswordHash { get; set; } = "";
    [System.Text.Json.Serialization.JsonIgnore]
    public Guid SessionVersion { get; set; } = Guid.NewGuid();
    [System.Text.Json.Serialization.JsonIgnore]
    public string? VerificationHash { get; set; }
    public DateTime? VerificationExpiresAt { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public string? ResetHash { get; set; }
    public DateTime? ResetExpiresAt { get; set; }
    [System.ComponentModel.DataAnnotations.ConcurrencyCheck]
    public Guid OtpVersion { get; set; } = Guid.NewGuid();
    public int OtpFailures { get; set; }
    public DateTime? OtpLockedUntil { get; set; }
    public DateTime? OtpLastSent { get; set; }
    public DateTime? OtpPreviousSent { get; set; }
    public DateTime? OtpThirdSent { get; set; }
    public DateTime? OtpFourthSent { get; set; }
}

public abstract class Record
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [System.Text.Json.Serialization.JsonIgnore]
    public Guid OwnerId { get; set; }
    public string Note { get; set; } = "";
    public DateTimeOffset? DeletedAt { get; set; }
}

public sealed class Customer : Record
{
    public string Name { get; set; } = "";
    public string Contact { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class Credential : Record
{
    public Guid CustomerId { get; set; }
    public string Platform { get; set; } = "Coursera";
    public string Username { get; set; } = "";
    [System.Text.Json.Serialization.JsonIgnore]
    public byte[] PasswordCiphertext { get; set; } = [];
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class Order : Record
{
    public Guid CustomerId { get; set; }
    public Guid? CredentialId { get; set; }
    public string CourseName { get; set; } = "";
    public long Price { get; set; }
    public long ToolCost { get; set; }
    public long OtherCost { get; set; }
    public string Status { get; set; } = "";
    public string PaymentStatus { get; set; } = "";
    public long PaidAmount { get; set; }
    public DateOnly ReceivedDate { get; set; }
    public DateOnly Deadline { get; set; }
    public DateOnly? CompletedDate { get; set; }
    public long Profit => Price - ToolCost - OtherCost;
    public long Due => Price - PaidAmount;
}
