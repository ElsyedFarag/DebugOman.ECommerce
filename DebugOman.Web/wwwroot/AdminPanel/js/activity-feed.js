class ActivityFeed {
    constructor(options = {}) {
        this.containerId = options.containerId || 'activity-feed-container';
        this.refreshInterval = options.refreshInterval || 10000; // 10 seconds
        this.lastLogId = 0;
        this.intervalId = null;
        this.isLoading = false;
        this.apiBase = options.apiBase || '/api/admin/ActivityFeed';

        this.init();
    }

    init() {
        this.loadInitialData();
        this.startAutoRefresh();
        this.setupEventListeners();
    }

    async loadInitialData() {
        try {
            const response = await fetch(`${this.apiBase}/recent?count=30`);
            const activities = await response.json();

            if (activities && activities.length > 0) {
                this.lastLogId = Math.max(...activities.map(a => a.id));
                this.renderActivities(activities);
                this.updateStats();
            }
        } catch (error) {
            console.error('Error loading activities:', error);
        }
    }

    async checkForNewActivities() {
        if (this.isLoading) return;

        this.isLoading = true;

        try {
            const response = await fetch(`${this.apiBase}/newer?lastLogId=${this.lastLogId}&count=20`);
            const newActivities = await response.json();

            if (newActivities && newActivities.length > 0) {
                // تحديث آخر ID
                this.lastLogId = Math.max(...newActivities.map(a => a.id), this.lastLogId);

                // إضافة الأنشطة الجديدة
                this.prependActivities(newActivities);

                // عرض إشعار
                this.showNotification(newActivities.length);

                // تحديث الإحصائيات
                this.updateStats();
            }
        } catch (error) {
            console.error('Error checking new activities:', error);
        } finally {
            this.isLoading = false;
        }
    }

    renderActivities(activities) {
        const container = document.getElementById(this.containerId);
        if (!container) return;

        const html = activities.map(activity => this.createActivityHtml(activity)).join('');
        container.innerHTML = html;
    }

    prependActivities(activities) {
        const container = document.getElementById(this.containerId);
        if (!container) return;

        // إضافة الأنشطة الجديدة في البداية
        const newActivitiesHtml = activities
            .reverse()
            .map(activity => this.createActivityHtml(activity, true))
            .join('');

        container.insertAdjacentHTML('afterbegin', newActivitiesHtml);

        // إزالة الإضافة الجديدة بعد 3 ثواني
        setTimeout(() => {
            document.querySelectorAll('.activity-item.new').forEach(el => {
                el.classList.remove('new');
            });
        }, 3000);

        // إزالة الأنشطة القديمة إذا تجاوز العدد
        const items = container.querySelectorAll('.activity-item');
        if (items.length > 50) {
            for (let i = 50; i < items.length; i++) {
                items[i].remove();
            }
        }
    }

    createActivityHtml(activity, isNew = false) {
        const newClass = isNew ? 'new' : '';
        const successClass = activity.isSuccess ? '' : 'failed';

        return `
            <div class="activity-item ${newClass} ${successClass}" data-id="${activity.id}">
                <div class="activity-icon ${activity.actionColor || this.getActionColor(activity.action)}">
                    <i class="bi ${activity.actionIcon || this.getActionIcon(activity.action)}"></i>
                </div>
                <div class="activity-content">
                    <div class="activity-header">
                        <span class="activity-user">${this.escapeHtml(activity.userName || 'System')}</span>
                        <span class="activity-action ${this.getActionColor(activity.action)}">${activity.action}</span>
                        <span class="activity-time">${activity.timeAgo || 'just now'}</span>
                    </div>
                    <div class="activity-description">
                        ${activity.entity ? `<span class="activity-entity">${activity.entity}</span>` : ''}
                        ${activity.entityId ? `<span class="activity-entity-id">(#${activity.entityId})</span>` : ''}
                        ${activity.description ? `<span class="activity-desc">- ${this.escapeHtml(activity.description)}</span>` : ''}
                    </div>
                    ${!activity.isSuccess && activity.errorMessage ? `
                        <div class="activity-error">
                            <i class="bi bi-exclamation-triangle"></i> ${this.escapeHtml(activity.errorMessage)}
                        </div>
                    ` : ''}
                    <div class="activity-meta">
                        <small><i class="bi bi-geo-alt"></i> ${activity.ipAddress || 'Unknown'}</small>
                    </div>
                </div>
            </div>
        `;
    }

    async updateStats() {
        try {
            const response = await fetch(`${this.apiBase}/stats`);
            const stats = await response.json();

            // تحديث الإحصائيات في الواجهة
            const todayElement = document.getElementById('stat-today');
            const hourElement = document.getElementById('stat-hour');
            const userElement = document.getElementById('stat-user');
            const entityElement = document.getElementById('stat-entity');

            if (todayElement) todayElement.textContent = stats.totalActivitiesToday || 0;
            if (hourElement) hourElement.textContent = stats.activitiesLastHour || 0;
            if (userElement) userElement.textContent = stats.mostActiveUser || 'None';
            if (entityElement) entityElement.textContent = stats.mostActiveEntity || 'None';
        } catch (error) {
            console.error('Error updating stats:', error);
        }
    }

    showNotification(count) {
        // تغيير عنوان الصفحة مؤقتاً
        const originalTitle = document.title;
        document.title = `(${count}) New activity! ${originalTitle}`;
        setTimeout(() => {
            document.title = originalTitle;
        }, 3000);

        // عرض Toast إذا كان موجوداً
        if (typeof toastr !== 'undefined') {
            toastr.info(`${count} new ${count === 1 ? 'activity' : 'activities'}`, 'Live Update');
        }
    }

    startAutoRefresh() {
        if (this.intervalId) clearInterval(this.intervalId);
        this.intervalId = setInterval(() => {
            this.checkForNewActivities();
        }, this.refreshInterval);
    }

    stopAutoRefresh() {
        if (this.intervalId) {
            clearInterval(this.intervalId);
            this.intervalId = null;
        }
    }

    manualRefresh() {
        const refreshBtn = document.querySelector('.refresh-btn');
        if (refreshBtn) {
            refreshBtn.classList.add('spinning');
            setTimeout(() => refreshBtn.classList.remove('spinning'), 500);
        }
        this.loadInitialData();
    }

    setupEventListeners() {
        const refreshBtn = document.querySelector('.refresh-btn');
        if (refreshBtn) {
            refreshBtn.addEventListener('click', () => this.manualRefresh());
        }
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
            'Approve': 'success',
            'Pay': 'warning',
            'Export': 'purple'
        };
        return colors[action] || 'secondary';
    }

    escapeHtml(text) {
        if (!text) return '';
        const div = document.createElement('div');
        div.textContent = text;
        return div.innerHTML;
    }
}

// تشغيل Activity Feed عند تحميل الصفحة
document.addEventListener('DOMContentLoaded', function () {
    window.activityFeed = new ActivityFeed({
        containerId: 'activity-list',
        refreshInterval: 5000, // 5 seconds
        apiBase: '/api/admin/ActivityFeed'
    });
});