using System.Text.Json;
using System.Text.RegularExpressions;

namespace QuanLyDeThiAPI.Services;

public static class NoiDungDe
{
    private const string Dau = "@DT1:";
    public static bool NangCao(string noiDung) => noiDung.StartsWith(Dau, StringComparison.Ordinal);

    public static bool HopLe(string noiDung)
    {
        if (!NangCao(noiDung)) return true;
        try
        {
            using var taiLieu = JsonDocument.Parse(noiDung[Dau.Length..], new() { MaxDepth = 3 });
            var goc = taiLieu.RootElement;
            if (goc.ValueKind != JsonValueKind.Object || !goc.TryGetProperty("chu", out var vanBan)
                || vanBan.ValueKind != JsonValueKind.String || !goc.TryGetProperty("anh", out var anh)
                || anh.ValueKind != JsonValueKind.Array || anh.GetArrayLength() > 12) return false;
            var chu = vanBan.GetString();
            if (string.IsNullOrWhiteSpace(chu) || chu.Length > 24000) return false;
            var viTri = Regex.Matches(chu, @"\[ảnh:([0-9]+)\]");
            if (viTri.Count > 12 || viTri.Any(m => !int.TryParse(m.Groups[1].Value, out var so)
                || so < 1 || so > anh.GetArrayLength())) return false;
            foreach (var muc in anh.EnumerateArray())
            {
                if (muc.ValueKind != JsonValueKind.String || !AnhHopLe(muc.GetString()!)) return false;
            }
            return true;
        }
        catch (JsonException) { return false; }
        catch (FormatException) { return false; }
    }

    private static bool AnhHopLe(string anh)
    {
        const string dauJpeg = "data:image/jpeg;base64,";
        const string dauPng = "data:image/png;base64,";
        var jpeg = anh.StartsWith(dauJpeg, StringComparison.Ordinal);
        if (anh.Length > 600000 || (!jpeg && !anh.StartsWith(dauPng, StringComparison.Ordinal))) return false;
        var duLieu = anh[(jpeg ? dauJpeg.Length : dauPng.Length)..];
        var tep = Convert.FromBase64String(duLieu);
        if (tep.Length < 24 || Convert.ToBase64String(tep) != duLieu) return false;
        return jpeg ? tep[0] == 255 && tep[1] == 216 && tep[2] == 255 && tep[^2] == 255 && tep[^1] == 217
            : tep.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
    }
}
