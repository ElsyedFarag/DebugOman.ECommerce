// البحث العام - تأخير التنفيذ (Debounce)
let searchTimeout;
let isLoading = false;

$(document).ready(function () {
    console.log('Search initialized');

    if ($('#globalSearch').length) {
        $('#globalSearch').on('input', function () {
            clearTimeout(searchTimeout);
            const query = $(this).val();

            if (query.length >= 2) {
                searchTimeout = setTimeout(() => {
                    performQuickSearch(query);
                }, 500);
            } else if (query.length === 0) {
                hideSearchDropdown();
            }
        });

        $('#globalSearch').on('keypress', function (e) {
            if (e.which === 13) {
                const query = $(this).val();
                if (query.length >= 2) {
                    window.location.href = `/Admin/Search?q=${encodeURIComponent(query)}`;
                }
            }
        });
    }
});

// اختصار Ctrl+K
$(document).on('keydown', function (e) {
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
        success: function (response) {
            if (response.success) {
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
        <div class="search-dropdown">
            <div class="search-dropdown-body text-center py-4">
                <div class="spinner-border text-primary" role="status">
                    <span class="visually-hidden">جاري البحث...</span>
                </div>
                <p class="mt-2 text-muted">جاري البحث...</p>
            </div>
        </div>
    `;

    $('.header-search').append(html);
}

function showNoResultsDropdown(query) {
    hideSearchDropdown();

    let html = `
        <div class="search-dropdown">
            <div class="search-dropdown-header">
                <strong>🔍 لا توجد نتائج</strong>
                <button class="close-dropdown">&times;</button>
            </div>
            <div class="search-dropdown-body text-center py-4">
                <i class="bi bi-inbox fs-1 text-muted"></i>
                <p class="mt-2 text-muted">لم نجد أي نتائج لـ "<strong>${escapeHtml(query)}</strong>"</p>
                <small class="text-muted">
                    جرب كلمات أخرى أو 
                    <a href="/Admin/Search?q=${encodeURIComponent(query)}">ابحث في كل الأقسام</a>
                </small>
            </div>
        </div>
    `;

    $('.header-search').append(html);
    bindDropdownEvents();
}

function showSearchDropdown(results, query) {
    hideSearchDropdown();

    const grouped = {};
    results.forEach(item => {
        if (!grouped[item.type]) grouped[item.type] = [];
        grouped[item.type].push(item);
    });

    let html = `
        <div class="search-dropdown">
            <div class="search-dropdown-header">
                <strong>نتائج البحث عن: "${escapeHtml(query)}"</strong>
                <button class="close-dropdown">&times;</button>
            </div>
            <div class="search-dropdown-body">
    `;

    const typeNames = {
        'product': '📦 المنتجات',
        'order': '🛒 الطلبات',
        'invoice': '📄 الفواتير',
        'customer': '👤 العملاء',
        'employee': '👥 الموظفين',
        'quotation': '📋 عروض الأسعار',
        'purchaseorder': '📦 أوامر الشراء',
        'supplier': '🏢 الموردين'
    };

    for (const [type, items] of Object.entries(grouped)) {
        const typeName = typeNames[type] || type;

        html += `<div class="search-group">
                    <div class="search-group-title">${typeName}</div>`;

        items.forEach(item => {
            html += `<a href="${item.url}" class="search-dropdown-item">
                        <i class="bi ${item.icon || 'bi-search'}"></i>
                        <div>
                            <div class="fw-semibold">${escapeHtml(item.title)}</div>
                            <small class="text-muted">${escapeHtml(item.subtitle || '')}</small>
                        </div>
                    </a>`;
        });

        html += `</div>`;
    }

    html += `<div class="search-dropdown-footer">
                <a href="/Admin/Search?q=${encodeURIComponent(query)}">
                    عرض جميع النتائج (${results.length}) →
                </a>
            </div>
        </div>
    `;

    $('.header-search').append(html);
    bindDropdownEvents();
}

function bindDropdownEvents() {
    $('.close-dropdown').on('click', hideSearchDropdown);

    $(document).on('click.searchDropdown', function (e) {
        if (!$(e.target).closest('.header-search').length) {
            hideSearchDropdown();
        }
    });
}

function hideSearchDropdown() {
    $('.search-dropdown').remove();
    $(document).off('click.searchDropdown');
}

function escapeHtml(str) {
    if (!str) return '';
    return str
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;')
        .replace(/'/g, '&#39;');
}