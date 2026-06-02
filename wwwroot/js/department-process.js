// ─── STATE ───────────────────────────────────────────────
let departments = [];
let terminalTypes = [];
let selectedDeptId = null;
let steps = []; // { tempId, processName, terminalTypeIds, isPassThrough, isBackOffice }
let tempIdCounter = 0;

// ─── INIT ────────────────────────────────────────────────
document.addEventListener('DOMContentLoaded', async () => {
    await Promise.all([loadDepartments(), loadTerminalTypes()]);
    setupDeptSearch();
});

async function loadDepartments() {
    try {
        const res = await fetch('/UserManagement/GetDepartments');
        departments = await res.json();
        renderDeptList(departments);
    } catch {
        showToast('Failed to load departments', 'error');
    }
}

async function loadTerminalTypes() {
    try {
        const res = await fetch('/TerminalManagement/GetTerminalTypesApi');
        terminalTypes = await res.json();
    } catch {
        showToast('Failed to load terminal types', 'error');
    }
}

// ─── DEPARTMENT LIST ─────────────────────────────────────
function renderDeptList(list) {
    const el = document.getElementById('deptList');
    if (!list.length) {
        el.innerHTML = '<div class="dept-empty">No departments found.</div>';
        return;
    }
    el.innerHTML = list.map(d => `
        <div class="dept-item ${d.id === selectedDeptId ? 'active' : ''}"
                onclick="selectDepartment(${d.id}, '${escHtml(d.departmentName)}')">
            <span class="dept-item-name">${escHtml(d.departmentName)}</span>
            <span class="dept-item-badge" id="badge-${d.id}">loading...</span>
        </div>
    `).join('');
    // Load step counts for badges
    list.forEach(d => loadStepCount(d.id));
}

async function loadStepCount(deptId) {
    try {
        const res = await fetch(`/UserManagement/GetDepartmentProcesses/${deptId}`);
        const data = await res.json();
        const badge = document.getElementById(`badge-${deptId}`);
        if (badge) {
            const count = data.length;
            badge.textContent = count === 0 ? 'No steps' : `${count} step${count > 1 ? 's' : ''}`;
        }
    } catch {
        const badge = document.getElementById(`badge-${deptId}`);
        if (badge) badge.textContent = '—';
    }
}

function setupDeptSearch() {
    document.getElementById('deptSearchInput').addEventListener('input', function () {
        const q = this.value.toLowerCase();
        const filtered = departments.filter(d => d.departmentName.toLowerCase().includes(q));
        renderDeptList(filtered);
    });
}

// ─── SELECT DEPARTMENT ───────────────────────────────────
async function selectDepartment(deptId, deptName) {
    selectedDeptId = deptId;

    // Update active state in list
    document.querySelectorAll('.dept-item').forEach(el => el.classList.remove('active'));
    const activeItem = [...document.querySelectorAll('.dept-item')]
        .find(el => el.querySelector('.dept-item-name')?.textContent === deptName);
    if (activeItem) activeItem.classList.add('active');

    // Show editor
    document.getElementById('workflowEmptyState').style.display = 'none';
    const editor = document.getElementById('workflowEditor');
    editor.style.display = 'flex';

    document.getElementById('workflowDeptName').textContent = deptName;
    document.getElementById('workflowDeptSubtitle').textContent =
        `Configure queue steps for ${deptName}`;

    // Load existing steps
    showLoading('Loading workflow...');
    try {
        const res = await fetch(`/UserManagement/GetDepartmentProcesses/${deptId}`);
        const data = await res.json();
        steps = data.map(s => ({
            tempId: ++tempIdCounter,
            processName: s.processName,
            terminalTypeIds: s.terminalTypeIds ?? [],
            isPassThrough: s.isPassThrough,
            isBackOffice: s.isBackOffice ?? false
        }));
        renderSteps();
    } catch {
        showToast('Failed to load workflow steps', 'error');
    } finally {
        hideLoading();
    }
}

