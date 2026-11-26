namespace shared_library.Responses;

public record ImageProbe(string Extension, int Width, int Height);

public sealed record ImageInfoDto(string Extension, int Width, int Height, long SizeInBytes);

public sealed record CorrelatedResponse<T>(string CorrelationId, T Payload);
