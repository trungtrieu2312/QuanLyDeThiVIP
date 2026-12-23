using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Services;

var trinhTao = WebApplication.CreateBuilder(args);

// ================== ĐĂNG KÝ DỊCH VỤ ==================
trinhTao.Services.AddControllers();

// Kết nối MySQL và các Repository
trinhTao.Services.AddSingleton<TroGiupCSDL>();
trinhTao.Services.AddScoped<BoMonDAL>();
trinhTao.Services.AddScoped<NguoiDungDAL>();
trinhTao.Services.AddScoped<MonHocDAL>();
trinhTao.Services.AddScoped<DotThiDAL>();
trinhTao.Services.AddScoped<DeThiDAL>();
trinhTao.Services.AddSingleton<DichVuXuatPdf>();
trinhTao.Services.AddSingleton<InNangCao>();
trinhTao.Services.AddHttpContextAccessor();   // để ActivityLogger lấy được người dùng và IP
trinhTao.Services.AddScoped<NhatKyHoatDongDAL>();
trinhTao.Services.AddScoped<ThongKeDAL>();
trinhTao.Services.AddScoped<KhoaDAL>();
trinhTao.Services.AddSingleton<KhoPdf>();
trinhTao.Services.AddScoped<GhiNhatKy>();

// Tạo JWT
trinhTao.Services.AddSingleton<DichVuToken>();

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
                var taiKhoan = nguCanh.HttpContext.RequestServices.GetRequiredService<NguoiDungDAL>();
                var nhatKy = nguCanh.HttpContext.RequestServices.GetRequiredService<NhatKyHoatDongDAL>();
                if (nguCanh.Principal?.FindFirst("sid")?.Value is not string phien || nhatKy.DaDangXuat(phien)
                    || !int.TryParse(nguCanh.Principal?.FindFirst("sub")?.Value, out var id)
                    || taiKhoan.LayTheoId(id) is not { DaKhoa: false } nguoiDung
                    || nguoiDung.TenVaiTro != nguCanh.Principal?.FindFirst("role")?.Value)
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
                Encoding.UTF8.GetBytes(trinhTao.Configuration["Jwt:Key"]!)),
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
    KhoiTaoDuLieu.KhoiTao(phamVi.ServiceProvider);
}

// ================== LUỒNG XỬ LÝ YÊU CẦU (thứ tự rất quan trọng) ==================
if (ungDung.Environment.IsDevelopment())
{
    ungDung.UseSwagger();
    ungDung.UseSwaggerUI();
}

ungDung.UseHttpsRedirection();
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