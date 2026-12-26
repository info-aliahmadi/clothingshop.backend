using System.Security.Claims;
using System.Globalization;
using Hydra.Kernel.Constants;

namespace Hydra.TestSupport.Authentication;

public static class TestUser
{
    public static ClaimsPrincipal Create(int userId) =>
        new(new ClaimsIdentity(
            [new Claim(CustomClaimTypes.Identity, userId.ToString(CultureInfo.InvariantCulture))],
            authenticationType: "Test"));
}
