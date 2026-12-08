namespace BookingApi.Infrastructure;

/// <summary>Thrown when something the caller asked for doesn't exist. Returned as 404.</summary>
public class NotFoundException(string message) : Exception(message);

/// <summary>Thrown when a request breaks a business rule (e.g. outside opening hours). Returned as 400.</summary>
public class BookingRuleException(string message) : Exception(message);

/// <summary>Thrown when the request clashes with the current state (e.g. slot already taken). Returned as 409.</summary>
public class ConflictException(string message) : Exception(message);
