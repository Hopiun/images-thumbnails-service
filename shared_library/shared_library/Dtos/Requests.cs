namespace shared_library.Requests;

public sealed record CreateThumbnailRequest(string SourceFullPath, string TargetFullPath, int MaxSide);

public sealed record CorrelatedMessage<T>(string CorrelationId, T Payload);
