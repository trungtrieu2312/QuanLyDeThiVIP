namespace QuanLyDeThiVIP.BLL;

public static class DangKyDichVu
{
    public static void ThemNghiepVu(this IServiceCollection services, string chuoiKetNoi)
    {
        services.AddScoped<IPhamViTruyVan>(sp => sp.GetRequiredService<PhanQuyenBLL>());
        services.AddScoped<PhanQuyenBLL>();
        services.AddScoped<NganHangCauHoiDAL>();
        services.AddScoped<NganHangCauHoiBLL>();
        services.AddScoped<MaTranBLL>();
        services.AddScoped<MaDeDAL>();
        services.AddScoped<TronDeBLL>();
        services.AddScoped<BaoCaoBLL>();
        services.AddScoped<BaoCaoDAL>();
        services.AddScoped<BanNhapDAL>();
        services.AddScoped<BanNhapBLL>();
        services.AddScoped<SoanDeBLL>();
        // Kết nối MySQL và các lớp DAL
        services.AddSingleton(new KetNoiCSDL(chuoiKetNoi));
        services.AddScoped<BoMonDAL>();
        services.AddScoped<NguoiDungDAL>();
        services.AddScoped<MonHocDAL>();
        services.AddScoped<DotThiDAL>();
        services.AddScoped<DeThiDAL>();
        services.AddSingleton<DichVuXuatPdf>();
        services.AddSingleton<InNangCao>();
        services.AddScoped<NhatKyHoatDongDAL>();
        services.AddScoped<ThongKeDAL>();
        services.AddScoped<KhoaDAL>();
        services.AddSingleton<KhoPdf>();
        services.AddScoped<GhiNhatKy>();
        // Tạo JWT
        services.AddSingleton<DichVuToken>();
        services.AddScoped<KhoiTaoDuLieu>();
        services.AddScoped<BoMonBLL>();
        services.AddScoped<DeThiBLL>();
        services.AddScoped<DotThiBLL>();
        services.AddScoped<DuyetDeBLL>();
        services.AddScoped<InAnBLL>();
        services.AddScoped<KhoaBLL>();
        services.AddScoped<LichSuInBLL>();
        services.AddScoped<MonHocBLL>();
        services.AddScoped<NguoiDungBLL>();
        services.AddScoped<QuanTriBLL>();
        services.AddScoped<TaiLieuBLL>();
        services.AddScoped<XacThucBLL>();
    }
}
