// بحث عام مُصلح - إصلاح مشكلة Dropdown
let searchTimeout;
let isLoading = false;

$(document).ready(function () {
    console.log('Search initialized');

    if ($('#globalSearch').length) {
        $('#globalSearch').off('input').on('input', function () {
            clearTimeout(searchTimeout);
            const query = $(this).val().trim();

            if (query.length >= 2) {
                searchTimeout = setTimeout(() => {
                    performQuickSearch(query);
                }, 500);
            } else if (query.length === 0) {
                hideSearchDropdown();
            }
        });

        $('#globalSearch').off('keypress').on('keypress', function (e) {
            if (e.which === 13) {
                e.preventDefault();
                const query = $(this).val().trim();
                if (query.length >= 2) {
                    hideSearchDropdown();
                    window.location.href = `/Admin/Search?q=${encodeURIComponent(query)}`;
                }
            }
        });

        // منع انتشار الحدث عند النقر داخل حقل البحث
        $('#globalSearch').off('click').on('click', function (e) {
            e.stopPropagation();
        });
    }
});

// اختصار Ctrl+K
$(document).off('keydown.search').on('keydown.search', function (e) {
    if ((e.ctrlKey || e.metaKey) && e.key === 'k') {
        e.preventDefault();
        $('#globalSearch').focus();
    }
});

function performQuickSearch(query) {
    if (isLoading) return;
    isLoading = true;

    showLoadingDropdown();

    $.ajax({
        url: '/Admin/Search/QuickSearch',
        type: 'GET',
        data: { q: query },
        timeout: 10000,
        success: function (response) {
            if (response && response.success) {
                if (response.results && response.results.length > 0) {
                    showSearchDropdown(response.results, query);
                } else {
                    showNoResultsDropdown(query);
                }
            } else {
                hideSearchDropdown();
            }
        },
        error: function (xhr, status, error) {
            console.error('Search error:', error);
            hideSearchDropdown();
        },
        complete: function () {
            isLoading = false;
        }
    });
}

function showLoadingDropdown() {
    hideSearchDropdown();

    let html = `
        <div class="search-dropdown" id="searchDropdown">
            <div class="search-dropdown-body text-center py-4">
                <div class="spinner-border text-primary" role="status">
                    <span class="visually-hidden">جاري البحث...</span>
                </div>
                <p class="mt-2 text-muted mb-0">جاري البحث...</p>
            </div>
        </div>
    `;

    $('.header-search').append(html);
    positionDropdown();
}

function showNoResultsDropdown(query) {
    hideSearchDropdown();

    let html = `
        <div class="search-dropdown" id="searchDropdown">
            <div class="search-dropdown-header d-flex justify-content-between align-items-center">
                <strong>🔍 لا توجد نتائج</strong>
                <button type="button" class="close-dropdown btn-close" aria-label="Close"></button>
            </div>
            <div class="search-dropdown-body text-center py-4">
                <i class="bi bi-inbox fs-1 text-muted"></i>
                <p class="mt-2 text-muted mb-0">لم نجد أي نتائج لـ "<strong>${escapeHtml(query)}</strong>"</p>
                <small class="text-muted d-block mt-2">
                    جرب كلمات أخرى أو 
                    <a href="/Admin/Search?q=${encodeURIComponent(query)}">ابحث في كل الأقسام</a>
                </small>
            </div>
        </div>
    `;

    $('.header-search').append(html);
    positionDropdown();
    bindDropdownEvents();
}

function showSearchDropdown(results, query) {
    hideSearchDropdown();

    // تجميع النتائج حسب النوع
    const grouped = {};
    results.forEach(item => {
        const type = item.type || 'other';
        if (!grouped[type]) grouped[type] = [];
        grouped[type].push(item);
    });

    const typeNames = {
        'product': '📦 المنتجات',
        'order': '🛒 الطلبات',
        'invoice': '📄 الفواتير',
        'customer': '👤 العملاء',
        'employee': '👥 الموظفين',
        'quotation': '📋 عروض الأسعار',
        'purchaseorder': '📦 أوامر الشراء',
        'supplier': '🏢 الموردين',
        'other': '🔍 نتائج أخرى'
    };

    let html = `
        <div class="search-dropdown" id="searchDropdown">
            <div class="search-dropdown-header d-flex justify-content-between align-items-center">
                <strong>نتائج البحث عن: "${escapeHtml(query)}"</strong>
                <button type="button" class="close-dropdown btn-close" aria-label="Close"></button>
            </div>
            <div class="search-dropdown-body">
    `;

    for (const [type, items] of Object.entries(grouped)) {
        const typeName = typeNames[type] || type;
        html += `
            <div class="search-group">
                <div class="search-group-title">${typeName} (${items.length})</div>
        `;

        items.forEach(item => {
            html += `
                <a href="${item.url || '#'}" class="search-dropdown-item" data-url="${item.url || '#'}">
                    <i class="bi ${item.icon || 'bi-search'}"></i>
                    <div class="flex-grow-1">
                        <div class="fw-semibold">${escapeHtml(item.title)}</div>
                        ${item.subtitle ? `<small class="text-muted">${escapeHtml(item.subtitle)}</small>` : ''}
                    </div>
                </a>
            `;
        });

        html += `</div>`;
    }

    html += `
            </div>
            <div class="search-dropdown-footer text-center">
                <a href="/Admin/Search?q=${encodeURIComponent(query)}" class="text-decoration-none">
                    عرض جميع النتائج (${results.length}) <i class="bi bi-arrow-right"></i>
                </a>
            </div>
        </div>
    `;

    $('.header-search').append(html);
    positionDropdown();
    bindDropdownEvents();
}

