using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var trinhTao = WebApplication.CreateBuilder(args);

// ================== ĐĂNG KÝ DỊCH VỤ ==================
trinhTao.Services.AddControllers(o => o.Filters.Add<LoiNghiepVuFilter>());
trinhTao.Services.AddHttpContextAccessor();
trinhTao.Services.AddSingleton(new ThuMucUngDung(
    trinhTao.Environment.ContentRootPath, trinhTao.Environment.WebRootPath));
trinhTao.Services.AddScoped<IPhienLamViec, PhienWeb>();
trinhTao.Services.AddScoped<BoLocPhanQuyen>();
trinhTao.Services.AddScoped<KiemTraPhien>();
trinhTao.Services.ThemNghiepVu(trinhTao.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Thiếu ConnectionStrings:DefaultConnection."));
var khoaJwt = trinhTao.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(khoaJwt) || Encoding.UTF8.GetByteCount(khoaJwt) < 32)
    throw new InvalidOperationException("Thiếu Jwt:Key (ít nhất 32 byte). Xem README.md để cấu hình User Secrets.");

// Xác thực bằng JWT
trinhTao.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(tuyChon =>
    {
        // Chặn ngay phiên đăng nhập cũ khi tài khoản bị khóa hoặc đổi vai trò.
        tuyChon.Events = new JwtBearerEvents
        {
            OnTokenValidated = nguCanh =>
            {
                var phien = nguCanh.HttpContext.RequestServices.GetRequiredService<KiemTraPhien>();
                if (!phien.HopLe(nguCanh.Principal))
                    nguCanh.Fail("Tài khoản đã thay đổi. Hãy đăng nhập lại.");
                return Task.CompletedTask;
            }
        };
        tuyChon.MapInboundClaims = false;   // giữ nguyên tên claim: sub, role, name...
        tuyChon.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = trinhTao.Configuration["Jwt:Issuer"],
            ValidAudience = trinhTao.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(khoaJwt)),
            ClockSkew = TimeSpan.Zero,
            RoleClaimType = "role",
            NameClaimType = "name"
        };
    });

trinhTao.Services.AddAuthorization();

// Tài liệu API bằng Swagger
trinhTao.Services.AddEndpointsApiExplorer();
trinhTao.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var ungDung = trinhTao.Build();

// ================== TẠO TÀI KHOẢN MẪU ==================
using (var phamVi = ungDung.Services.CreateScope())
{
    phamVi.ServiceProvider.GetRequiredService<KhoiTaoDuLieu>().KhoiTao(
        ungDung.Environment.IsDevelopment() ? trinhTao.Configuration["DuLieuMau:MatKhau"] : null);
}

// ================== LUỒNG XỬ LÝ YÊU CẦU (thứ tự rất quan trọng) ==================
if (ungDung.Environment.IsDevelopment())
{
    ungDung.UseSwagger();
    ungDung.UseSwaggerUI();
}

ungDung.UseHttpsRedirection();
ungDung.Use(DuongDanCu.ChuyenHuong);
ungDung.UseDefaultFiles();   // vào "/" thì tự mở index.html
// Không dùng lại HTML cũ với mã JavaScript của bản cập nhật mới.
// Ảnh và phông chữ vẫn dùng bộ nhớ đệm mặc định.
ungDung.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = tep =>
    {
        var duoi = Path.GetExtension(tep.File.Name).ToLowerInvariant();
        if (duoi == ".html")
            tep.Context.Response.Headers.CacheControl = "no-store";
        else if (duoi is ".js" or ".css")
            tep.Context.Response.Headers.CacheControl = "no-cache, must-revalidate";
    }
});

ungDung.UseRouting();
ungDung.UseMiddleware<TruyVet>();
ungDung.UseAuthentication();   // 1. xác định "bạn là ai" (đọc token)
ungDung.UseAuthorization();    // 2. kiểm tra "bạn có quyền không"

ungDung.MapControllers();

ungDung.Run();
