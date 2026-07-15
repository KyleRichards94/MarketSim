
dotnet ef migrations add {Migration_Name} --project MarketSimApi.Infrastructure/MarketSimApi.Infrastructure.csproj --startup-project MarketSimApi/MarketSimApi.csproj 2>&1 | tail -2



dotnet ef database update --project MarketSimApi.Infrastructure/MarketSimApi.Infrastructure.csproj --startup-project MarketSimApi/MarketSimApi.csproj 2>&1 | grep -E "Applying|Done|error" | tail -3 && sqlcmd -S ".\SQLEXPRESS" -d MarketSimDb -Q "SET NOCOUNT ON; SELECT Name, TickRatePolicy, TickRateMs, SimSpanPerTickSeconds, TickBudget, LEFT(BaselineDigest,12) AS Digest FROM SessionDefinitions ORDER BY Name;" -W 2>&1 | tail -6