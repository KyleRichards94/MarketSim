using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Auth.Login;

/// <summary>Input port for the login use case.</summary>
public sealed record LoginInputPort(string UserNameOrEmail, string Password) : IRequest<Result<LoginResponse>>;
