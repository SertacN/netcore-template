using App.Domain.Common;

namespace App.Domain.Users;

/// One of a user's saved addresses. A user can have many; at most one should be the default.
public class Address : BaseEntity
{
    public const int TitleMaxLength = 50;
    public const int LineMaxLength = 200; // Line1 and Line2
    public const int DistrictMaxLength = 100;
    public const int CityMaxLength = 100;
    public const int PostalCodeMaxLength = 20;
    public const int CountryMaxLength = 100;
    public const int CountryCodeLength = 2; // exactly two letters

    public Guid UserId { get; set; } // the owner: every query filters on it
    public required string Title { get; set; } // a label the user picks: "Home", "Office"
    public required string Line1 { get; set; } // street, building, door number
    public string? Line2 { get; set; } // apartment, floor, extra directions
    public required string Country { get; set; }
    public required string CountryCode { get; set; } // ISO 3166-1 alpha-2, upper case: "TR", "DE"
    public required string City { get; set; }
    public string? District { get; set; }
    public string? PostalCode { get; set; }
    public bool IsDefault { get; set; }
}