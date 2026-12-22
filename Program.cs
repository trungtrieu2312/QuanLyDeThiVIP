using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Services;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    WebRootPath = "GUI/wwwroot"
});

// ================== ĐĂNG KÝ DỊCH VỤ ==================
builder.Services.AddControllers();

// Kết nối MySQL và các Repository
builder.Services.AddSingleton<TroGiupCSDL>();
builder.Services.AddScoped<BoMonDAL>();
builder.Services.AddScoped<NguoiDungDAL>();
builder.Services.AddScoped<MonHocDAL>();
builder.Services.AddScoped<DotThiDAL>();
builder.Services.AddScoped<DeThiDAL>();
builder.Services.AddSingleton<XuatPdfService>();
builder.Services.AddHttpContextAccessor();   // để ActivityLogger lấy được người dùng và IP
builder.Services.AddScoped<NhatKyHoatDongDAL>();
builder.Services.AddScoped<ThongKeDAL>();
builder.Services.AddScoped<GhiNhatKy>();

// Tạo JWT
builder.Services.AddSingleton<DichVuToken>();

// Xác thực bằng JWT
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;   // giữ nguyên tên claim: sub, role, name...
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
            ClockSkew = TimeSpan.Zero,
            RoleClaimType = "role",
            NameClaimType = "name"
        };
    });

builder.Services.AddAuthorization();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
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

var app = builder.Build();

// ================== TẠO TÀI KHOẢN MẪU ==================
using (var scope = app.Services.CreateScope())
{
    KhoiTaoDuLieu.Seed(scope.ServiceProvider);
}

// ================== PIPELINE (thứ tự rất quan trọng) ==================
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseDefaultFiles();   // vào "/" thì tự mở index.html
app.UseStaticFiles();    // phục vụ file trong wwwroot

app.UseAuthentication();   // 1. xác định "bạn là ai" (đọc token)
app.UseAuthorization();    // 2. kiểm tra "bạn có quyền không"

app.MapControllers();

app.Run();