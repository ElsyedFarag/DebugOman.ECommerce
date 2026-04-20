$(document).ready(function () {
    // Sidebar toggle
    $('#sidebarToggle').click(function () {
        $('.app-sidebar').toggleClass('show');
    });

    // Close sidebar on outside click (mobile)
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

    // Load saved theme
    if (localStorage.getItem('theme') === 'dark') {
        $('body').addClass('dark-mode');
        $('#themeToggle i').removeClass('bi-moon-stars').addClass('bi-brightness-high');
    }

    // Active navigation highlighting
    const currentPath = window.location.pathname;
    $('.nav-link').each(function () {
        const linkPath = $(this).attr('href');
        if (linkPath && currentPath === linkPath) {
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

// Toast notification function
function showToast(message, type = 'success') {
    const toast = $(`
        <div class="toast-notification ${type}">
            <i class="bi ${type === 'success' ? 'bi-check-circle-fill' : 'bi-exclamation-circle-fill'}"></i>
            <span>${message}</span>
        </div>
    `);

    $('body').append(toast);

    setTimeout(() => {
        toast.addClass('show');
    }, 10);

    setTimeout(() => {
        toast.removeClass('show');
        setTimeout(() => {
            toast.remove();
        }, 300);
    }, 3000);
}

// Toast styles
const toastStyles = `
    .toast-notification {
        position: fixed;
        bottom: 24px;
        right: 24px;
        background: white;
        padding: 14px 20px;
        border-radius: 12px;
        display: flex;
        align-items: center;
        gap: 12px;
        box-shadow: 0 10px 25px rgba(0,0,0,0.1);
        z-index: 10000;
        transform: translateX(400px);
        transition: transform 0.2s ease;
        font-size: 13px;
        font-weight: 500;
        border-left: 3px solid;
    }
    
    .toast-notification.show {
        transform: translateX(0);
    }
    
    .toast-notification.success {
        border-left-color: var(--success);
    }
    
    .toast-notification.success i {
        color: var(--success);
    }
    
    .toast-notification.error {
        border-left-color: var(--danger);
    }
    
    .toast-notification.error i {
        color: var(--danger);
    }
    
    body.dark-mode .toast-notification {
        background: var(--gray-800);
        color: white;
    }
`;

$('head').append(`<style>${toastStyles}</style>`);