// ─── RENDER STEPS ────────────────────────────────────────
function renderSteps() {
    const container = document.getElementById('stepsContainer');
    if (!steps.length) {
        container.innerHTML = `
            <div class="no-steps-state">
                <p>No steps configured yet. Click <strong>+ Add Step</strong> to begin.</p>
            </div>`;
        return;
    }

    const terminalOptions = terminalTypes.map(t =>
        `<option value="${t.id}">${escHtml(t.name)} (${escHtml(t.prefix)})</option>`
    ).join('');

    let html = '';
    steps.forEach((step, i) => {
        const isLast = i === steps.length - 1;
        const isFirst = i === 0;

        // Connector between steps
        if (i > 0) {
            html += `
                <div class="step-connector">
                    <div class="step-connector-line"></div>
                    <div class="step-connector-arrow"></div>
                </div>`;
        }

        html += `
        <div class="step-card ${isLast ? 'is-last' : ''}" id="step-${step.tempId}">
            ${isLast ? '<div class="last-step-tag">Final Step</div>' : ''}

            <div class="step-number">${i + 1}</div>

            <div class="step-fields">
                <div class="step-field">
                    <label>Step Name</label>
                    <input type="text"
                            value="${escHtml(step.processName)}"
                            placeholder="e.g. Interview"
                            onchange="updateStep(${step.tempId}, 'processName', this.value)" />
                </div>
                <div class="step-field">
                    <label>Terminal / Window Type <span style="font-size:0.75rem;opacity:0.6;">(select all that apply)</span></label>
                    <div style="
                        display:flex; flex-wrap:wrap; gap:0.5rem; padding:0.5rem;
                        background:rgba(0,0,0,0.05); border-radius:0.5rem;
                        border:1px solid rgba(0,0,0,0.1); min-height:2.5rem;">
                        ${terminalTypes.map(t => `
                            <label style="
                                display:flex; align-items:center; gap:0.4rem;
                                background:#fff;
                                border:2px solid ${(step.terminalTypeIds || []).includes(t.id) ? 'var(--pgh-maroon,#5F0304)' : 'rgba(0,0,0,0.15)'};
                                border-radius:0.5rem; padding:0.35rem 0.75rem;
                                cursor:pointer; font-size:0.85rem; font-weight:600;
                                color:#5F0304; transition:border-color 0.15s ease; user-select:none;">
                                <input type="checkbox"
                                    value="${t.id}"
                                    ${(step.terminalTypeIds || []).includes(t.id) ? 'checked' : ''}
                                    onchange="updateTerminalTypeIds(${step.tempId}, ${t.id}, this.checked)"
                                    style="accent-color:#5F0304; width:14px; height:14px; cursor:pointer;" />
                                ${escHtml(t.name)}
                            </label>
                        `).join('')}
                    </div>
                </div>
            </div>

            <div class="step-passthrough">
                <span class="step-passthrough-label">Forward to Next</span>
                <label class="toggle-switch">
                    <input type="checkbox"
                            ${step.isPassThrough && !isLast ? 'checked' : ''}
                            ${isLast ? 'disabled' : ''}
                            onchange="updateStep(${step.tempId}, 'isPassThrough', this.checked)" />
                    <span class="toggle-slider"></span>
                </label>
                <span class="toggle-badge ${step.isPassThrough && !isLast ? 'on' : 'off'}" id="tbadge-${step.tempId}">
                    ${isLast ? 'Closes' : step.isPassThrough ? 'Yes' : 'No'}
                </span>

                <span class="step-passthrough-label" style="margin-left:1.5rem;">Back Office</span>
                <label class="toggle-switch">
                    <input type="checkbox"
                            ${step.isBackOffice ? 'checked' : ''}
                            onchange="updateStep(${step.tempId}, 'isBackOffice', this.checked)" />
                    <span class="toggle-slider"></span>
                </label>
                <span class="toggle-badge ${step.isBackOffice ? 'on' : 'off'}" id="bobadge-${step.tempId}">
                    ${step.isBackOffice ? 'Yes' : 'No'}
                </span>
            </div>

            <div class="step-actions">
                <button class="btn-step-move" title="Move Up"
                        onclick="moveStep(${step.tempId}, -1)"
                        ${isFirst ? 'disabled' : ''}>▲</button>
                <button class="btn-step-move" title="Move Down"
                        onclick="moveStep(${step.tempId}, 1)"
                        ${isLast ? 'disabled' : ''}>▼</button>
                <button class="btn-step-remove" title="Remove Step"
                        onclick="removeStep(${step.tempId})">✕</button>
            </div>
        </div>`;
    });

    container.innerHTML = html;
}

// ─── STEP OPERATIONS ─────────────────────────────────────
function addStep() {
    steps.push({
        tempId: ++tempIdCounter,
        processName: '',
        terminalTypeIds: [],
        isPassThrough: true,
        isBackOffice: false
    });
    // Last step is always not pass-through
    steps.forEach((s, i) => {
        if (i < steps.length - 1) return;
        s.isPassThrough = false;
    });
    renderSteps();
}

