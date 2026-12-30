namespace Api.Data;

public abstract class Record
{
    public Guid Id { get; set; } = Guid.NewGuid();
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
