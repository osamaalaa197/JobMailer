namespace JobMailer.Data.Entities;

public class ScheduledEmail
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public User? User { get; set; }

    public int ProfileId { get; set; }

    public string ToEmail { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public string? Company { get; set; }

    public string? JobTitle { get; set; }

    public DateTime ScheduledAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string Status { get; set; } = "Pending"; // Pending, Sent, Failed

    public string? Error { get; set; }
}
