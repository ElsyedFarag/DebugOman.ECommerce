$(document).ready(function () {
    // Sidebar toggle
    $('#sidebarToggle').click(function () {
        $('.app-sidebar').toggleClass('show');
    });
    $(document).click(function (event) {
        if (!$(event.target).closest('.app-sidebar').length &&
            !$(event.target).closest('#sidebarToggle').length &&
            window.innerWidth <= 768) {
            $('.app-sidebar').removeClass('show');
        }
    });

    // Dark mode toggle
    $('#themeToggle').click(function () {
        $('body').toggleClass('dark-mode');
        const icon = $(this).find('i');
        if ($('body').hasClass('dark-mode')) {
            icon.removeClass('bi-moon-stars').addClass('bi-brightness-high');
            localStorage.setItem('theme', 'dark');
        } else {
            icon.removeClass('bi-brightness-high').addClass('bi-moon-stars');
            localStorage.setItem('theme', 'light');
        }
    });
    if (localStorage.getItem('theme') === 'dark') {
        $('body').addClass('dark-mode');
        $('#themeToggle i').removeClass('bi-moon-stars').addClass('bi-brightness-high');
    }

    // Active link highlighting based on current path
    const currentPath = window.location.pathname;
    $('.nav-link').each(function () {
        const linkPath = $(this).attr('href');
        if (linkPath && linkPath !== '#' && currentPath === linkPath) {
            $('.nav-link').removeClass('active');
            $(this).addClass('active');
        }
    });

    // Keyboard shortcut for search
    $(document).on('keydown', function (e) {
        if ((e.metaKey || e.ctrlKey) && e.key === 'k') {
            e.preventDefault();
            $('.header-search input').focus();
        }
        if (e.key === 'Escape') {
            $('.header-search input').blur();
        }
    });
});

// Global toast helper
function showToast(message, type = 'success') {
    const toast = $(`
                <div class="toast-notification ${type}">
                    <i class="bi ${type === 'success' ? 'bi-check-circle-fill' : 'bi-exclamation-circle-fill'}"></i>
                    <span>${message}</span>
                </div>
            `);
    $('body').append(toast);
    setTimeout(() => toast.addClass('show'), 10);
    setTimeout(() => {
        toast.removeClass('show');
        setTimeout(() => toast.remove(), 300);
    }, 3000);
}