function removeStep(tempId) {
    if (steps.length === 1) {
        showToast('At least one step is required', 'error');
        return;
    }
    steps = steps.filter(s => s.tempId !== tempId);
    // Ensure last step is not pass-through
    if (steps.length) steps[steps.length - 1].isPassThrough = false;
    renderSteps();
}

function moveStep(tempId, direction) {
    const idx = steps.findIndex(s => s.tempId === tempId);
    const newIdx = idx + direction;
    if (newIdx < 0 || newIdx >= steps.length) return;
    [steps[idx], steps[newIdx]] = [steps[newIdx], steps[idx]];
    // Re-enforce last step rule
    steps.forEach((s, i) => { if (i < steps.length - 1 && s.isPassThrough === false) s.isPassThrough = true; });
    steps[steps.length - 1].isPassThrough = false;
    renderSteps();
}

function updateStep(tempId, field, value) {
    const step = steps.find(s => s.tempId === tempId);
    if (!step) return;
    step[field] = value;
    // Update toggle badge without full re-render
    if (field === 'isPassThrough') {
        const badge = document.getElementById(`tbadge-${tempId}`);
        if (badge) {
            const isLast = steps[steps.length - 1].tempId === tempId;
            badge.textContent = isLast ? 'Closes' : value ? 'Yes' : 'No';
            badge.className = `toggle-badge ${value && !isLast ? 'on' : 'off'}`;
        }
    }
    if (field === 'isBackOffice') {                                   
        const badge = document.getElementById(`bobadge-${tempId}`);
        if (badge) {
            badge.textContent = value ? 'Yes' : 'No';
            badge.className = `toggle-badge ${value ? 'on' : 'off'}`;
        }
    }
}

function updateTerminalTypeIds(tempId, terminalTypeId, checked) {
    const step = steps.find(s => s.tempId === tempId);
    if (!step) return;
    if (!step.terminalTypeIds) step.terminalTypeIds = [];
    if (checked) {
        if (!step.terminalTypeIds.includes(terminalTypeId))
            step.terminalTypeIds.push(terminalTypeId);
    } else {
        step.terminalTypeIds = step.terminalTypeIds.filter(id => id !== terminalTypeId);
    }
}

// ─── SAVE ────────────────────────────────────────────────
async function saveWorkflow() {
    if (!selectedDeptId) return;

    // Validate
    for (let i = 0; i < steps.length; i++) {
        const s = steps[i];
        if (!s.processName.trim()) {
            showToast(`Step ${i + 1}: Name is required`, 'error');
            return;
        }
        if (!s.terminalTypeIds || s.terminalTypeIds.length === 0) {
            showToast(`Step ${i + 1}: At least one terminal type is required`, 'error');
            return;
        }
    }

    const btn = document.getElementById('btnSaveWorkflow');
    const content = document.getElementById('saveBtnContent');
    btn.disabled = true;
    content.innerHTML = '<span class="spinner"></span> Saving...';

    const payload = steps.map((s, i) => ({
        processName: s.processName.trim(),
        terminalTypeIds: s.terminalTypeIds ?? [],
        stepOrder: i + 1,
        isPassThrough: i < steps.length - 1 ? s.isPassThrough : false,
        isBackOffice: s.isBackOffice ?? false
    }));

    try {
        const res = await fetch(`/UserManagement/SaveDepartmentProcesses/${selectedDeptId}`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(payload)
        });

        if (!res.ok) {
            const err = await res.json();
            throw new Error(err.message || 'Save failed');
        }

        showToast('Workflow saved successfully! ✓', 'success');
        loadStepCount(selectedDeptId); // Refresh badge
    } catch (e) {
        showToast(e.message || 'Failed to save workflow', 'error');
    } finally {
        btn.disabled = false;
        content.innerHTML = '💾 Save Workflow';
    }
}

// ─── HELPERS ─────────────────────────────────────────────
function showLoading(text = 'Loading...') {
    document.getElementById('loadingText').textContent = text;
    document.getElementById('loadingOverlay').style.display = 'flex';
}
function hideLoading() {
    document.getElementById('loadingOverlay').style.display = 'none';
}

let toastTimer;
function showToast(msg, type = 'success') {
    const toast = document.getElementById('toast');
    toast.textContent = msg;
    toast.className = `toast show ${type}`;
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => {
        toast.className = 'toast';
    }, 3500);
}

function escHtml(str) {
    if (!str) return '';
    return String(str)
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;')
        .replace(/'/g, '&#39;');
}