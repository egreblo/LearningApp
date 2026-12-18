namespace Curiosity.Domain;

public enum MessageRole { User, Assistant }

public enum MessageKind { Question, Short, Long, Followup }

public sealed record Topic(Guid Id, string Name);

public sealed record Resource(Guid Id, string Title, string Url, string Domain);

public sealed record Message(
    Guid Id,
    Guid ThreadId,
    MessageRole Role,
    MessageKind Kind,
    string Content,
    string? Model,
    DateTime CreatedAt,
    IReadOnlyList<Resource> Resources);

public sealed record QuestionThread(
    Guid Id,
    Guid TopicId,
    string Title,
    DateTime CreatedAt,
    DateTime UpdatedAt);

/// <summary>Redak na početnoj: naslov, isječak kratkog odgovora i tema.</summary>
public sealed record ThreadSummary(
    Guid Id,
    string Title,
    string TopicName,
    string Snippet,
    DateTime UpdatedAt);

public sealed record ThreadDetail(
    QuestionThread Thread,
    string TopicName,
    IReadOnlyList<Message> Messages);

public sealed record UserProfile(string Name, string Email)
{
    public string Initial => string.IsNullOrWhiteSpace(Name) ? "?" : Name.Trim()[..1].ToUpperInvariant();
}

public sealed record ProfileStats(int Questions, int Topics, int StreakDays);
