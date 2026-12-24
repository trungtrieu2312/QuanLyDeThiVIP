// Bộ hiển thị dùng chung cho trình soạn thảo, trang duyệt và bản in.
// Văn bản cũ được giữ nguyên. Không nhận HTML từ người soạn.
globalThis.NoiDung = (() => {
  const dau = '@DT1:';
  const laNangCao = (s) => s.startsWith(dau);
  function doc(s) {
    if (laNangCao(s)) {
      try {
        const muc = JSON.parse(s.slice(dau.length));
        if (typeof muc.chu === 'string' && Array.isArray(muc.anh)) return muc;
      } catch {
        /* Văn bản cũ có thể bắt đầu bằng cùng ký hiệu. */
      }
    }
    return { chu: s, anh: [] };
  }
  const goi = (chu, anh) => dau + JSON.stringify({ chu, anh });
  const maHoa = (s) => s.replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;');
  const loi = '<span class="loi-soan">[Kiểm tra lại ảnh hoặc công thức]</span>';
  function congThuc(chu) {
    if (!chu.trim() || chu.length > 800) return loi;
    const khung = document.createElement('span');
    try {
      temml.render(chu, khung, { throwOnError: true, trust: false, maxExpand: 250, maxSize: [10, 10] });
      if (!khung.querySelector('math') || !khung.textContent.trim()) return loi;
      for (const the of khung.querySelectorAll('*')) {
        if (the.namespaceURI !== 'http://www.w3.org/1998/Math/MathML') return loi;
        for (const thuocTinh of [...the.attributes]) {
          if (
            !/^(xmlns|display|displaystyle|mathvariant|stretchy|fence|separator|accent|accentunder|linethickness|lspace|rspace|width|height|depth|minsize|maxsize|rowspacing|columnspacing|columnalign|rowalign|scriptlevel|symmetric|movablelimits|largeop|form|notation|mathsize)$/.test(
              thuocTinh.name,
            )
          )
            the.removeAttribute(thuocTinh.name);
        }
      }
      return khung.innerHTML;
    } catch {
      return loi;
    }
  }
  // Chỉ nhận công thức giữa \( và \). Giữ nguyên dấu tiền, mã giữa hai dấu
  // huyền và cặp gạch chéo ngược. Dùng chung khi tìm công thức dưới con trỏ.
  function cacDoan(chu) {
    return chu.matchAll(
      /`[^`\n]*`|\\\\|\\\(([^\n]*?)\\\)|\\\(|\\\)|\[ảnh:(\d+)\]|(\*\*|\*|\+\+|\^|~)([^\\\[\n`]+?)\3/gu,
    );
  }
  function hien(giaTri) {
    if (!laNangCao(giaTri)) return maHoa(giaTri);
    try {
      const { chu, anh } = doc(giaTri);
      let soAnh = 0,
        soCongThuc = 0;
      const dinhDang = { '**': 'strong', '*': 'em', '++': 'u', '^': 'sup', '~': 'sub' };
      function dong(s) {
        let viTri = 0,
          ketQua = '';
        for (const mau of cacDoan(s)) {
          ketQua += maHoa(s.slice(viTri, mau.index));
          viTri = mau.index + mau[0].length;
          if (mau[1] !== undefined) ketQua += ++soCongThuc <= 100 ? congThuc(mau[1]) : loi;
          else if (mau[2]) {
            const tep = anh[Number(mau[2]) - 1];
            ketQua +=
              ++soAnh <= 12 && /^data:image\/(?:png|jpeg);base64,[A-Za-z0-9+/]+={0,2}$/.test(tep)
                ? `<img class="anh-de" src="${tep}" alt="Hình ${mau[2]}">`
                : loi;
          } else if (mau[3]) {
            const the = dinhDang[mau[3]];
            ketQua += `<${the}>${maHoa(mau[4])}</${the}>`;
          } else if (mau[0].startsWith('`') || mau[0] === '\\\\') ketQua += maHoa(mau[0]);
          else ketQua += loi;
        }
        return ketQua + maHoa(s.slice(viTri));
      }
      return '<span class="noi-dung-de">' + chu.split('\n').map(dong).join('<br>') + '</span>';
    } catch {
      return loi;
    }
  }
  return { laNangCao, doc, goi, hien, cacDoan, congThuc };
})();
