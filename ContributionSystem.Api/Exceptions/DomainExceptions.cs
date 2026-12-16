namespace ContributionSystem.Api.Exceptions;

public class DuplicateMemberException(string email)
    : Exception($"A member with email '{email}' is already registered.");

public class NotFoundException(string message) : Exception(message);

// Used later for rules like "member is not active" or "not eligible"
public class BusinessRuleException(string message) : Exception(message);