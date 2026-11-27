namespace shared_library.Responses;

public record ImageProbe(string Extension, int Width, int Height);

// Metadata for an image or thumbnail
public sealed record ImageInfoDto(string Extension, int Width, int Height, long SizeInBytes);

// Wraps any response payload with a correlation ID so the caller can match the pending request.
public sealed record CorrelatedResponse<T>(string CorrelationId, T Payload);
