namespace PartnerPortal.Application.Errors;

public sealed class PortalNotFoundException(string message) : Exception(message);
public sealed class PortalConflictException(string message) : Exception(message);
public sealed class PortalUnavailableException(string message) : Exception(message);
public sealed class PortalForbiddenException(string message) : Exception(message);
