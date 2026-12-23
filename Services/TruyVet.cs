using Microsoft.AspNetCore.Mvc.Controllers;

namespace QuanLyDeThiAPI.Services;

// Chỉ lưu tên thao tác đã định nghĩa trong ứng dụng, không lưu thân yêu cầu,
// chuỗi truy vấn, mật khẩu, tệp, mã truy cập hoặc nội dung đề thi.
public class TruyVet(RequestDelegate tiep)
{
    public async Task InvokeAsync(HttpContext nguCanh, GhiNhatKy nhatKy)
    {
        var trangThai = 500;
        try
        {
            await tiep(nguCanh);
            trangThai = nguCanh.Response.StatusCode;
        }
        finally
        {
            var dich = nguCanh.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>();
            if (dich != null && !nguCanh.Items.ContainsKey("DaGhiNhatKy"))
            {
                var loi = trangThai >= 400;
                int? id = int.TryParse(nguCanh.Request.RouteValues["id"]?.ToString(), out var ma) ? ma : nguCanh.Items["MaDoiTuong"] as int?;
                var nhom = dich.ControllerName;
                var thaoTac = dich.ActionName;
                bool xemDe = id.HasValue && nhom is ("DeThi" or "DuyetDe" or "InAn" or "QuanTri" or "TaiLieu");
                if (loi || !HttpMethods.IsGet(nguCanh.Request.Method) || xemDe || nhom == "LichSuIn")
                {
                    string ten = (nhom, thaoTac) switch
                    {
                        ("DeThi", "Tao") => "TaoDe",
                        ("DeThi", "CapNhat") => "SuaDe",
                        ("DeThi", "GuiDuyet") => "GuiDuyet",
                        ("DuyetDe", "Duyet") => "DuyetDe",
                        ("DuyetDe", "TuChoi") => "TraDe",
                        ("InAn", "KiemTra") => "KiemTraIn",
                        ("InAn", "XacNhanSanSang") => "SanSangIn",
                        ("XacThuc", "DangNhap") => "LoginFailed",
                        ("BoMon", "Tao") => "TaoBoMon",
                        ("BoMon", "CapNhat") => "SuaBoMon",
                        ("BoMon", "DatTruongBoMon") => "DatTruongBoMon",
                        ("BoMon", "DatHoatDong") => "TrangThaiBoMon",
                        ("DotThi", "Tao") => "TaoDotThi",
                        ("DotThi", "CapNhat") => "SuaDotThi",
                        ("DotThi", "Dong") => "TrangThaiDotThi",
                        ("MonHoc", "Tao") => "TaoMon",
                        ("MonHoc", "CapNhat") => "SuaMon",
                        ("MonHoc", "DatHoatDong") => "TrangThaiMon",
                        ("QuanTri", "LayNhatKy") => "XemNhatKy",
                        ("LichSuIn", _) => "XemLichSuIn",
                        (_, "LayLichSu" or "LayLichSuDeThi") => "XemLichSu",
                        _ when HttpMethods.IsGet(nguCanh.Request.Method) && xemDe => "XemDe",
                        _ => nhom + "." + thaoTac
                    };
                    var moTa = id == null ? "" : $"Mã đối tượng #{id}";
                    if (trangThai is 401 or 403) moTa = "Truy cập bị từ chối " + moTa;
                    nhatKy.Ghi(ten, nhom, id, moTa, ketQua: trangThai);
                }
            }
        }
    }
}
