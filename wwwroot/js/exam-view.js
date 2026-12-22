// Các hàm dựng HTML để hiển thị một đề thi. Cần nạp ui.js và tables.js trước.
const ExamView = {
    info(label, value) {
        return `<div class="info-item"><small>${label}</small>${value}</div>`;
    },

    questionHtml(q) {
        const options = q.options.map(o => `
      <div class="opt ${o.isCorrect ? 'correct' : ''}">
        ${UI.esc(o.label)}. ${UI.esc(o.content)}
        ${o.isCorrect ? '<i class="bi bi-check-circle-fill" style="color: var(--success)"></i>' : ''}
      </div>`).join('');

        return `
      <div class="q-item">
        <div class="q-head">
          <b>Câu ${q.orderNo}</b>
          <span class="badge badge-blue">${UI.esc(Labels.QUESTION_TYPE[q.questionType] || q.questionType)}</span>
          <span class="badge badge-gray">${UI.esc(Labels.DIFFICULTY[q.difficulty] || q.difficulty)}</span>
          <span class="badge badge-amber">${q.score} điểm</span>
        </div>
        <div class="q-content">${UI.esc(q.content)}</div>
        ${options}
      </div>`;
    },

    historyHtml(list) {
        if (!list.length) return '<div class="text-muted">Chưa có lịch sử</div>';
        return `<ul class="timeline">${list.map(h => {
            const change = h.fromStatus && h.fromStatus !== h.toStatus
                ? `${UI.statusBadge(h.fromStatus)} <i class="bi bi-arrow-right"></i> ${UI.statusBadge(h.toStatus)}`
                : UI.statusBadge(h.toStatus);
            return `
        <li class="tl-item">
          <div class="flex items-center wrap gap-8">${Labels.badge(Labels.HISTORY_ACTION, h.action)} ${change}</div>
          <div class="tl-meta"><i class="bi bi-person"></i> ${UI.esc(h.performerName)} · ${UI.fmtDateTime(h.createdAt)}</div>
          ${h.comment ? `<div class="tl-comment">${UI.esc(h.comment)}</div>` : ''}
        </li>`;
        }).join('')}</ul>`;
    }
};