$(document).ready(function () {
    // Sidebar toggle
    $('#sidebarToggle').click(function () {
        $('#appSidebar').toggleClass('show');
        if ($('#appSidebar').hasClass('show')) {
            $('#sidebarOverlay').fadeIn();
        } else {
            $('#sidebarOverlay').fadeOut();
        }
    });

    // Close sidebar when clicking on overlay
    $('#sidebarOverlay').click(function () {
        $('#appSidebar').removeClass('show');
        $(this).fadeOut();
    });

    // Close sidebar when clicking outside on mobile
    $(document).click(function (event) {
        if (!$(event.target).closest('.app-sidebar').length &&
            !$(event.target).closest('#sidebarToggle').length &&
            window.innerWidth <= 768) {
            $('#appSidebar').removeClass('show');
            $('#sidebarOverlay').fadeOut();
        }
    });

    // Dark mode toggle
    $('#themeToggle').click(function () {
        $('body').toggleClass('dark-mode');
        const icon = $(this).find('i');
        if ($('body').hasClass('dark-mode')) {
            icon.removeClass('bi-moon-stars').addClass('bi-brightness-high');
            localStorage.setItem('theme', 'dark');
            showToast('Dark mode activated', 'success');
        } else {
            icon.removeClass('bi-brightness-high').addClass('bi-moon-stars');
            localStorage.setItem('theme', 'light');
            showToast('Light mode activated', 'success');
        }
    });

    // Load saved theme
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

    // Keyboard shortcut for search (Cmd/Ctrl + K)
    $(document).on('keydown', function (e) {
        if ((e.metaKey || e.ctrlKey) && e.key === 'k') {
            e.preventDefault();
            $('.header-search input').focus();
            showToast('Search focused. Type your query...', 'info');
        }
        if (e.key === 'Escape') {
            $('.header-search input').blur();
        }
    });

    // Auto-close dropdowns when clicking outside (improved mobile experience)
    $(document).on('click', function (e) {
        if (!$(e.target).closest('.dropdown').length) {
            $('.dropdown-menu').removeClass('show');
        }
    });

    // Smooth scroll for anchor links
    $('a[href^="#"]').not('[data-bs-toggle]').on('click', function (e) {
        const target = $(this.getAttribute('href'));
        if (target.length) {
            e.preventDefault();
            $('html, body').stop().animate({
                scrollTop: target.offset().top - 80
            }, 500);
        }
    });
});

// Global toast helper function
function showToast(message, type = 'success') {
    // Remove existing toasts if too many
    if ($('.toast-notification').length >= 3) {
        $('.toast-notification:first').remove();
    }

    const iconMap = {
        'success': 'bi-check-circle-fill',
        'error': 'bi-exclamation-circle-fill',
        'warning': 'bi-exclamation-triangle-fill',
        'info': 'bi-info-circle-fill'
    };

    const toast = $(`
                <div class="toast-notification ${type}">
                    <i class="bi ${iconMap[type] || iconMap.success}"></i>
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

// Handle window resize to close sidebar on desktop
$(window).on('resize', function () {
    if (window.innerWidth > 768) {
        $('#appSidebar').removeClass('show');
        $('#sidebarOverlay').fadeOut();
    }
});

// Prevent body scroll when sidebar is open on mobile
$('#appSidebar').on('show', function () {
    if (window.innerWidth <= 768) {
        $('body').css('overflow', 'hidden');
    }
});

$('#appSidebar').on('hide', function () {
    $('body').css('overflow', '');
});