function positionDropdown() {
    const $searchContainer = $('.header-search');
    const $dropdown = $('#searchDropdown');

    if ($dropdown.length) {
        const offset = $searchContainer.offset();
        const width = $searchContainer.outerWidth();

        $dropdown.css({
            position: 'absolute',
            top: '100%',
            left: '0',
            marginTop: '8px',
            width: width + 'px',
            minWidth: '320px',
            zIndex: 1050
        });
    }
}

function bindDropdownEvents() {
    // زر إغلاق dropdown
    $('.close-dropdown').off('click').on('click', function (e) {
        e.preventDefault();
        e.stopPropagation();
        hideSearchDropdown();
    });

    // منع انتشار الحدث داخل dropdown
    $('#searchDropdown').off('click').on('click', function (e) {
        e.stopPropagation();
    });

    // التعامل مع النقر على عناصر النتائج
    $('.search-dropdown-item').off('click').on('click', function (e) {
        e.preventDefault();
        const url = $(this).data('url') || $(this).attr('href');
        if (url && url !== '#') {
            hideSearchDropdown();
            window.location.href = url;
        }
    });

    // إغلاق dropdown عند النقر خارج منطقة البحث
    $(document).off('click.searchDropdown').on('click.searchDropdown', function (e) {
        const $target = $(e.target);
        const $searchContainer = $('.header-search');

        // إذا لم يكن النقر داخل حقل البحث أو داخل dropdown
        if (!$target.closest('.header-search').length && !$target.closest('#searchDropdown').length) {
            hideSearchDropdown();
        }
    });

    // منع إغلاق dropdown عند النقر داخل حقل البحث
    $('#globalSearch').off('click.searchPrevent').on('click.searchPrevent', function (e) {
        e.stopPropagation();
    });
}

function hideSearchDropdown() {
    $('#searchDropdown').remove();
    $(document).off('click.searchDropdown');
}

function escapeHtml(str) {
    if (!str) return '';
    return String(str)
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;')
        .replace(/'/g, '&#39;');
}

// إضافة أنماط إضافية للـ dropdown
$(document).ready(function () {
    // إضافة أنماط إذا لم تكن موجودة
    if (!$('#searchDropdownStyles').length) {
        $('head').append(`
            <style id="searchDropdownStyles">
                .search-dropdown {
                    background: var(--gray-100, #fff);
                    border: 1px solid var(--gray-200, #e2e8f0);
                    border-radius: 12px;
                    box-shadow: 0 10px 25px -5px rgba(0,0,0,0.1), 0 8px 10px -6px rgba(0,0,0,0.02);
                    overflow: hidden;
                    max-height: 450px;
                    overflow-y: auto;
                }
                body.dark-mode .search-dropdown {
                    background: var(--gray-100, #1e293b);
                    border-color: var(--gray-200, #334155);
                }
                .search-dropdown-header {
                    padding: 12px 16px;
                    background: var(--gray-50, #f8fafc);
                    border-bottom: 1px solid var(--gray-200, #e2e8f0);
                    position: sticky;
                    top: 0;
                    z-index: 1;
                }
                body.dark-mode .search-dropdown-header {
                    background: var(--gray-200, #334155);
                }
                .search-dropdown-body {
                    max-height: 350px;
                    overflow-y: auto;
                }
                .search-group {
                    border-bottom: 1px solid var(--gray-200, #e2e8f0);
                }
                .search-group:last-child {
                    border-bottom: none;
                }
                .search-group-title {
                    padding: 8px 16px;
                    background: var(--gray-100, #f1f5f9);
                    font-size: 11px;
                    font-weight: 600;
                    text-transform: uppercase;
                    letter-spacing: 0.5px;
                    color: var(--gray-500, #64748b);
                }
                body.dark-mode .search-group-title {
                    background: var(--gray-200, #334155);
                }
                .search-dropdown-item {
                    display: flex;
                    align-items: center;
                    gap: 12px;
                    padding: 10px 16px;
                    text-decoration: none;
                    color: var(--gray-800, #1e293b);
                    transition: all 0.15s ease;
                    cursor: pointer;
                }
                .search-dropdown-item:hover {
                    background: var(--gray-200, #e2e8f0);
                }
                body.dark-mode .search-dropdown-item {
                    color: var(--gray-200, #e2e8f0);
                }
                body.dark-mode .search-dropdown-item:hover {
                    background: var(--gray-300, #475569);
                }
                .search-dropdown-item i {
                    font-size: 18px;
                    color: var(--gray-400, #94a3b8);
                    min-width: 24px;
                }
                .search-dropdown-footer {
                    padding: 12px 16px;
                    border-top: 1px solid var(--gray-200, #e2e8f0);
                    background: var(--gray-50, #f8fafc);
                    position: sticky;
                    bottom: 0;
                }
                body.dark-mode .search-dropdown-footer {
                    background: var(--gray-200, #334155);
                }
                .search-dropdown-footer a {
                    font-size: 13px;
                    font-weight: 500;
                }
                .close-dropdown {
                    opacity: 0.7;
                    transition: opacity 0.15s;
                }
                .close-dropdown:hover {
                    opacity: 1;
                }
            </style>
        `);
    }
});