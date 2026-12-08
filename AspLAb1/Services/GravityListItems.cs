namespace AspLAb1.Services;

public record AuthorListItem(int AuthorId, string? AuthorName, int BookCount);

public record PublisherListItem(int PublisherId, string? PublisherName, int BookCount);

public record BookOrderStats(int OrderCount, double? AveragePrice, DateTime? LastOrderDate);

