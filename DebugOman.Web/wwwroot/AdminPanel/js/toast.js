window.showToast = function (msg, type) {
    let icon = type === "success" ? "bi-check-circle" : "bi-exclamation-circle";

    let toast = $(`<div class="toast-notification ${type}">
        <i class="bi ${icon}"></i>
        <span>${msg}</span>
    </div>`);

    $('body').append(toast);

    setTimeout(() => toast.addClass('show'), 10);

    setTimeout(() => {
        toast.removeClass('show');
        setTimeout(() => toast.remove(), 300);
    }, 2500);
};