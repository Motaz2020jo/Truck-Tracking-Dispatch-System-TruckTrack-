using TruckTrack.Core.Entities;

namespace TruckTrack.Core.Security;

public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAt) GenerateToken(User user);
}