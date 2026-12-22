// ================== QUẢN LÝ ĐĂNG NHẬP (lưu trong localStorage) ==================
const Auth = {
    getToken() { return localStorage.getItem('token'); },

    getUser() {
        try { return JSON.parse(localStorage.getItem('user')); }
        catch { return null; }
    },

    // Lưu kết quả của POST /api/auth/login
    save(login) {
        localStorage.setItem('token', login.token);
        localStorage.setItem('expiresAt', login.expiresAt);
        localStorage.setItem('user', JSON.stringify(login.user));
    },

    updateUser(patch) {
        localStorage.setItem('user', JSON.stringify({ ...this.getUser(), ...patch }));
    },

    clear() {
        Object.keys(sessionStorage).filter(k=>k.startsWith('exam-draft:')).forEach(k=>sessionStorage.removeItem(k));
        ['token', 'expiresAt', 'user'].forEach(k => localStorage.removeItem(k));
    },

    isLoggedIn() {
        const exp = new Date(localStorage.getItem('expiresAt'));
        return !!this.getToken() && exp > new Date();
    },

    logout() {
        this.clear();
        location.href = '/login.html';
    },

    // Trang nào cần đăng nhập thì gọi hàm này; chưa đăng nhập sẽ bị đưa về trang login
    requireLogin() {
        if (!this.isLoggedIn()) { this.logout(); return null; }
        return this.getUser();
    }
};

// ================== GỌI API ==================
class ApiError extends Error {
    constructor(status, message) {
        super(message);
        this.status = status;
    }
}

// Gom thông báo lỗi từ nhiều dạng server có thể trả về
function extractMessage(data, status) {
    if (data) {
        if (data.message) {
            let msg = data.message;
            // Dạng { message, errors: ["...", "..."] } (ví dụ lỗi khi gửi đề duyệt)
            if (Array.isArray(data.errors) && data.errors.length) msg += '\n• ' + data.errors.join('\n• ');
            return msg;
        }
        // Dạng lỗi kiểm tra dữ liệu của ASP.NET: { errors: { Field: ["..."] } }
        if (data.errors && typeof data.errors === 'object') {
            const all = Object.values(data.errors).flat();
            if (all.length) return all.join('\n');
        }
        if (data.title) return data.title;
    }
    if (status === 403) return 'Bạn không có quyền thực hiện thao tác này';
    if (status === 404) return 'Không tìm thấy dữ liệu';
    if (status >= 500) return 'Lỗi máy chủ, vui lòng thử lại sau';
    return 'Có lỗi xảy ra (mã ' + status + ')';
}

// Hàm gọi API chung: tự gắn token, tự đọc JSON, lỗi thì ném ra ApiError
async function api(method, url, body, opts = {}) {
    const headers = {};
    const token = opts.auth === false ? null : Auth.getToken();
    if (token) headers['Authorization'] = 'Bearer ' + token;
    if (body !== undefined) headers['Content-Type'] = 'application/json';

    let res;
    try {
        res = await fetch(url, {
            method,
            headers,
            body: body !== undefined ? JSON.stringify(body) : undefined
        });
    } catch {
        throw new ApiError(0, 'Không kết nối được máy chủ, hãy kiểm tra lại');
    }

    let data = null;
    const text = await res.text();
    if (text) {
        try { data = JSON.parse(text); } catch { data = null; }
    }

    // Token hết hạn hoặc bị từ chối: đưa về trang đăng nhập
    if (res.status === 401 && token) {
        Auth.logout();
        throw new ApiError(401, 'Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại');
    }

    if (!res.ok) throw new ApiError(res.status, extractMessage(data, res.status));
    return data;
}

// Cách gọi ngắn gọn: await API.get('/api/exams')
const API = {
    get: (url) => api('GET', url),
    post: (url, body) => api('POST', url, body),
    put: (url, body) => api('PUT', url, body),
    delete: (url) => api('DELETE', url)
};

// Tạo query string, bỏ qua giá trị rỗng: qs({ keyword: 'abc', status: '' }) => "?keyword=abc"
function qs(params) {
    const p = new URLSearchParams();
    for (const [k, v] of Object.entries(params)) {
        if (v !== undefined && v !== null && v !== '') p.append(k, v);
    }
    const s = p.toString();
    return s ? '?' + s : '';
}

// Tải file (PDF...) có gắn token. Trả về { blob }. Lỗi thì ném ApiError với thông báo từ server.
async function apiBlob(url) {
    const token = Auth.getToken();
    let res;
    try {
        res = await fetch(url, { headers: token ? { 'Authorization': 'Bearer ' + token } : {} });
    } catch {
        throw new ApiError(0, 'Không kết nối được máy chủ, hãy kiểm tra lại');
    }

    if (res.status === 401 && token) {
        Auth.logout();
        throw new ApiError(401, 'Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại');
    }

    if (!res.ok) {
        let data = null;
        try { data = JSON.parse(await res.text()); } catch { data = null; }
        throw new ApiError(res.status, extractMessage(data, res.status));
    }

    return { blob: await res.blob() };
}