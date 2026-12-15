namespace Daily.Application;

public sealed class DocumentInvalidException(string detail) : Exception(detail);

public sealed class OpenCodeUpstreamException(string detail, Exception? inner = null) : Exception(detail, inner);

public sealed class CollectBusyException() : Exception("Đang có một lần thu thập khác.");

public sealed class SnapshotNotFoundException() : Exception("Không có snapshot này.");
