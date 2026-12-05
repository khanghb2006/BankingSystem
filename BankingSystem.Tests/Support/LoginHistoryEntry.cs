namespace BankingSystem.Tests;

// One row of LoginHistory as the test need it
public record LoginHistoryEntry (
    string Status,
    string IpAddress,
    string Device
);