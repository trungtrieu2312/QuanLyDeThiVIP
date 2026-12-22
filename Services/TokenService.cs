using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using QuanLyDeThiAPI.Models;

namespace QuanLyDeThiAPI.Services;

public class DichVuToken
{
    private readonly IConfiguration _cauHinh;

    public DichVuToken(IConfiguration cauHinh)
    {
        _cauHinh = cauHinh;
    }

    public (string Token, DateTime ExpiresAt) TaoToken(NguoiDung nguoiDung)
    {
        // Tên claim ngắn, khớp với cấu hình ở Program.cs
        var claims = new List<Claim>
        {
            new("sub", nguoiDung.Id.ToString()),
            new("email", nguoiDung.Email),
            new("name", nguoiDung.FullName),
            new("role", nguoiDung.RoleName!)
        };
        if (nguoiDung.DepartmentId.HasValue)
            claims.Add(new Claim("department_id", nguoiDung.DepartmentId.Value.ToString()));

        var hetHan = DateTime.UtcNow.AddMinutes(double.Parse(_cauHinh["Jwt:ExpireMinutes"] ?? "480"));
        var khoa = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_cauHinh["Jwt:Key"]!));

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = _cauHinh["Jwt:Issuer"],
            Audience = _cauHinh["Jwt:Audience"],
            Expires = hetHan,
            SigningCredentials = new SigningCredentials(khoa, SecurityAlgorithms.HmacSha256)
        };

        var token = new JsonWebTokenHandler().CreateToken(descriptor);
        return (token, hetHan);
    }
}