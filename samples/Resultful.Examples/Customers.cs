using System.Diagnostics;

namespace Resultful.Examples;

// Customer lookups, where the errors nest: CustomerError is CustomerNotFound or an AccountError, and AccountError is
// Suspended or Unverified.

public sealed record Customer(string Id, string Name);

/// <summary>Customer errors, with account errors as a group inside them: plain records again, so nothing is checked.</summary>
public abstract record CustomerError(string Message);

public sealed record CustomerNotFound(string Id) : CustomerError($"customer {Id} was not found");

public abstract record AccountError(string Message) : CustomerError(Message);

public sealed record Suspended(string Id) : AccountError($"customer {Id} is suspended");

public sealed record Unverified(string Id) : AccountError($"customer {Id} has not verified their email");

public static class Customers
{
    private sealed record Account(string Name, bool Suspended, bool Verified);

    private static readonly Dictionary<string, Account> Known = new()
    {
        ["C-1"] = new("Ada", Suspended: false, Verified: true),
        ["C-2"] = new("Bea", Suspended: true, Verified: true),
        ["C-3"] = new("Cal", Suspended: false, Verified: false),
    };

    public static Result<Customer, CustomerError> Find(string id)
    {
        if (!Known.TryGetValue(id, out var known)) return new CustomerNotFound(id);
        if (known.Suspended) return new Suspended(id);
        if (!known.Verified) return new Unverified(id);
        return new Customer(id, known.Name);
    }

    /// <summary>Match, then a switch over the error and the inner group: each level needs its own discard arm.</summary>
    public static string Describe(Result<Customer, CustomerError> result) => result.Match(
        c => $"ok:{c.Name}",
        e => e switch
        {
            CustomerNotFound n => $"missing:{n.Id}",
            AccountError a => a switch
            {
                Suspended s => $"suspended:{s.Id}",
                Unverified u => $"unverified:{u.Id}",
                _ => throw new UnreachableException(),
            },
            _ => throw new UnreachableException(),
        });
}
