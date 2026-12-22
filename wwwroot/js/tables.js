// ================== NHÃN HIỂN THỊ ==================
const Labels = {
    // Hành động trong lịch sử xử lý đề (bảng exam_history)
    HISTORY_ACTION: {
        Create: { text: 'Tạo đề', cls: 'gray', icon: 'plus-circle' },
        Update: { text: 'Sửa đề', cls: 'blue', icon: 'pencil' },
        Submit: { text: 'Gửi duyệt', cls: 'amber', icon: 'send' },
        Approve: { text: 'Duyệt', cls: 'green', icon: 'check-circle' },
        Reject: { text: 'Yêu cầu chỉnh sửa', cls: 'red', icon: 'arrow-return-left' },
        Validate: { text: 'Kiểm tra hợp lệ', cls: 'blue', icon: 'shield-check' },
        ReadyToPrint: { text: 'Xác nhận in', cls: 'blue', icon: 'printer' },
        Print: { text: 'In / xuất PDF', cls: 'purple', icon: 'file-earmark-pdf' }
    },

    // Hành động trong nhật ký hoạt động (bảng activity_logs)
    LOG_ACTION: {
        Login: { text: 'Đăng nhập', cls: 'green', icon: 'box-arrow-in-right' },
        LoginFailed: { text: 'Đăng nhập thất bại', cls: 'red', icon: 'x-octagon' },
        LoginBlocked: { text: 'Đăng nhập bị chặn', cls: 'amber', icon: 'lock' },
        ChangePassword: { text: 'Đổi mật khẩu', cls: 'blue', icon: 'key' },
        CreateUser: { text: 'Tạo tài khoản', cls: 'green', icon: 'person-plus' },
        UpdateUser: { text: 'Sửa tài khoản', cls: 'blue', icon: 'pencil-square' },
        LockUser: { text: 'Khóa tài khoản', cls: 'red', icon: 'lock-fill' },
        UnlockUser: { text: 'Mở khóa tài khoản', cls: 'green', icon: 'unlock' },
        ResetPassword: { text: 'Đặt lại mật khẩu', cls: 'amber', icon: 'key-fill' },
        PrintExam: { text: 'In đề', cls: 'purple', icon: 'printer' },
        ExportPdf: { text: 'Xuất PDF', cls: 'purple', icon: 'file-earmark-pdf' }
    },

    EXAM_TYPE: { MultipleChoice: 'Trắc nghiệm', Essay: 'Tự luận', Mixed: 'Kết hợp' },
    QUESTION_TYPE: { MultipleChoice: 'Trắc nghiệm', Essay: 'Tự luận' },
    DIFFICULTY: { Easy: 'Dễ', Medium: 'Trung bình', Hard: 'Khó' },

    // Tạo nhãn có màu và icon; gặp hành động lạ thì hiện nguyên tên
    badge(map, key) {
        const m = map[key] || { text: key, cls: 'gray', icon: 'dot' };
        return `<span class="badge badge-${m.cls}"><i class="bi bi-${m.icon}"></i>${UI.esc(m.text)}</span>`;
    },

    text(map, key) {
        return (map[key] && map[key].text) || key;
    }
};

