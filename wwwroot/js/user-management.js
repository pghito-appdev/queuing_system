$(document).ready(function () {
    let usersTable;
    let isEditMode = false;
    let currentUserId = null;
    let deptEditMode = false;
    let deptEditId = null;

    // Initialize DataTable
    function initializeDataTable() {
        usersTable = $('#usersTable').DataTable({
            ajax: {
                url: '/UserManagement/GetAllUsersApi',
                dataSrc: ''
            },
            columns: [
                { data: 'id' },
                { data: 'username' },
                { data: 'fullName' },
                { data: 'terminalName' },
                {
                    data: 'userLevel',
                    render: function (data) {
                        return data === 1
                            ? '<span style="background:#5F0304;color:#F2B02E;padding:0.25rem 0.75rem;border-radius:1rem;font-weight:700;font-size:0.8rem;">👑 Admin</span>'
                            : '<span style="background:#374151;color:#fff;padding:0.25rem 0.75rem;border-radius:1rem;font-weight:700;font-size:0.8rem;">👤 Regular</span>';
                    }
                },
                {
                    data: null,
                    render: function (data, type, row) {
                        return `
                            <div style="display: flex; gap: 0.5rem; flex-wrap: wrap;">
                                <button class="btn btn-edit btn-edit-user" data-id="${row.id}">
                                    ✏️ Edit
                                </button>
                                <button class="btn btn-warning btn-reset-password" data-id="${row.id}" data-username="${row.username}">
                                    🔑 Reset Password
                                </button>
                                <button class="btn btn-delete btn-delete-user" data-id="${row.id}" data-username="${row.username}">
                                    🗑️ Delete
                                </button>
                            </div>
                        `;
                    }
                }
            ],
            pageLength: 10,
            order: [[0, 'asc']],
            language: {
                emptyTable: "No users found",
                info: "Showing _START_ to _END_ of _TOTAL_ users",
                infoEmpty: "Showing 0 to 0 of 0 users",
                infoFiltered: "(filtered from _MAX_ total users)",
                lengthMenu: "Show _MENU_ users",
                search: "Search users:",
                paginate: {
                    first: "First",
                    last: "Last",
                    next: "Next",
                    previous: "Previous"
                }
            }
        });
    }

    // Load terminals for dropdown
    function loadTerminals(callback) {
        $.ajax({
            url: '/UserManagement/GetTerminalsForDropdown',
            type: 'GET',
            success: function (terminals) {
                const $select = $('#terminalId');
                $select.find('option:not(:first)').remove();
                terminals.forEach(function (terminal) {
                    $select.append(`<option value="${terminal.id}">${terminal.name}</option>`);
                });
                
                // Execute callback if provided (for setting selected value after load)
                if (callback && typeof callback === 'function') {
                    callback();
                }
            },
            error: function () {
                showToast('Failed to load terminals', 'error');
            }
        });
    }

    // Show modal
    function showModal() {
        $('#userModal').addClass('active');
        $('body').css('overflow', 'hidden');
    }

    // Hide modal
    function hideModal() {
        $('#userModal').removeClass('active');
        $('body').css('overflow', 'auto');
        resetForm();
    }

    // Reset form
    function resetForm() {
        $('#userForm')[0].reset();
        $('#userId').val('');
        $('#departmentId').val('');
        isEditMode = false;
        currentUserId = null;
        $('#modalTitle').text('Create User');
        $('#password').prop('required', true);
        $('#passwordRequired').show();
        $('#passwordGroup').show();
        $('#passwordHint').text('Minimum 3 characters');
        $('#submitBtn').text('Save User');
    }

    // Show toast notification
    function showToast(message, type = 'success') {
        const $toast = $('#toast');
        $toast.text(message)
            .removeClass('success error')
            .addClass(type + ' show');

        setTimeout(function () {
            $toast.removeClass('show').addClass('hide');
            setTimeout(function () {
                $toast.removeClass('hide');
            }, 400);
        }, 3000);
    }

    // Create User button click
    $('#btnCreateUser').on('click', function () {
        resetForm();
        loadTerminals(); // Load terminals without callback for create mode
        loadDepartmentsDropdown(); // Load departments for dropdown
        showModal();
    });

    // Edit User button click (delegated)
    $(document).on('click', '.btn-edit-user', function () {
        const userId = $(this).data('id');
        isEditMode = true;
        currentUserId = userId;

        $('#modalTitle').text('Edit User');
        $('#passwordGroup').hide(); // Hide password field in edit mode
        $('#password').prop('required', false); // Remove required attribute
        $('#password').val(''); // Clear password value
        $('#submitBtn').text('Update User');

        // Load user data
        $.ajax({
            url: `/UserManagement/GetUserById/${userId}`,
            type: 'GET',
            success: function (user) {
                $('#userId').val(user.id);
                $('#username').val(user.username);
                $('#firstname').val(user.firstname);
                $('#middlename').val(user.middlename || '');
                $('#lastname').val(user.lastname);
                $('#userLevel').val(user.userLevel ?? 2);

                // Load terminals first, then set the selected value
                loadTerminals(function() {
                    // Set the terminal dropdown value after terminals are loaded
                    if (user.terminalId) {
                        $('#terminalId').val(user.terminalId);
                    } else {
                        $('#terminalId').val('');
                    }
                });

                loadDepartmentsDropdown(function () {
                    if (user.departmentId) {
                        $('#departmentId').val(user.departmentId);
                    } else {
                        $('#departmentId').val('');
                    }
                });
                
                showModal();
            },
            error: function (xhr) {
                console.error('Failed to load user:', xhr);
                showToast('Failed to load user data', 'error');
            }
        });
    });

    // Reset Password button click (delegated)
    $(document).on('click', '.btn-reset-password', function () {
        const userId = $(this).data('id');
        const username = $(this).data('username');

        $('#resetUserId').val(userId);
        $('#resetUserName').text(username);
        $('#newPassword').val('');
        $('#resetPasswordModal').addClass('active');
        $('body').css('overflow', 'hidden');
    });

    // Reset Password form submit
    $('#resetPasswordForm').on('submit', function (e) {
        e.preventDefault();

        const userId = $('#resetUserId').val();
        const newPassword = $('#newPassword').val();

        if (!newPassword || newPassword.length < 3) {
            showToast('Password must be at least 3 characters', 'error');
            return;
        }

        $.ajax({
            url: '/UserManagement/ResetPassword',
            type: 'POST',
            contentType: 'application/json',
            data: JSON.stringify({
                userId: parseInt(userId),
                newPassword: newPassword
            }),
            success: function (response) {
                showToast(response.message || 'Password reset successfully', 'success');
                $('#resetPasswordModal').removeClass('active');
                $('body').css('overflow', 'auto');
            },
            error: function (xhr) {
                const message = xhr.responseJSON?.message || 'Failed to reset password';
                showToast(message, 'error');
            }
        });
    });

    // Cancel reset password modal
    $('#resetPasswordModalCancel, #resetPasswordCancelBtn').on('click', function () {
        $('#resetPasswordModal').removeClass('active');
        $('body').css('overflow', 'auto');
    });

    // Close reset password modal on overlay click
    $('#resetPasswordModal .modal-overlay').on('click', function () {
        $('#resetPasswordModal').removeClass('active');
        $('body').css('overflow', 'auto');
    });

    // Delete User button click (delegated)
    $(document).on('click', '.btn-delete-user', function () {
        const userId = $(this).data('id');
        const username = $(this).data('username');

        $('#deleteUserId').val(userId);
        $('#deleteUserName').text(username);
        $('#deleteModal').addClass('active');
        $('body').css('overflow', 'hidden');
    });

    // Confirm delete
    $('#confirmDeleteBtn').on('click', function () {
        const userId = $('#deleteUserId').val();

        $.ajax({
            url: `/UserManagement/DeleteUser/${userId}`,
            type: 'DELETE',
            success: function (response) {
                showToast(response.message || 'User deleted successfully', 'success');
                usersTable.ajax.reload();
                $('#deleteModal').removeClass('active');
                $('body').css('overflow', 'auto');
            },
            error: function (xhr) {
                const message = xhr.responseJSON?.message || 'Failed to delete user';
                showToast(message, 'error');
            }
        });
    });

    // Cancel delete modal
    $('#deleteModalCancel, #deleteModalCancelBtn').on('click', function () {
        $('#deleteModal').removeClass('active');
        $('body').css('overflow', 'auto');
    });

    // Form submit
    $('#userForm').on('submit', function (e) {
        e.preventDefault();

        const userData = {
            username: $('#username').val().trim(),
            firstname: $('#firstname').val().trim(),
            middlename: $('#middlename').val().trim() || null,
            lastname: $('#lastname').val().trim(),
            terminalId: $('#terminalId').val() ? parseInt($('#terminalId').val()) : null,
            departmentId: $('#departmentId').val() ? parseInt($('#departmentId').val()) : null,
            userLevel: parseInt($('#userLevel').val()) || 2
        };

        // Validate required fields
        if (!userData.username || !userData.firstname || !userData.lastname) {
            showToast('Please fill in all required fields', 'error');
            return;
        }

        // Only include password for CREATE mode
        if (!isEditMode) {
            const password = $('#password').val();
            if (!password) {
                showToast('Password is required for new users', 'error');
                return;
            }
            if (password.length < 3) {
                showToast('Password must be at least 3 characters', 'error');
                return;
            }
            userData.password = password;
        }

        const url = isEditMode
            ? `/UserManagement/UpdateUser/${currentUserId}`
            : '/UserManagement/CreateUser';
        const method = isEditMode ? 'PUT' : 'POST';

        $.ajax({
            url: url,
            type: method,
            contentType: 'application/json',
            data: JSON.stringify(userData),
            success: function (response) {
                showToast(response.message || 'User saved successfully', 'success');
                usersTable.ajax.reload();
                hideModal();
            },
            error: function (xhr) {
                const message = xhr.responseJSON?.message || 'Failed to save user';
                const errors = xhr.responseJSON?.errors;
                
                if (errors && Array.isArray(errors)) {
                    showToast(errors.join(', '), 'error');
                } else {
                    showToast(message, 'error');
                }
            }
        });
    });
    function loadDepartmentsDropdown(callback) {
        $.ajax({
            url: '/UserManagement/GetDepartmentsForDropdown',
            type: 'GET',
            success: function (departments) {
                const $select = $('#departmentId');
                $select.find('option:not(:first)').remove();
                departments.forEach(function (dept) {
                    $select.append(`<option value="${dept.id}">${dept.departmentName}</option>`);
                });
                if (callback && typeof callback === 'function') {
                    callback();
                }
            },
            error: function () {
                showToast('Failed to load departments', 'error');
            }
        });
    }

    $('#btnManageDepartments').on('click', function () {
        resetDeptForm();
        loadDepartments();
        $('#manageDepartmentsModal').addClass('active');
        $('body').css('overflow', 'hidden');
    });

    function closeDeptModal() {
        $('#manageDepartmentsModal').removeClass('active');
        $('body').css('overflow', 'auto');
        resetDeptForm();
    }

    $('#deptModalClose').on('click', closeDeptModal);
    $('#deptModalOverlay').on('click', closeDeptModal);

    function resetDeptForm() {
        deptEditMode = false;
        deptEditId = null;
        $('#deptEditId').val('');
        $('#deptNameInput').val('');
        $('#deptFormTitle').text('Add New Department');
        $('#deptSubmitLabel').text('Add Department');
        $('#deptSubmitIcon').text('✓');
        $('#deptCancelEditBtn').hide();
        $('#deptNameInput').attr('placeholder', 'e.g. Radiology');
    }

    function setEditMode(id, name) {
        deptEditMode = true;
        deptEditId = id;
        $('#deptEditId').val(id);
        $('#deptNameInput').val(name);
        $('#deptFormTitle').text('Edit Department');
        $('#deptSubmitLabel').text('Update Department');
        $('#deptSubmitIcon').text('✓');
        $('#deptCancelEditBtn').show();
        $('#deptNameInput').focus();
    }

    $('#deptCancelEditBtn').on('click', function () {
        resetDeptForm();
    });

    function loadDepartments() {
        $('#deptList').html('<div style="text-align:center;padding:2rem;color:rgba(255,255,255,0.4);font-size:0.85rem;">Loading...</div>');

        $.ajax({
            url: '/UserManagement/GetDepartments',
            type: 'GET',
            success: function (departments) {
                renderDepartmentList(departments);
            },
            error: function () {
                $('#deptList').html('<div style="text-align:center;padding:2rem;color:#ef4444;font-size:0.85rem;">Failed to load departments.</div>');
            }
        });
    }

    function renderDepartmentList(departments) {
        $('#deptCount').text('(' + departments.length + ' total)');

        if (!departments.length) {
            $('#deptList').html('<div style="text-align:center;padding:2rem;color:#9ca3af;font-size:0.85rem;">No departments found. Add one above.</div>');
            return;
        }

        const items = departments.map(function (dept) {
            const isActive = dept.status === 'ACTIVE';
            const statusColor = isActive ? '#10b981' : '#9ca3af';
            const statusOpacity = isActive ? '1' : '0.6';

            return `
            <div class="dept-list-item" style="
                background: #f8f9fa;
                border: 1px solid #e5e7eb;
                border-radius: 0.5rem;
                padding: 0.7rem 1rem;
                display: flex;
                align-items: center;
                gap: 0.75rem;
                opacity: ${statusOpacity};
                transition: background 0.15s;
            " onmouseover="this.style.background='#f0f0f0'" onmouseout="this.style.background='#f8f9fa'">

                <!-- Icon -->
                <div style="
                    background: rgba(95,3,4,0.1);
                    border-radius: 50%;
                    width: 34px; height: 34px;
                    display: flex; align-items: center; justify-content: center;
                    flex-shrink: 0;
                    font-size: 0.85rem;
                ">🏢</div>

                <!-- Name + status -->
                <div style="flex: 1; min-width: 0;">
                    <p style="margin:0; font-size:0.9rem; font-weight:600; color:#111827; white-space:nowrap; overflow:hidden; text-overflow:ellipsis;">
                        ${escapeHtml(dept.departmentName)}
                    </p>
                    <p style="margin:0; font-size:0.75rem; color:${statusColor}; font-weight:500;">
                        ${isActive ? '● Active' : '○ Inactive'}
                    </p>
                </div>

                <!-- Actions -->
                <div style="display:flex; gap:0.4rem; flex-shrink:0;">
                    <!-- Edit -->
                    <button class="dept-btn-edit"
                        data-id="${dept.id}"
                        data-name="${escapeHtml(dept.departmentName)}"
                        title="Edit"
                        style="
                            background: transparent;
                            border: 1px solid #d1d5db;
                            border-radius: 0.35rem;
                            width: 30px; height: 30px;
                            color: #6b7280;
                            cursor: pointer;
                            display: flex; align-items: center; justify-content: center;
                            font-size: 0.8rem;
                            transition: all 0.15s;
                        "
                        onmouseover="this.style.background='#f3f4f6';this.style.color='#111827'"
                        onmouseout="this.style.background='transparent';this.style.color='#6b7280'">
                        ✏️
                    </button>

                    <!-- Toggle status -->
                    <button class="dept-btn-toggle"
                        data-id="${dept.id}"
                        data-name="${escapeHtml(dept.departmentName)}"
                        title="${isActive ? 'Deactivate' : 'Activate'}"
                        style="
                            background: transparent;
                            border: 1px solid #d1d5db;
                            border-radius: 0.35rem;
                            width: 30px; height: 30px;
                            color: #6b7280;
                            cursor: pointer;
                            display: flex; align-items: center; justify-content: center;
                            font-size: 0.85rem;
                            transition: all 0.15s;
                        "
                        onmouseover="this.style.background='#f3f4f6';this.style.color='#111827'"
                        onmouseout="this.style.background='transparent';this.style.color='#6b7280'">
                        ⊘
                    </button>
                </div>
            </div>
        `;
        }).join('');

        $('#deptList').html(items);
    }

    $(document).on('click', '.dept-btn-edit', function () {
        const id = $(this).data('id');
        const name = $(this).data('name');
        setEditMode(id, name);
        // Scroll form into view
        $('#manageDepartmentsModal .modal-content > div').scrollTop(0);
    });

    // Cancel modal buttons
    $('#modalCancel, #modalCancelBtn').on('click', function () {
        hideModal();
    });

    // Close modal on overlay click
    $('#modalOverlay').on('click', function () {
        hideModal();
    });

    $(document).on('click', '.dept-btn-toggle', function () {
        const id = $(this).data('id');
        const name = $(this).data('name');
        const $btn = $(this);

        $btn.prop('disabled', true).text('…');

        $.ajax({
            url: `/UserManagement/ToggleDepartmentStatus/${id}`,
            type: 'PUT',
            success: function (response) {
                showToast(response.message || 'Status updated', 'success');
                loadDepartments();
            },
            error: function (xhr) {
                showToast(xhr.responseJSON?.message || 'Failed to toggle status', 'error');
                $btn.prop('disabled', false).text('⊘');
            }
        });
    });

    $('#deptSubmitBtn').on('click', function () {
        const name = $('#deptNameInput').val().trim();

        if (!name) {
            showToast('Please enter a department name', 'error');
            $('#deptNameInput').focus();
            return;
        }

        const url = deptEditMode
            ? `/UserManagement/UpdateDepartment/${deptEditId}`
            : '/UserManagement/CreateDepartment';
        const method = deptEditMode ? 'PUT' : 'POST';

        $('#deptSubmitBtn').prop('disabled', true);

        $.ajax({
            url: url,
            type: method,
            contentType: 'application/json',
            data: JSON.stringify({ departmentName: name }),
            success: function (response) {
                showToast(response.message || 'Department saved', 'success');
                resetDeptForm();
                loadDepartments();
            },
            error: function (xhr) {
                showToast(xhr.responseJSON?.message || 'Failed to save department', 'error');
            },
            complete: function () {
                $('#deptSubmitBtn').prop('disabled', false);
            }
        });
    });


    $('#deptNameInput').on('keydown', function (e) {
        if (e.key === 'Enter') {
            e.preventDefault();
            $('#deptSubmitBtn').trigger('click');
        }
    });

    function escapeHtml(str) {
        return String(str)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;');
    }

    // Close delete modal on overlay click
    $('#deleteModal .modal-overlay').on('click', function () {
        $('#deleteModal').removeClass('active');
        $('body').css('overflow', 'auto');
    });

    // Back to Admin button
    $('#btnBackToAdmin').on('click', function () {
        window.location.href = '/Admin';
    });

    // Initialize
    initializeDataTable();
});