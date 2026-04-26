class LiveDashboard {
    constructor(options = {}) {
        this.refreshInterval = options.refreshInterval || 10000;
        this.apiBase = options.apiBase || '/api/admin/DashboardApi';
        this.intervalId = null;
        this.chart = null;
        this.lastLogId = 0;
        this.isRefreshing = false;
        this.activityIntervalId = null;

        this.init();
    }

    async init() {
        console.log('LiveDashboard initializing...');
        console.log('API Base URL:', this.apiBase);
        await this.loadAllData();
        this.startAutoRefresh();
        this.startActivityCheck();
        this.setupEventListeners();
        this.updateLastUpdateTime();
    }

    async loadAllData() {
        if (this.isRefreshing) return;
        this.isRefreshing = true;

        try {
            this.addUpdatingEffect();

            const url = `${this.apiBase}/all-data`;
            console.log('Fetching data from:', url);

            const response = await fetch(url);

            if (!response.ok) {
                throw new Error(`HTTP error! status: ${response.status}`);
            }

            const data = await response.json();

            this.updateStats(data.stats);
            this.updateMonthlySalesChart(data.monthlySales);
            this.updateTopProducts(data.topProducts);
            this.updateRecentOrders(data.recentOrders);
            this.updateRecentCustomers(data.recentCustomers);
            this.updateInventoryAlerts(data.inventoryAlerts);
            this.updateActivityStats(data.activityStats);

            // تحديث الـ Activity Feed
            if (data.recentActivities && data.recentActivities.length > 0) {
                this.renderActivities(data.recentActivities);
                // تحديث lastLogId بأكبر ID
                const maxId = Math.max(...data.recentActivities.map(a => a.id));
                if (maxId > this.lastLogId) {
                    this.lastLogId = maxId;
                    console.log('Last Log ID updated to:', this.lastLogId);
                }
            } else {
                // إذا لم تكن هناك أنشطة في البيانات، جلبها مباشرة
                await this.refreshActivityFeed();
            }

            this.updateLastUpdateTime();
        } catch (error) {
            console.error('Error loading dashboard data:', error);
        } finally {
            this.isRefreshing = false;
            setTimeout(() => this.removeUpdatingEffect(), 500);
        }
    }

    async refreshActivityFeed() {
        try {
            const response = await fetch(`${this.apiBase}/activity-feed?count=30`);
            if (!response.ok) return;
            const activities = await response.json();

            if (activities && activities.length > 0) {
                this.renderActivities(activities);
                const maxId = Math.max(...activities.map(a => a.id));
                if (maxId > this.lastLogId) {
                    this.lastLogId = maxId;
                    console.log('Activity feed lastLogId set to:', this.lastLogId);
                }
            }
        } catch (error) {
            console.error('Error refreshing activity feed:', error);
        }
    }

    renderActivities(activities) {
        const container = document.getElementById('activity-list');
        if (!container) {
            console.warn('Activity list container not found');
            return;
        }

        if (!activities || activities.length === 0) {
            container.innerHTML = '<div class="text-center text-muted py-5"><i class="bi bi-inbox" style="font-size: 3rem;"></i><p class="mt-2">No activities yet</p></div>';
            return;
        }

        const html = activities.map(activity => this.createActivityHtml(activity, false)).join('');
        container.innerHTML = html;
        console.log('Activities rendered:', activities.length);
    }

    async checkNewActivities() {
        if (this.lastLogId === 0) {
            console.log('Waiting for initial lastLogId...');
            // حاول جلب الأنشطة مرة أخرى
            await this.refreshActivityFeed();
            return;
        }

        try {
            const url = `${this.apiBase}/new-activities?lastLogId=${this.lastLogId}&count=20`;
            console.log(`[${new Date().toLocaleTimeString()}] Checking new activities with lastLogId:`, this.lastLogId);

            const response = await fetch(url);

            if (!response.ok) {
                console.error('API response not OK:', response.status);
                return;
            }

            const newActivities = await response.json();
            console.log(`Found ${newActivities.length} new activities`);

            if (newActivities && newActivities.length > 0) {
                // تحديث lastLogId
                const maxId = Math.max(...newActivities.map(a => a.id));
                if (maxId > this.lastLogId) {
                    this.lastLogId = maxId;
                    console.log('LastLogId updated to:', this.lastLogId);
                }

                // إضافة الأنشطة الجديدة
                this.prependActivities(newActivities);

                // تحديث الإحصائيات
                await this.refreshActivityStats();
            }
        } catch (error) {
            console.error('Error checking new activities:', error);
        }
    }

    prependActivities(activities) {
        const container = document.getElementById('activity-list');
        if (!container) {
            console.warn('Activity list container not found');
            return;
        }

        if (!activities || activities.length === 0) return;

        console.log('Prepending', activities.length, 'new activities');

        // عرض أول نشاط في الـ console للتأكد
        console.log('First new activity:', activities[0]);

        // إنشاء HTML للأنشطة الجديدة (عكس الترتيب ليظهر الأحدث أولاً)
        const newActivitiesHtml = activities.map(activity => this.createActivityHtml(activity, true)).join('');

        // إضافة في البداية
        container.insertAdjacentHTML('afterbegin', newActivitiesHtml);

        // إزالة تأثير "new" بعد 3 ثواني
        setTimeout(() => {
            document.querySelectorAll('.activity-item.new').forEach(el => {
                el.classList.remove('new');
            });
        }, 3000);

        // الاحتفاظ فقط بآخر 50 نشاط
        const items = container.querySelectorAll('.activity-item');
        if (items.length > 50) {
            for (let i = 50; i < items.length; i++) {
                if (items[i]) items[i].remove();
            }
        }
    }

    createActivityHtml(activity, isNew = false) {
        const newClass = isNew ? 'new' : '';
        const failedClass = !activity.isSuccess ? 'failed' : '';
        const colorClass = activity.actionColor || this.getActionColor(activity.action);
        const iconClass = activity.actionIcon || this.getActionIcon(activity.action);

        return `
            <div class="activity-item ${newClass} ${failedClass}" data-id="${activity.id}">
                <div class="activity-icon ${colorClass}">
                    <i class="bi ${iconClass}"></i>
                </div>
                <div class="activity-content">
                    <div class="activity-header">
                        <span class="activity-user">${this.escapeHtml(activity.userName || 'System')}</span>
                        <span class="activity-action ${colorClass}">${this.escapeHtml(activity.action)}</span>
                        <span class="activity-time">${activity.timeAgo || 'just now'}</span>
                    </div>
                    <div class="activity-description">
                        ${activity.entity ? `<span class="activity-entity">${this.escapeHtml(activity.entity)}</span>` : ''}
                        ${activity.entityId ? `<span class="activity-entity-id">(#${this.escapeHtml(activity.entityId)})</span>` : ''}
                        ${activity.description ? `<span class="activity-desc">- ${this.escapeHtml(activity.description)}</span>` : ''}
                    </div>
                    ${!activity.isSuccess && activity.errorMessage ? `
                        <div class="activity-error">
                            <i class="bi bi-exclamation-triangle"></i> ${this.escapeHtml(activity.errorMessage)}
                        </div>
                    ` : ''}
                    <div class="activity-meta">
                        <small><i class="bi bi-geo-alt"></i> ${this.escapeHtml(activity.ipAddress || 'Unknown')}</small>
                    </div>
                </div>
            </div>
        `;
    }

    getActionIcon(action) {
        const icons = {
            'Create': 'bi-plus-circle',
            'Update': 'bi-pencil-square',
            'Delete': 'bi-trash',
            'Login': 'bi-box-arrow-in-right',
            'Logout': 'bi-box-arrow-right',
            'Approve': 'bi-check2-circle',
            'Pay': 'bi-cash',
            'Export': 'bi-download',
            'Import': 'bi-upload',
            'View': 'bi-eye',
            'Generate': 'bi-file-text'
        };
        return icons[action] || 'bi-activity';
    }

    getActionColor(action) {
        const colors = {
            'Create': 'success',
            'Update': 'primary',
            'Delete': 'danger',
            'Login': 'info',
            'Logout': 'secondary',
            'Approve': 'success',
            'Pay': 'warning',
            'Export': 'purple',
            'Import': 'info',
            'View': 'secondary',
            'Generate': 'primary'
        };
        return colors[action] || 'secondary';
    }

    async refreshActivityStats() {
        try {
            const response = await fetch(`${this.apiBase}/activity-stats`);
            if (!response.ok) return;
            const stats = await response.json();
            this.updateActivityStats(stats);
        } catch (error) {
            console.error('Error refreshing activity stats:', error);
        }
    }

    updateStats(stats) {
        if (!stats) return;

        if (stats.products) {
            this.updateElement('stat-total-products', stats.products.total?.toLocaleString() || '0');
            this.updateElement('stat-active-products', stats.products.active || 0);
            this.updateElement('stat-outofstock-products', stats.products.outOfStock || 0);
            const activeBar = document.querySelector('#products-card .progress-bar');
            if (activeBar) activeBar.style.width = `${stats.products.activePercentage || 0}%`;
        }

        if (stats.orders) {
            this.updateElement('stat-total-orders', stats.orders.total?.toLocaleString() || '0');
            this.updateElement('stat-completed-orders', stats.orders.completed || 0);
            this.updateElement('stat-pending-orders', stats.orders.pending || 0);
            const ordersBar = document.querySelector('#orders-card .progress-bar');
            if (ordersBar) ordersBar.style.width = `${stats.orders.completionRate || 0}%`;
        }

        if (stats.revenue) {
            this.updateElement('stat-total-revenue', `$${(stats.revenue.total || 0).toLocaleString(undefined, { minimumFractionDigits: 2 })}`);
            this.updateElement('stat-today-revenue', `$${(stats.revenue.today || 0).toLocaleString(undefined, { minimumFractionDigits: 2 })}`);
            this.updateElement('stat-month-revenue', `$${(stats.revenue.thisMonth || 0).toLocaleString(undefined, { minimumFractionDigits: 2 })}`);

            const growthElement = document.querySelector('#revenue-card .stat-change:first-child');
            if (growthElement) {
                const growth = stats.revenue.growthPercentage || 0;
                growthElement.className = `stat-change ${growth >= 0 ? 'positive' : 'negative'}`;
                growthElement.innerHTML = `<i class="bi bi-arrow-${growth >= 0 ? 'up' : 'down'}"></i> ${Math.abs(growth).toFixed(1)}% from last month`;
            }
        }

        if (stats.customers) {
            this.updateElement('stat-total-customers', stats.customers.total?.toLocaleString() || '0');
            this.updateElement('stat-active-customers', stats.customers.active || 0);
            this.updateElement('stat-new-customers', stats.customers.newThisMonth || 0);
        }
    }

    updateMonthlySalesChart(data) {
        const canvas = document.getElementById('salesChart');
        if (!canvas || !data || data.length === 0) return;

        const ctx = canvas.getContext('2d');

        if (this.chart) {
            this.chart.data.labels = data.map(m => m.monthName + ' ' + m.year);
            this.chart.data.datasets[0].data = data.map(m => m.totalSales || 0);
            this.chart.data.datasets[1].data = data.map(m => m.orderCount || 0);
            this.chart.update();
        } else {
            this.chart = new Chart(ctx, {
                type: 'line',
                data: {
                    labels: data.map(m => m.monthName + ' ' + m.year),
                    datasets: [
                        {
                            label: 'Revenue ($)',
                            data: data.map(m => m.totalSales || 0),
                            borderColor: '#0d6efd',
                            backgroundColor: 'rgba(13, 110, 253, 0.1)',
                            fill: true,
                            tension: 0.4,
                            yAxisID: 'y'
                        },
                        {
                            label: 'Order Count',
                            data: data.map(m => m.orderCount || 0),
                            borderColor: '#198754',
                            backgroundColor: 'rgba(25, 135, 84, 0.1)',
                            fill: true,
                            tension: 0.4,
                            yAxisID: 'y1'
                        }
                    ]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: true,
                    interaction: { mode: 'index', intersect: false },
                    plugins: {
                        tooltip: {
                            mode: 'index',
                            intersect: false,
                            callbacks: {
                                label: function (context) {
                                    let label = context.dataset.label || '';
                                    let value = context.raw;
                                    if (context.dataset.label.includes('Revenue')) {
                                        return label + ': $' + value.toLocaleString(undefined, { minimumFractionDigits: 2 });
                                    }
                                    return label + ': ' + value.toLocaleString();
                                }
                            }
                        },
                        legend: { position: 'top' }
                    },
                    scales: {
                        y: {
                            title: { display: true, text: 'Revenue ($)' },
                            ticks: { callback: (value) => '$' + value.toLocaleString() }
                        },
                        y1: {
                            position: 'right',
                            title: { display: true, text: 'Order Count' },
                            grid: { drawOnChartArea: false }
                        }
                    }
                }
            });
        }
    }

    updateTopProducts(products) {
        const container = document.getElementById('top-products-container');
        if (!container) return;

        if (!products || products.length === 0) {
            container.innerHTML = '<div class="text-center text-muted py-4"><i class="bi bi-inbox"></i> No sales data available</div>';
            return;
        }

        const maxQuantity = Math.max(...products.map(p => p.totalQuantitySold || 0));

        container.innerHTML = products.map(product => {
            const percentage = maxQuantity > 0 ? ((product.totalQuantitySold || 0) * 100 / maxQuantity) : 0;
            return `
                <div class="product-item">
                    <div class="product-info">
                        <span class="product-name">${this.escapeHtml(product.productName)}</span>
                        <span><strong>${product.totalQuantitySold || 0}</strong> units</span>
                    </div>
                    <div class="progress">
                        <div class="progress-bar" style="width: ${percentage}%"></div>
                    </div>
                    <div class="product-stats">
                        Revenue: $${(product.totalRevenue || 0).toLocaleString(undefined, { minimumFractionDigits: 2 })}
                    </div>
                </div>
            `;
        }).join('');
    }

    updateRecentOrders(orders) {
        const tbody = document.querySelector('#recent-orders-table tbody');
        if (!tbody) return;

        if (!orders || orders.length === 0) {
            tbody.innerHTML = '<tr><td colspan="5" class="text-center py-4">No orders found</td></tr>';
            return;
        }

        tbody.innerHTML = orders.map(order => {
            let badgeClass = 'info';
            if (order.status === 'Completed') badgeClass = 'success';
            else if (order.status === 'Pending') badgeClass = 'warning';
            else if (order.status === 'Cancelled') badgeClass = 'danger';

            return `
                <tr>
                    <td>${this.escapeHtml(order.orderNumber)}</td>
                    <td>${this.escapeHtml(order.customerName)}</td>
                    <td>$${(order.totalAmount || 0).toLocaleString(undefined, { minimumFractionDigits: 2 })}</td>
                    <td><span class="badge badge-${badgeClass}">${order.status}</span></td>
                    <td>${order.formattedDate || order.orderDate || ''}</td>
                </tr>
            `;
        }).join('');
    }

    updateRecentCustomers(customers) {
        const tbody = document.querySelector('#recent-customers-table tbody');
        if (!tbody) return;

        if (!customers || customers.length === 0) {
            tbody.innerHTML = '<tr><td colspan="5" class="text-center py-4">No customers found</td></tr>';
            return;
        }

        tbody.innerHTML = customers.map(customer => `
            <tr>
                <td>${this.escapeHtml(customer.name)}</td>
                <td>
                    ${customer.email ? `<div><small>${this.escapeHtml(customer.email)}</small></div>` : ''}
                    ${customer.phoneNumber ? `<div><small>${this.escapeHtml(customer.phoneNumber)}</small></div>` : ''}
                </td>
                <td>${customer.totalOrders || 0}</td>
                <td>$${(customer.totalSpent || 0).toLocaleString(undefined, { minimumFractionDigits: 2 })}</td>
                <td>${customer.joinDate?.split('T')[0] || ''}</td>
            </tr>
        `).join('');
    }

    updateInventoryAlerts(alerts) {
        const container = document.getElementById('inventory-alerts-container');
        const card = document.getElementById('inventory-alerts-card');

        if (!container) return;

        if ((!alerts || !alerts.outOfStockProducts || alerts.outOfStockProducts.length === 0) &&
            (!alerts || !alerts.lowStockProducts || alerts.lowStockProducts.length === 0)) {
            if (card) card.style.display = 'none';
            return;
        }

        if (card) card.style.display = 'block';

        let html = '<div class="two-columns" style="margin-bottom: 0;">';

        if (alerts.outOfStockProducts && alerts.outOfStockProducts.length > 0) {
            html += `
                <div>
                    <h6 class="text-danger">Out of Stock (${alerts.outOfStockCount || 0})</h6>
                    ${alerts.outOfStockProducts.map(p => `
                        <div class="alert-item danger">
                            <span>${this.escapeHtml(p.productName)}</span>
                            <span class="badge badge-danger">Stock: 0</span>
                        </div>
                    `).join('')}
                </div>
            `;
        }

        if (alerts.lowStockProducts && alerts.lowStockProducts.length > 0) {
            html += `
                <div>
                    <h6 class="text-warning">Low Stock (${alerts.lowStockCount || 0})</h6>
                    ${alerts.lowStockProducts.map(p => `
                        <div class="alert-item warning">
                            <span>${this.escapeHtml(p.productName)}</span>
                            <span>Stock: ${p.currentStock || 0} / Min: ${p.minimumThreshold || 0}</span>
                        </div>
                    `).join('')}
                </div>
            `;
        }

        html += '</div>';
        container.innerHTML = html;
    }

    updateActivityStats(stats) {
        if (!stats) return;
        this.updateElement('stat-today', stats.totalActivitiesToday || 0);
        this.updateElement('stat-hour', stats.activitiesLastHour || 0);
        this.updateElement('stat-user', stats.mostActiveUser || 'None');
        this.updateElement('stat-entity', stats.mostActiveEntity || 'None');
    }

    updateElement(id, value) {
        const element = document.getElementById(id);
        if (element) element.textContent = value;
    }

    addUpdatingEffect() {
        document.querySelectorAll('.stat-card').forEach(card => {
            card.classList.add('updating');
        });
    }

    removeUpdatingEffect() {
        document.querySelectorAll('.stat-card').forEach(card => {
            card.classList.remove('updating');
        });
    }

    updateLastUpdateTime() {
        const timeElement = document.getElementById('last-update-time');
        if (timeElement) {
            timeElement.textContent = `Last updated: ${new Date().toLocaleTimeString()}`;
        }
    }

    escapeHtml(text) {
        if (!text) return '';
        const div = document.createElement('div');
        div.textContent = text;
        return div.innerHTML;
    }


    startAutoRefresh() {
        if (this.intervalId) clearInterval(this.intervalId);
        this.intervalId = setInterval(() => {
            this.loadAllData();
        }, this.refreshInterval);
    }

    startActivityCheck() {
        if (this.activityIntervalId) clearInterval(this.activityIntervalId);
        // التحقق كل 3 ثواني بدلاً من 5
        this.activityIntervalId = setInterval(() => {
            this.checkNewActivities();
        }, 3000);
    }

    stopAutoRefresh() {
        if (this.intervalId) {
            clearInterval(this.intervalId);
            this.intervalId = null;
        }
        if (this.activityIntervalId) {
            clearInterval(this.activityIntervalId);
            this.activityIntervalId = null;
        }
    }

    manualRefresh() {
        const refreshBtn = document.querySelector('.refresh-all-btn');
        if (refreshBtn) {
            refreshBtn.classList.add('spinning');
            setTimeout(() => refreshBtn.classList.remove('spinning'), 500);
        }
        this.loadAllData();
        this.checkNewActivities();
    }

    setupEventListeners() {
        const refreshBtn = document.querySelector('.refresh-all-btn');
        if (refreshBtn) {
            refreshBtn.addEventListener('click', () => this.manualRefresh());
        }
    }
}

// بدء التشغيل
if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', function () {
        window.liveDashboard = new LiveDashboard({
            refreshInterval: 10000
        });
    });
} else {
    window.liveDashboard = new LiveDashboard({
        refreshInterval: 10000
    });
}