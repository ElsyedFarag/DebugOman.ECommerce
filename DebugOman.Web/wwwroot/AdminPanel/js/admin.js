$(document).ready(function () {
    // ========== PROFESSIONAL DROPDOWN SIDEBAR ==========
    function initDropdowns() {
        $('.nav-link-parent').each(function () {
            const dropdownId = $(this).data('dropdown');
            const submenu = $('#' + dropdownId);
            if (submenu.length) {
                $(this).off('click.toggle').on('click.toggle', function (e) {
                    e.preventDefault();
                    e.stopPropagation();
                    const isOpen = $(this).hasClass('open');
                    // Close other dropdowns for clean UX
                    if (!isOpen) {
                        $('.nav-link-parent').not(this).removeClass('open');
                        $('.nav-submenu').removeClass('show');
                    }
                    $(this).toggleClass('open');
                    submenu.toggleClass('show');
                });
                // Persist open state if active child exists
                if (submenu.find('.nav-sub-link.active').length) {
                    $(this).addClass('open');
                    submenu.addClass('show');
                }
            }
        });
        // Active link highlighting
        const currentPath = window.location.pathname;
        $('.nav-sub-link, .nav-link').each(function () {
            const linkPath = $(this).attr('href');
            if (linkPath && linkPath !== '#' && currentPath === linkPath) {
                $('.nav-sub-link, .nav-link').removeClass('active');
                $(this).addClass('active');
                const parentSub = $(this).closest('.nav-submenu');
                if (parentSub.length) {
                    const parentTrigger = $('.nav-link-parent[data-dropdown="' + parentSub.attr('id') + '"]');
                    parentTrigger.addClass('open');
                    parentSub.addClass('show');
                }
            }
        });
    }

    // Sidebar Toggle
    function closeSidebar() { $('#appSidebar').removeClass('show'); $('#sidebarOverlay').fadeOut(); $('body').css('overflow', ''); }
    function openSidebar() { $('#appSidebar').addClass('show'); $('#sidebarOverlay').fadeIn(); if (window.innerWidth <= 768) $('body').css('overflow', 'hidden'); }
    $('#sidebarToggle').click(function (e) { e.stopPropagation(); if ($('#appSidebar').hasClass('show')) closeSidebar(); else openSidebar(); });
    $('#sidebarOverlay').click(closeSidebar);
    $('.nav-link, .nav-sub-link').on('click', function () { if (window.innerWidth <= 768) closeSidebar(); });

    // Dark Mode
    function setTheme(theme) {
        if (theme === 'dark') { $('body').addClass('dark-mode'); $('#themeToggle i').removeClass('bi-moon-stars').addClass('bi-brightness-high'); localStorage.setItem('theme', 'dark'); }
        else { $('body').removeClass('dark-mode'); $('#themeToggle i').removeClass('bi-brightness-high').addClass('bi-moon-stars'); localStorage.setItem('theme', 'light'); }
    }
    $('#themeToggle').click(() => { const isDark = $('body').hasClass('dark-mode'); setTheme(isDark ? 'light' : 'dark'); showToast(isDark ? 'Light mode activated ☀️' : 'Dark mode activated 🌙', 'success'); });
    if (localStorage.getItem('theme') === 'dark') setTheme('dark');

    // Global Search
    $('#globalSearch').on('input', function () { let val = $(this).val(); if (val.length > 1) showToast(`Searching for "${val}" (demo)`, 'info'); });

    // Language Switcher
    function applyLanguage(lang) {
        if (lang === 'ar') { $('body').addClass('rtl'); $('html').attr('dir', 'rtl'); }
        else { $('body').removeClass('rtl'); $('html').attr('dir', 'ltr'); }
    }
    $('#langToggleBtn').click(function () { let currentLang = localStorage.getItem('language') || 'en'; let newLang = currentLang === 'en' ? 'ar' : 'en'; let flag = newLang === 'en' ? '~/images/public/flags/us.svg' : '~/images/public/flags/sa.svg'; $('#currentFlagImg').attr('src', flag); localStorage.setItem('language', newLang); applyLanguage(newLang); showToast(newLang === 'ar' ? '🇸🇦 اللغة العربية' : '🇺🇸 English', 'success'); });
    if (localStorage.getItem('language') === 'ar') applyLanguage('ar');

    // Toast Helper
    function showToast(msg, type) { let toast = $(`<div class="toast-notification"><i class="bi bi-info-circle"></i><span>${msg}</span></div>`); $('body').append(toast); setTimeout(() => toast.addClass('show'), 10); setTimeout(() => { toast.removeClass('show'); setTimeout(() => toast.remove(), 300); }, 2500); }

    initDropdowns();

    // Keyboard shortcuts: Cmd/Ctrl + K for search, Ctrl+L for language toggle
    $(document).on('keydown', function (e) {
        if ((e.metaKey || e.ctrlKey) && e.key === 'k') { e.preventDefault(); $('#globalSearch').focus(); showToast('🔍 Search focused', 'info'); }
        if ((e.metaKey || e.ctrlKey) && e.key === 'l') {
            e.preventDefault();
            let currentLang = localStorage.getItem('language') || 'en';
            let newLang = currentLang === 'en' ? 'ar' : 'en';
            let flag = newLang === 'en' ? '~/images/public/flags/us.svg' : '~/images/public/flags/sa.svg';
            $('#currentFlagImg').attr('src', flag);
            localStorage.setItem('language', newLang);
            applyLanguage(newLang);
            showToast(newLang === 'ar' ? '🇸🇦 تم التبديل إلى العربية (Ctrl+L)' : '🇺🇸 Switched to English (Ctrl+L)', 'info');
        }
    });
});