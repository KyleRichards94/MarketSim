namespace MarketSimApi.Domain.Entities;

public class RefreshToken
{
    #region - - - Fields - - -

    private static TimeSpan s_RehyDrationPeriod = new TimeSpan(5, 0, 0, 0);

    #endregion

    #region - - - Properties - - -

    public Guid ID { get; set; }
    public Guid UserID { get; set; }
    public required string Base64HashCode { get; set; }
    public DateTime CreationTimeUTC { get; set; }
    public DateTime ExpireyTimeUTC { get; set; }

    #endregion

    #region - - - Methods - - -

    public void Rehydrate()
        => this.ExpireyTimeUTC += RefreshToken.s_RehyDrationPeriod;

    #endregion
}
