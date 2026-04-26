$(document).ready(function () {

    // ========== DROPDOWNS ==========
    function initDropdowns() {
        $('.nav-link-parent').each(function () {
            const dropdownId = $(this).data('dropdown');
            const submenu = $('#' + dropdownId);

            if (!submenu.length) return;

            $(this).off('click.toggle').on('click.toggle', function (e) {
                e.preventDefault();
                e.stopPropagation();

                const isOpen = $(this).hasClass('open');

                if (!isOpen) {
                    $('.nav-link-parent').not(this).removeClass('open');
                    $('.nav-submenu').removeClass('show');
                }

                $(this).toggleClass('open');
                submenu.toggleClass('show');
            });

            if (submenu.find('.nav-sub-link.active').length) {
                $(this).addClass('open');
                submenu.addClass('show');
            }
        });

        const currentPath = window.location.pathname;

        $('.nav-sub-link, .nav-link').each(function () {
            const linkPath = $(this).attr('href');

            if (linkPath && linkPath !== '#' && currentPath === linkPath) {
                $('.nav-sub-link, .nav-link').removeClass('active');
                $(this).addClass('active');

                const parentSub = $(this).closest('.nav-submenu');

                if (parentSub.length) {
                    $('.nav-link-parent[data-dropdown="' + parentSub.attr('id') + '"]')
                        .addClass('open');

                    parentSub.addClass('show');
                }
            }
        });
    }

    // ========== SIDEBAR ==========
    function closeSidebar() {
        $('#appSidebar').removeClass('show');
        $('#sidebarOverlay').fadeOut();
        $('body').css('overflow', '');
    }

    function openSidebar() {
        $('#appSidebar').addClass('show');
        $('#sidebarOverlay').fadeIn();
        if (window.innerWidth <= 768) $('body').css('overflow', 'hidden');
    }

    $('#sidebarToggle').on('click', function (e) {
        e.stopPropagation();
        $('#appSidebar').hasClass('show') ? closeSidebar() : openSidebar();
    });

    $('#sidebarOverlay').on('click', closeSidebar);

    $('.nav-link, .nav-sub-link').on('click', function () {
        if (window.innerWidth <= 768) closeSidebar();
    });

    // ========== DARK MODE ==========
    function setTheme(theme) {
        const isDark = theme === 'dark';

        $('body').toggleClass('dark-mode', isDark);

        $('#themeToggle i')
            .toggleClass('bi-moon-stars', !isDark)
            .toggleClass('bi-brightness-high', isDark);

        localStorage.setItem('theme', theme);
    }

    $('#themeToggle').on('click', function () {
        const isDark = $('body').hasClass('dark-mode');
        setTheme(isDark ? 'light' : 'dark');

        showToast(
            isDark ? 'Light mode activated ☀️' : 'Dark mode activated 🌙',
            'success'
        );
    });

    if (localStorage.getItem('theme') === 'dark') {
        setTheme('dark');
    }


    // ========== LANGUAGE ==========
    function applyLanguage(lang) {
        const isArabic = lang === 'ar';

        $('body').toggleClass('rtl', isArabic);
        $('html').attr('dir', isArabic ? 'rtl' : 'ltr');
    }

    $('#langToggleBtn').on('click', function () {
        let currentLang = localStorage.getItem('language') || 'en';
        let newLang = currentLang === 'en' ? 'ar' : 'en';

        let flag = newLang === 'en'
            ? '~/images/public/flags/us.svg'
            : '~/images/public/flags/sa.svg';

        $('#currentFlagImg').attr('src', flag);

        localStorage.setItem('language', newLang);
        applyLanguage(newLang);

        showToast(
            newLang === 'ar' ? '🇸🇦 اللغة العربية' : '🇺🇸 English',
            'success'
        );
    });

    if (localStorage.getItem('language') === 'ar') {
        applyLanguage('ar');
    }

    // ========== UTC CONVERT ==========
    function convertAllUtcDates() {
        document.querySelectorAll(".utc-time").forEach(function (el) {
            const utc = el.innerText?.trim();
            if (!utc) return;

            const date = new Date(utc);
            if (!isNaN(date)) {
                el.innerText = date.toLocaleString();
            }
        });
    }

    // ========== TOAST ==========
    function showToast(msg, type) {
        let toast = $(`
            <div class="toast-notification ${type}">
                <i class="bi bi-info-circle"></i>
                <span>${msg}</span>
            </div>
        `);

        $('body').append(toast);

        setTimeout(() => toast.addClass('show'), 10);

        setTimeout(() => {
            toast.removeClass('show');
            setTimeout(() => toast.remove(), 300);
        }, 2500);
    }

    // ========== INIT ==========
    initDropdowns();
    convertAllUtcDates();

    // ========== KEYBOARD SHORTCUTS ==========
    $(document).on('keydown', function (e) {

        
        // Ctrl + L Language
        if ((e.metaKey || e.ctrlKey) && e.key === 'l') {
            e.preventDefault();

            let currentLang = localStorage.getItem('language') || 'en';
            let newLang = currentLang === 'en' ? 'ar' : 'en';

            let flag = newLang === 'en'
                ? '~/images/public/flags/us.svg'
                : '~/images/public/flags/sa.svg';

            $('#currentFlagImg').attr('src', flag);

            localStorage.setItem('language', newLang);
            applyLanguage(newLang);

            showToast(
                newLang === 'ar'
                    ? '🇸🇦 تم التبديل إلى العربية'
                    : '🇺🇸 Switched to English',
                'info'
            );
        }
    });

});