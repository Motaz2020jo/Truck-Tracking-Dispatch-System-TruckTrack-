using System;
using System.Collections.Generic;
using System.Text;

namespace TruckTrack.Core.DTOs.Auth
{
    public sealed record ForgotPasswordRequestDto(string Email);

    public sealed record ResetPasswordRequestDto(string Token, string NewPassword);
}
