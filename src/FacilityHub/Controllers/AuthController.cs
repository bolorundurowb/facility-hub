using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FacilityHub.Models.Data;
using FacilityHub.Models.Request;
using FacilityHub.Models.Response;
using FacilityHub.Services.Interfaces;
using MapsterMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace FacilityHub.Controllers;

public class AuthController(IMapper mapper, IUserService userService) : ApiController(mapper)
{
    // Used when no account exists so that a missing user still pays the BCrypt cost of a password check.
    private static readonly string DummyPasswordHash = BCrypt.Net.BCrypt.HashPassword("invalid-password");

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthRes), 200)]
    [ProducesResponseType(typeof(GenericRes), 400)]
    public async Task<IActionResult> Login([FromBody] LoginReq req)
    {
        var user = await userService.FindByEmail(req.EmailAddress);

        if (user == null)
        {
            BCrypt.Net.BCrypt.Verify(req.Password, DummyPasswordHash);
            return BadRequest("Invalid email address or password");
        }

        if (!user.VerifyPassword(req.Password))
            return BadRequest("Invalid email address or password");

        var (token, expiry) = GenerateToken(user);

        return Ok(new AuthRes(token, expiry, Mapper.Map<UserRes>(user)));
    }

    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthRes), 201)]
    [ProducesResponseType(typeof(GenericRes), 400)]
    public async Task<IActionResult> Register([FromBody] RegisterReq req)
    {
        var user = await userService.FindByEmail(req.EmailAddress);

        if (user != null)
            return Conflict("User account already exists");

        user = await userService.Create(req.FirstName, req.LastName, req.EmailAddress, req.Password);
        var (token, expiry) = GenerateToken(user);

        return Created(new AuthRes(token, expiry, Mapper.Map<UserRes>(user)));
    }

    [AllowAnonymous]
    [HttpPost("request-password-reset")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> RequestPasswordReset([FromBody] ForgotPasswordReq req)
    {
        await userService.RequestPasswordReset(req.EmailAddress);
        return NoContent();
    }

    [AllowAnonymous]
    [HttpPost("reset-password")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(GenericRes), 400)]
    public async Task<IActionResult> ResetPassword([FromBody] PasswordResetReq req)
    {
        var user = await userService.FindById(req.UserId);

        if (user is null || !user.ValidateResetCode(req.ResetCode))
            return BadRequest("Invalid request");

        await userService.ResetPassword(user, req.Password);
        return NoContent();
    }

    private (string, DateTime) GenerateToken(User user)
    {
        var claims = new List<Claim>
        {
            new("user", user.Id.ToString()),
            new(JwtRegisteredClaimNames.Sub, user.EmailAddress),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };

        var expiry = DateTimeOffset.UtcNow.AddDays(7);
        var token = new JwtSecurityToken
        (
            Config.Issuer,
            Config.Audience,
            claims,
            expires: expiry.UtcDateTime,
            notBefore: DateTime.UtcNow,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Config.Secret)),
                SecurityAlgorithms.HmacSha256)
        );

        return (new JwtSecurityTokenHandler().WriteToken(token), expiry.UtcDateTime);
    }
}
