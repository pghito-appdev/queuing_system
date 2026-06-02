$(document).ready(function () {
    let currentPage = 1;
    let currentPageSize = parseInt($('#pageSize').val(), 10) || 50;
    let currentTotal = 0;

    // ========================================
    // TAB NAVIGATION
    // ========================================
    function switchTab(tabId) {
        // Remove active class from all tabs and panels
        $('.nav-tab').removeClass('active');
        $('.panel').removeClass('active');

        // Add active class to clicked tab and corresponding panel
        $('#' + tabId).addClass('active');
        $('#section' + tabId.replace('nav', '')).addClass('active');
    }

    $('#navSetup').on('click', function () {
        switchTab('navSetup');
    });

    $('#navTerminal').on('click', function () {
        switchTab('navTerminal');
    });

    $('#navUsers').on('click', function () {
        switchTab('navUsers');
    });

    $('#navReports').on('click', function () {
        switchTab('navReports');
    });

    $('#navQueueList').on('click', function () {
        switchTab('navQueueList');
        loadTerminalsForFilter();
        loadQueueData();
    });

    // ========================================
    // QUEUE LIST FUNCTIONALITY
    // ========================================

    // Load terminals for filter dropdown
    function loadTerminalsForFilter() {
        $.ajax({
            url: '/Admin/GetTerminals',
            type: 'GET',
            success: function (terminals) {
                const $select = $('#filterTerminal');
                $select.find('option:not(:first)').remove();
                terminals.forEach(function (terminal) {
                    $select.append(`<option value="${terminal.id}">${terminal.name}</option>`);
                });
            },
            error: function () {
                console.error('Failed to load terminals');
            }
        });
    }

    // Load queue data with filters
    function loadQueueData() {
        const startDate = $('#filterStart').val();
        const endDate = $('#filterEnd').val();
        const terminalId = $('#filterTerminal').val();

        const params = {
            page: currentPage,
            pageSize: currentPageSize,
            startDate: startDate || null,
            endDate: endDate || null,
            terminalId: terminalId > 0 ? terminalId : null
        };

        $.ajax({
            url: '/Admin/GetQueueList',
            type: 'GET',
            data: params,
            success: function (response) {
                if (response && response.items) {
                    renderQueueTable(response.items);
                    updatePagination(response.total, response.page, response.pageSize);
                    currentTotal = response.total;
                }
            },
            error: function (xhr) {
                console.error('Failed to load queue data', xhr);
                $('#queueTable tbody').html('<tr><td colspan="7" style="text-align:center; color: var(--pgh-white);">Failed to load queue data</td></tr>');
            }
        });
    }

    // Render queue table
    function renderQueueTable(items) {
        const $tbody = $('#queueTable tbody');
        $tbody.empty();

        if (!items || items.length === 0) {
            $tbody.html('<tr><td colspan="7" style="text-align:center; color: var(--pgh-white);">No queue records found</td></tr>');
            return;
        }

        items.forEach(function (item) {
            const statusClass = getStatusClass(item.status);
            const statusIcon = getStatusIcon(item.status);

            const row = `
                <tr>
                    <td><strong>${item.queueNumber || 'N/A'}</strong></td>
                    <td>
                        <span class="status-badge ${statusClass}">
                            ${statusIcon} ${item.status || 'Unknown'}
                        </span>
                    </td>
                    <td>${item.terminalName || 'N/A'}</td>
                    <td>${formatTime(item.startTime)}</td>
                    <td>${formatTime(item.endTime)}</td>
                    <td>${formatDate(item.date)}</td>
                    <td>${formatDateTime(item.createdAt)}</td>
                </tr>
            `;
            $tbody.append(row);
        });
    }

    // Helper functions for status display
    function getStatusClass(status) {
        const statusMap = {
            'PENDING': 'status-pending',
            'SERVING': 'status-serving',
            'COMPLETED': 'status-completed',
            'SKIPPED': 'status-skipped',
            'CANCELLED': 'status-cancelled'
        };
        return statusMap[status] || 'status-unknown';
    }

    function getStatusIcon(status) {
        const iconMap = {
            'WAITING': '⏳',
            'IN_PROGRESS': '🔵',
            'DONE': '✅',
            'SKIPPED': '⏭️',
            'NO_SHOW': '❌'
        };
        return iconMap[status] || '❓';
    }

    // Format helpers
    function formatTime(timeString) {
        if (!timeString) return 'N/A';
        try {
            const date = new Date(timeString);
            return date.toLocaleTimeString('en-US', { hour: '2-digit', minute: '2-digit', second: '2-digit' });
        } catch {
            return timeString;
        }
    }

    function formatDate(dateString) {
        if (!dateString) return 'N/A';
        try {
            const date = new Date(dateString);
            return date.toLocaleDateString('en-US', { year: 'numeric', month: 'short', day: 'numeric' });
        } catch {
            return dateString;
        }
    }

    function formatDateTime(dateTimeString) {
        if (!dateTimeString) return 'N/A';
        try {
            const date = new Date(dateTimeString);
            return date.toLocaleString('en-US', {
                year: 'numeric',
                month: 'short',
                day: 'numeric',
                hour: '2-digit',
                minute: '2-digit'
            });
        } catch {
            return dateTimeString;
        }
    }

    // Update pagination info
    function updatePagination(total, page, pageSize) {
        currentPage = page;
        currentPageSize = pageSize;
        currentTotal = total;

        const start = total > 0 ? ((page - 1) * pageSize) + 1 : 0;
        const end = Math.min(page * pageSize, total);

        $('#pagerInfo').text(`Showing ${start} to ${end} of ${total} records`);
        $('#currentPage').val(page);

        // Disable/enable buttons
        $('#prevPage').prop('disabled', page <= 1);
        $('#nextPage').prop('disabled', end >= total);
    }

    // ========================================
    // EVENT HANDLERS
    // ========================================

    // Refresh button
    $('#refreshQueue').on('click', function () {
        currentPage = 1;
        loadQueueData();
    });

    // Page size change
    $('#pageSize').on('change', function () {
        currentPageSize = parseInt($(this).val(), 10);
        currentPage = 1;
        loadQueueData();
    });

    // Filter changes
    $('#filterStart, #filterEnd, #filterTerminal').on('change', function () {
        currentPage = 1;
        loadQueueData();
    });

    // Pagination buttons
    $('#prevPage').on('click', function () {
        if (currentPage > 1) {
            currentPage--;
            loadQueueData();
        }
    });

    $('#nextPage').on('click', function () {
        const maxPage = Math.ceil(currentTotal / currentPageSize);
        if (currentPage < maxPage) {
            currentPage++;
            loadQueueData();
        }
    });

    $('#currentPage').on('change', function () {
        const page = parseInt($(this).val(), 10);
        const maxPage = Math.ceil(currentTotal / currentPageSize);
        if (page >= 1 && page <= maxPage) {
            currentPage = page;
            loadQueueData();
        } else {
            $(this).val(currentPage);
        }
    });

    // Update export button with filters
    function updateExportUrl() {
        const startDate = $('#filterStart').val();
        const endDate = $('#filterEnd').val();
        const terminalId = $('#filterTerminal').val();

        let url = '/Admin/ExportQueueReport?';
        const params = [];

        if (startDate) params.push(`startDate=${startDate}`);
        if (endDate) params.push(`endDate=${endDate}`);
        if (terminalId > 0) params.push(`terminalId=${terminalId}`);

        url += params.join('&');
        $('#exportBtn').attr('href', url);
    }

    $('#filterStart, #filterEnd, #filterTerminal').on('change', updateExportUrl);

    // ========================================
    // INITIALIZATION
    // ========================================

    // Set default dates (last 7 days)
    const today = new Date();
    const lastWeek = new Date(today);
    lastWeek.setDate(lastWeek.getDate() - 7);

    $('#filterStart').val(lastWeek.toISOString().split('T')[0]);
    $('#filterEnd').val(today.toISOString().split('T')[0]);

    // Initialize on page load
    loadTerminalsForFilter();
    updateExportUrl();
});
