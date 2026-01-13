namespace ActionableIdeas.ApiService.Models
{
    /// <summary>
    /// Represents a raw user input capture - the initial intake.
    /// </summary>
    public class CaptureItem
    {
        public int Id { get; set; }
        public string ClientMessageId { get; set; } = string.Empty;  // Idempotency key
        public string RawContent { get; set; } = string.Empty;  // Unprocessed user input
        public string? ClassifiedCategory { get; set; }  // LLM classification result
        public string? ProcessingError { get; set; }  // Any error during classification
        public string Status { get; set; } = "Pending";  // Pending, Processing, Completed, Failed
        public DateTime CapturedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ProcessedAt { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Represents an audit log entry for processing events and routing decisions.
    /// </summary>
    public class InboxLog
    {
        public int Id { get; set; }
        public int CaptureItemId { get; set; }  // Foreign key
        public string EventType { get; set; } = string.Empty;  // "Received", "Classified", "Routed", "Digested"
        public string Details { get; set; } = string.Empty;  // JSON or text details
        public string Status { get; set; } = "Active";
        public DateTime EventAt { get; set; } = DateTime.UtcNow;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Represents a person mentioned in captured ideas.
    /// </summary>
    public class Person
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public string Status { get; set; } = "Active";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Represents a project or initiative.
    /// </summary>
    public class Project
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Status { get; set; } = "Active";
        public string? NextAction { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Represents an actionable idea.
    /// </summary>
    public class Idea
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Status { get; set; } = "New";
        public string? Tags { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Represents an administrative item.
    /// </summary>
    public class AdminItem
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Category { get; set; }
        public string? Notes { get; set; }
        public string Status { get; set; } = "Active";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
