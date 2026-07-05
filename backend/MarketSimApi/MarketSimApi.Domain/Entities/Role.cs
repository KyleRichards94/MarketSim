namespace MarketSimApi.Domain.Entities;

public class Role
{
    #region - - - Properties - - -

    public Guid ID { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }

    public HashSet<User> Users { get; set; } = new();

    #endregion
}
