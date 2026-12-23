export const $ = (id) => document.getElementById(id),
  esc = (x) => GiaoDien.maHoaHtml(x);
export const nut = (id, text, main = false) =>
  '<button type="button" class="btn btn-sm ' +
  (main ? '' : 'btn-secondary') +
  '" id="' +
  id +
  '">' +
  text +
  '</button>';
export const chon = (id, ten, items) =>
  '<label>' +
  ten +
  '<select class="form-control" id="' +
  id +
  '">' +
  items.map(([v, s]) => '<option value="' + esc(v) + '">' + esc(s) + '</option>').join('') +
  '</select></label>';
export const nhap = (id, ten, value = '', type = 'text') =>
  '<label>' +
  ten +
  '<input class="form-control" id="' +
  id +
  '" type="' +
  type +
  '" value="' +
  esc(value) +
  '"></label>';
export function bam(id, fn) {
  $(id).onclick = async (e) => {
    const b = e.currentTarget;
    b.disabled = true;
    try {
      await fn(e);
    } catch (err) {
      GiaoDien.baoLoi(err.message);
    } finally {
      b.disabled = false;
    }
  };
}
export async function tai(url, name) {
  const { blob } = await taiTep(url);
  const a = document.createElement('a');
  a.href = URL.createObjectURL(blob);
  a.download = name;
  a.click();
  setTimeout(() => URL.revokeObjectURL(a.href), 30000);
}
export function bang(cols, rows) {
  return (
    '<div class="cuon"><table><thead><tr>' +
    cols.map((x) => '<th>' + esc(x) + '</th>').join('') +
    '</tr></thead><tbody>' +
    rows.map((row) => '<tr>' + row.map((x) => '<td>' + x + '</td>').join('') + '</tr>').join('') +
    '</tbody></table></div>'
  );
}
