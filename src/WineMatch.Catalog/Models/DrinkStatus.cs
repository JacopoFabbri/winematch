namespace WineMatch.Catalog.Models;

/// <summary>
/// Only <see cref="Approved"/> drinks are searchable and can enter a taste card. A drink proposed by a user stays
/// <see cref="Pending"/> until an admin reviews it.
/// </summary>
public enum DrinkStatus
{
    Pending,
    Approved,
    Rejected,
}
