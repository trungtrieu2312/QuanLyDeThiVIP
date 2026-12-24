namespace QuanLyDeThiVIP.BLL;

public static class DangKyDichVu
{
    public static void ThemNghiepVu(this IServiceCollection services, string chuoiKetNoi)
    {
        services.AddScoped<IPhamViTruyVan>(sp => sp.GetRequiredService<PhanQuyenService>());
        services.AddScoped<PhanQuyenService>();
        services.AddScoped<NganHangRepository>();
        services.AddScoped<NganHangService>();
        services.AddScoped<MaTranService>();
        services.AddScoped<MaDeRepository>();
        services.AddScoped<MaDeService>();
        services.AddScoped<BaoCaoService>();
        services.AddScoped<BaoCaoRepository>();
        services.AddScoped<BanNhapRepository>();
        services.AddScoped<BanNhapService>();
        services.AddScoped<SoanDeService>();
        // Kết nối MySQL và các Repository
        services.AddSingleton(new TroGiupCSDL(chuoiKetNoi));
        services.AddScoped<BoMonRepository>();
        services.AddScoped<NguoiDungRepository>();
        services.AddScoped<MonHocRepository>();
        services.AddScoped<DotThiRepository>();
        services.AddScoped<DeThiRepository>();
        services.AddSingleton<DichVuXuatPdf>();
        services.AddSingleton<InNangCao>();
        services.AddScoped<NhatKyHoatDongRepository>();
        services.AddScoped<ThongKeRepository>();
        services.AddScoped<KhoaRepository>();
        services.AddSingleton<KhoPdf>();
        services.AddScoped<GhiNhatKy>();
        // Tạo JWT
        services.AddSingleton<DichVuToken>();
        services.AddScoped<KhoiTaoDuLieu>();
        services.AddScoped<BoMonService>();
        services.AddScoped<DeThiService>();
        services.AddScoped<DotThiService>();
        services.AddScoped<DuyetDeService>();
        services.AddScoped<InAnService>();
        services.AddScoped<KhoaService>();
        services.AddScoped<LichSuInService>();
        services.AddScoped<MonHocService>();
        services.AddScoped<NguoiDungService>();
        services.AddScoped<QuanTriService>();
        services.AddScoped<TaiLieuService>();
        services.AddScoped<XacThucService>();
    }
}