// ================== THANH PHÂN TRANG ==================
// el: phần tử <div class="pagination">; state: { page, pageSize, total }; onChange(trangMới)
const Pager = {
    render(el, { page, pageSize, total }, onChange) {
        if (!total) { el.innerHTML = ''; return; }

        const pages = Math.max(1, Math.ceil(total / pageSize));
        const from = (page - 1) * pageSize + 1;
        const to = Math.min(total, page * pageSize);

        // Chỉ hiện trang đầu, trang cuối và các trang sát trang hiện tại
        const nums = [...new Set([1, pages, page - 1, page, page + 1])]
            .filter(n => n >= 1 && n <= pages)
            .sort((a, b) => a - b);

        let buttons = '';
        let prev = 0;
        for (const n of nums) {
            if (prev && n - prev > 1) buttons += '<span class="text-muted">…</span>';
            buttons += `<button class="btn btn-sm ${n === page ? '' : 'btn-secondary'}" data-p="${n}">${n}</button>`;
            prev = n;
        }

        el.innerHTML = `
      <div>Hiển thị ${from}–${to} / ${total}</div>
      <div class="pages">
        <button class="btn btn-secondary btn-sm" data-p="${page - 1}" ${page <= 1 ? 'disabled' : ''} aria-label="Trang trước"><i class="bi bi-chevron-left"></i></button>
        ${buttons}
        <button class="btn btn-secondary btn-sm" data-p="${page + 1}" ${page >= pages ? 'disabled' : ''} aria-label="Trang sau"><i class="bi bi-chevron-right"></i></button>
      </div>`;

        el.onclick = (e) => {
            const btn = e.target.closest('button[data-p]');
            if (!btn || btn.disabled) return;
            const p = Number(btn.dataset.p);
            if (p >= 1 && p <= pages && p !== page) onChange(p);
        };
    }
};
// Sắp xếp mảng trước khi phân trang. Hai bảng nhật ký phía máy chủ chỉ đổi cỡ trang.
function tableControls(columns, redraw, size=15) {
 const head=document.querySelector('.table thead');
 const bar=document.querySelector('.toolbar');
 const controls=document.createElement('label');
 controls.className='line-limit';
 controls.innerHTML='Số dòng <select aria-label="Số dòng mỗi trang">'+[10,15,20,30,50].map(n=>`<option ${n===size?'selected':''}>${n}</option>`).join('')+'</select>';
 (bar||head.closest('.table-wrap').parentElement).append(controls);
 let sort=-1,dir=1;
 controls.querySelector('select').onchange=e=>{size=Number(e.target.value);redraw(size)};
 const collator=new Intl.Collator('vi',{numeric:true,sensitivity:'base'});
 const headers=[...head.querySelectorAll('th')];
 columns.forEach((field,i)=>{
 const th=headers[i],btn=document.createElement('button');
 btn.type='button';btn.textContent=th.textContent.trim();btn.className='sort-key';
 btn.title='Sắp xếp theo '+btn.textContent;
 btn.onclick=()=>{
 dir=sort===i?-dir:1;sort=i;
 headers.forEach(x=>x.removeAttribute('aria-sort'));
 th.setAttribute('aria-sort',dir===1?'ascending':'descending');
 redraw(size);
 };
 th.replaceChildren(btn);
 });
 const highlight=()=>bar?.querySelectorAll('.form-control').forEach(x=>x.classList.toggle('filtered',!!x.value));
 bar?.addEventListener('input',highlight);
 const rows=document.getElementById('rows');
 new MutationObserver(highlight).observe(rows,{childList:true});
 return data=>{
 if(sort<0)return data;
 const field=columns[sort];
 const get=typeof field==='function'?field:r=>r[field];
 return [...data].sort((a,b)=>dir*collator.compare(get(a)??'',get(b)??''));
 };
}

function catalogue(columns,render){
 const pager=document.createElement('div');
 pager.className='pagination';
 document.querySelector('.table-wrap').after(pager);
 let page=1,size=15;
 const order=tableControls(columns,n=>{size=n;page=1;render()});
 document.querySelector('.toolbar').addEventListener('input',()=>page=1);
 document.getElementById('clear-filter')?.addEventListener('click',()=>page=1);
 const rows=document.getElementById('rows');
 new MutationObserver(()=>{if(rows.querySelector('td[colspan]'))pager.replaceChildren()}).observe(rows,{childList:true});
 return data=>{
 page=Math.min(page,Math.max(1,Math.ceil(data.length/size)));
 Pager.render(pager,{page,pageSize:size,total:data.length},p=>{page=p;render()});
 return order(data).slice((page-1)*size,page*size)
 };
}
