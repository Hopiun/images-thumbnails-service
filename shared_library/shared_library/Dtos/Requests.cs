namespace shared_library.Requests;

// Arguments for IThumbnailService.CreateAsync method
public sealed record CreateThumbnailRequest(string SourceFullPath, string TargetFullPath, int MaxSide);

// Wraps any request payload with a correlation ID so the caller can match the response.
public sealed record CorrelatedMessage<T>(string CorrelationId, T Payload);
