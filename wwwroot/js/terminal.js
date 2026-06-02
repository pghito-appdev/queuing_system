// ─── STATE ───────────────────────────────────────────────
const $terminalSelect    = $('#terminalSelect');
const $nowServing        = $('#nowServingTerminal');
const $queueNumber       = $('#queueNumber');
const $queueModal        = $('#queueModal');
const $callNextBtn       = $('#callNextBtn');
const $callAgainBtn      = $('#callAgainBtn');
const $skipBtn           = $('#skipBtn');
const $endBtn            = $('#endBtn');
const $forwardBtn        = $('#forwardBtn');
const $stepIndicator     = $('#stepIndicator');
const $stepName          = $('#stepName');
const $stepPill          = $('#stepPill');
const $stepProgress      = $('#stepProgress');

// Workflow state — set when CallNextInQueue responds
let currentQueueProcessId = null;   // QueueProcess.Id for CompleteStep
let currentIsLastStep     = true;   // controls Forward vs End Service
let currentStepName       = '';
let currentStepOrder      = 0;
let departmentSteps       = [];     // full step list for progress bar

// Back office state
let isBackOfficeTerminal    = false;
let processingQueueProcessId = null;
let processingIsLastStep    = true;
let currentTerminalTypeId   = null;
let currentDepartmentId     = null;
// counter
let waitingCountTimer = null;

// ─── BUTTON STATE ─────────────────────────────────────────
function nowServingValue() { return $nowServing.text().trim(); }

function updateActionButtons() {
    const terminalVal  = $terminalSelect.val();
    const hasServing   = nowServingValue() !== '' && nowServingValue() !== '---';
    const noTerminal   = terminalVal === '0';

    $callNextBtn.prop('disabled',  noTerminal || hasServing);
    $callAgainBtn.prop('disabled', noTerminal || !hasServing);
    $skipBtn.prop('disabled',      noTerminal || !hasServing);

    if (hasServing && !currentIsLastStep && currentQueueProcessId) {
        // Multi-step: show Forward, hide End Service
        $forwardBtn.show();
        $endBtn.hide();
    } else {
        // Single-step or last step: hide Forward, show End Service
        $forwardBtn.hide();
        $endBtn.show();
        $endBtn.prop('disabled', noTerminal || !hasServing);
    }
}

// ─── STEP UI ──────────────────────────────────────────────
function showStepIndicator(stepName, stepOrder, totalSteps) {
    $stepName.text(stepName);
    $stepPill.text(`Step ${stepOrder} of ${totalSteps}`);
    $stepIndicator.addClass('visible');

    // Modal badge
    $('#modalStepText').text(`${stepName} — Step ${stepOrder} of ${totalSteps}`);
    $('#modalStepBadge').show();
}

function hideStepIndicator() {
    $stepIndicator.removeClass('visible');
    $stepProgress.removeClass('visible');
    $('#modalStepBadge').hide();
    departmentSteps = [];
}

function renderProgressBar(steps, activeOrder) {
    if (!steps || steps.length <= 1) {
        $stepProgress.removeClass('visible');
        return;
    }
    $stepProgress.addClass('visible');
    let html = '';
    steps.forEach((s, i) => {
        const isDone   = s.stepOrder < activeOrder;
        const isActive = s.stepOrder === activeOrder;
        const cls      = isDone ? 'done' : isActive ? 'active' : 'pending';
        if (i > 0) {
            html += `<div class="step-line ${isDone ? 'done' : ''}"></div>`;
        }
        html += `
            <div class="step-dot ${cls}">
                ${isDone ? '✓' : s.stepOrder}
                <span class="step-dot-label">${s.processName}</span>
            </div>`;
    });
    $('#stepProgressTrack').html(html);
}

async function refreshWaitingCount() {
    const terminalId = $terminalSelect.val();
    if (!terminalId || terminalId === '0' || isBackOfficeTerminal) return;

    try {
        const res = await fetch(`/Terminal/GetWaitingCountForTerminal?terminalId=${terminalId}`);
        const data = await res.json();
        const alert = document.getElementById('waitingAlert');
        const countEl = document.getElementById('waitingAlertCount');
        if (data.count > 0) {
            countEl.textContent = data.count;
            alert.style.display = 'block';
        } else {
            alert.style.display = 'none';
        }
    } catch { }
}

function startWaitingCountPoller() {
    stopWaitingCountPoller();
    refreshWaitingCount();
    waitingCountTimer = setInterval(refreshWaitingCount, 5000); // every 5 seconds
}

function stopWaitingCountPoller() {
    if (waitingCountTimer) clearInterval(waitingCountTimer);
    waitingCountTimer = null;
}

// ─── TERMINAL MODE DETECTION ──────────────────────────────
async function detectTerminalMode(terminalId) {
    if (!terminalId || terminalId === '0') {
        showNormalPanel();
        return;
    }
    try {
        const res = await fetch(`/Terminal/GetTerminalMode?terminalId=${terminalId}`);
        const data = await res.json();
        isBackOfficeTerminal = data.isBackOffice || false;
        currentTerminalTypeId = data.terminalTypeId;
        currentDepartmentId = data.departmentId || null;

        if (isBackOfficeTerminal) {
            showBackOfficePanel();
            await refreshProcessingList();
            await restoreProcessingState();
        } else {
            showNormalPanel();
        }
    } catch (e) {
        console.error('Failed to detect terminal mode:', e);
        showNormalPanel();
    }
}

function showBackOfficePanel() {
    document.getElementById('backOfficePanel').style.display = 'block';
    document.getElementById('normalActionPanel').style.display = 'none';
    document.getElementById('nowServingSection').style.display = 'none';
    $stepProgress.removeClass('visible');
    $stepIndicator.removeClass('visible');
    document.body.classList.add('back-office-mode');
    stopWaitingCountPoller();
}

function showNormalPanel() {
    document.getElementById('backOfficePanel').style.display = 'none';
    document.getElementById('normalActionPanel').style.display = 'block';
    document.getElementById('nowServingSection').style.display = 'block';
    document.body.classList.remove('back-office-mode');
    startWaitingCountPoller();
}

// ─── BACK OFFICE: REFRESH LIST ────────────────────────────
async function refreshProcessingList() {
    if (!currentTerminalTypeId) return;
    try {
        const deptParam = currentDepartmentId ? `&departmentId=${currentDepartmentId}` : '';
        const res = await fetch(`/Terminal/GetReadyForProcessing?terminalTypeId=${currentTerminalTypeId}${deptParam}`);
        const items = await res.json();
        renderProcessingList(items);
    } catch (e) {
        console.error('Failed to load processing list:', e);
    }
}

function renderProcessingList(items) {
    const list = document.getElementById('processingList');
    if (!items.length) {
        list.innerHTML = `<div style="text-align:center; color:var(--pgh-gray-700); padding:2rem; font-size:0.9rem;">
            No queues waiting for processing
        </div>`;
        return;
    }

    const alreadyPicking = !!processingQueueProcessId;

    list.innerHTML = items.map((item, i) => `
        <div style="
            background: linear-gradient(135deg, #ffffff, #f5f5f5);
            border: 2px solid ${alreadyPicking ? 'var(--pgh-gray-300)' : 'rgba(95,3,4,0.15)'};
            border-radius: 0.875rem;
            padding: 1rem 1.25rem;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 1rem;
            transition: border-color 0.2s ease;
        " ${!alreadyPicking ? `onmouseover="this.style.borderColor='var(--pgh-gold)'" onmouseout="this.style.borderColor='rgba(95,3,4,0.15)'"` : ''}>

            <div style="display:flex; align-items:center; gap:1rem;">
                <div style="
                    width: 38px; height: 38px;
                    background: linear-gradient(135deg, var(--pgh-maroon), #8b0406);
                    border: 2px solid var(--pgh-gold);
                    border-radius: 50%;
                    display: flex; align-items: center; justify-content: center;
                    color: var(--pgh-gold);
                    font-size: 0.85rem;
                    font-weight: 800;
                    flex-shrink: 0;
                ">${i + 1}</div>
                <div>
                    <div style="color:var(--pgh-maroon); font-size:1.35rem; font-weight:900; letter-spacing:1px;">
                        ${item.queueNumber}
                    </div>
                    <div style="color:var(--pgh-gray-700); font-size:0.75rem; margin-top:2px;">
                        Arrived: ${formatTime(item.arrivedAt)}
                    </div>
                </div>
            </div>

            <button
                onclick="pickQueue(${item.queueProcessId}, '${item.queueNumber}', ${item.isLastStep})"
                ${alreadyPicking ? 'disabled' : ''}
                style="
                    padding: 0.625rem 1.25rem;
                    background: ${alreadyPicking
                        ? 'var(--pgh-gray-100)'
                        : 'linear-gradient(135deg, var(--pgh-maroon), #8b0406)'};
                    color: ${alreadyPicking ? 'var(--pgh-gray-700)' : 'var(--pgh-gold)'};
                    border: 2px solid ${alreadyPicking ? 'var(--pgh-gray-300)' : 'var(--pgh-gold)'};
                    border-radius: 0.75rem;
                    font-weight: 700;
                    font-size: 0.875rem;
                    cursor: ${alreadyPicking ? 'not-allowed' : 'pointer'};
                    transition: all 0.2s ease;
                    white-space: nowrap;
                    opacity: ${alreadyPicking ? '0.5' : '1'};
                ">
                📥 Pick
            </button>
        </div>
    `).join('');
}

// ─── BACK OFFICE: PICK ────────────────────────────────────
function pickQueue(queueProcessId, queueNumber, isLastStep) {
    const terminalId = $terminalSelect.val();
    if (terminalId === '0') { alert('Please select a terminal first.'); return; }
    if (processingQueueProcessId) { alert('Finish the current queue first.'); return; }

    $.ajax({
        url: '/Terminal/PickQueueProcess',
        type: 'POST',
        data: { queueProcessId, terminalId },
        success: function (response) {
            if (!response.success) return;

            processingQueueProcessId = response.queueProcessId;
            processingIsLastStep     = response.isLastStep;

            // Show currently processing card
            document.getElementById('currentlyProcessing').style.display = 'block';
            document.getElementById('noProcessingPlaceholder').style.display = 'none';
            document.getElementById('processingQueueNo').textContent = response.queueNumber;

            // Show forward button with correct label
            const fwdBtn = document.getElementById('forwardProcessingBtn');
            fwdBtn.style.display = 'block';
            fwdBtn.querySelector('span').textContent = response.isLastStep
                ? '✅ Done — Mark Complete'
                : '✅ Done & Forward to Next Step';

            // Refresh list — picked item disappears
            refreshProcessingList();
        },
        error: function (xhr) {
            alert(xhr.responseJSON?.message || 'Failed to pick queue');
        }
    });
}

// ─── BACK OFFICE: FORWARD/COMPLETE ───────────────────────
function forwardCurrentProcessing() {
    if (!processingQueueProcessId) return;

    const btn = document.getElementById('forwardProcessingBtn');
    btn.disabled = true;
    btn.querySelector('span').textContent = '⏳ Processing...';

    $.ajax({
        url: '/Terminal/CompleteStep',
        type: 'POST',
        data: { queueProcessId: processingQueueProcessId },
        success: function () {
            processingQueueProcessId = null;
            processingIsLastStep     = true;

            document.getElementById('currentlyProcessing').style.display = 'none';
            document.getElementById('processingQueueNo').textContent = '---';
            btn.style.display = 'none';

            refreshProcessingList();
        },
        error: function (err) {
            console.error(err);
            alert('Error completing step');
        },
        complete: function () {
            btn.disabled = false;
        }
    });
}

// ─── BACK OFFICE: RESTORE STATE ──────────────────────────
async function restoreProcessingState() {
    const terminalId = $terminalSelect.val();
    if (!terminalId || terminalId === '0') return;
    try {
        const res = await fetch(`/Terminal/GetActiveQueueProcess?terminalId=${terminalId}`);
        if (!res.ok) return;
        const data = await res.json();
        if (!data) return;

        processingQueueProcessId = data.queueProcessId;
        processingIsLastStep     = data.isLastStep;

        document.getElementById('currentlyProcessing').style.display = 'block';
        document.getElementById('currentlyProcessing').style.display = 'block';
        document.getElementById('noProcessingPlaceholder').style.display = 'none';
        document.getElementById('processingQueueNo').textContent = data.queueNumber;
        document.getElementById('processingQueueNo').textContent = data.queueNumber;

        const fwdBtn = document.getElementById('forwardProcessingBtn');
        fwdBtn.style.display = 'block';
        fwdBtn.querySelector('span').textContent = data.isLastStep
            ? '✅ Done — Mark Complete'
            : '✅ Done & Forward to Next Step';

        refreshProcessingList();
    } catch (e) {
        console.error('Failed to restore processing state:', e);
    }
}

// ─── FETCH NOW SERVING ────────────────────────────────────
function fetchNowServing(currentUserId) {
    if (!currentUserId || currentUserId === '0') {
        $nowServing.text('---');
        updateActionButtons();
        return;
    }
    $.ajax({
        url: `/Terminal/GetNowServing/${currentUserId}`,
        type: 'GET',
        success: function (result) {
            const q = result?.queueNumber || '';
            $nowServing.text(q || '---');
            $queueNumber.text(q || '---');
            updateActionButtons();
            fetchSkippedQueues();

            if (q && q !== '') {
            restoreWorkflowState();
            }
        }
    });
}

async function restoreWorkflowState() {
    const terminalId = $terminalSelect.val();
    if (!terminalId || terminalId === '0') return;

    try {
        const res = await fetch(`/Terminal/GetActiveQueueProcess?terminalId=${terminalId}`);
        if (!res.ok) return;

        const data = await res.json();
        if (!data) return;

        // Restore all workflow state variables
        currentQueueProcessId = data.queueProcessId;
        currentIsLastStep     = data.isLastStep;
        currentStepName       = data.stepName;
        currentStepOrder      = data.stepOrder;

        if (data.stepName) {
            departmentSteps = data.allSteps;
            showStepIndicator(data.stepName, data.stepOrder, data.totalSteps);
            renderProgressBar(data.allSteps, data.stepOrder);
        }

        updateActionButtons();
    } catch (e) {
        console.error('Failed to restore workflow state:', e);
    }
}

// ─── LOAD DEPARTMENT STEPS (for progress bar) ─────────────
async function loadDepartmentSteps(terminalId) {
    try {
        const res = await fetch(`/Terminal/GetDepartmentStepsForTerminal?terminalId=${terminalId}`);
        if (res.ok) {
            departmentSteps = await res.json();
            console.log('departmentSteps loaded:', departmentSteps);
        }
    } catch { departmentSteps = []; }
}

// ─── INIT ─────────────────────────────────────────────────
$(document).ready(async function () {
    const userTerminalId = '@ViewBag.UserTerminalId';
    const currentUserId  = '@ViewBag.CurrentUserId';

    if (userTerminalId && userTerminalId !== '0') {
        if ($terminalSelect.find(`option[value="${userTerminalId}"]`).length) {
            $terminalSelect.val(userTerminalId);
            await loadDepartmentSteps(userTerminalId);
            await detectTerminalMode(userTerminalId);
        }
    }

    if (currentUserId && currentUserId !== '0') {
        fetchNowServing(currentUserId);
    } else {
        updateActionButtons();
    }

    $terminalSelect.on('change', async function () {
        const v = $(this).val();
        const $sel = $(this);
        if ($sel.find('option:selected').prop('disabled')) {
            alert('This terminal is unavailable.');
            $sel.val('@ViewBag.UserTerminalId' || '0');
            return;
        }
        $sel.prop('disabled', true);
        $.ajax({
            url: '/Terminal/UpdateUserTerminal',
            type: 'POST',
            data: { terminalId: v },
            success: async function (r) {
                if (r.success) {
                    await loadDepartmentSteps(v);
                    await detectTerminalMode(v);
                    fetchNowServing(v);
                    updateActionButtons();
                    fetchSkippedQueues();
                } else {
                    alert(r.message || 'Failed to assign terminal');
                    $sel.val('@ViewBag.UserTerminalId' || '0');
                }
            },
            error: function (xhr) {
                alert(xhr.responseJSON?.message || 'Error assigning terminal');
                $sel.val('@ViewBag.UserTerminalId' || '0');
            },
            complete: function () { $sel.prop('disabled', false); }
        });
    });

    $('#skipPanelExpanded').show();
    $('#skipPanelCollapsed').hide();
});

// ─── CALL NEXT ────────────────────────────────────────────
function callNextInQueue() {
    const terminalId = $terminalSelect.val();
    if (terminalId === '0') { alert('Please select a terminal first.'); return; }
    if (nowServingValue() !== '' && nowServingValue() !== '---') {
        alert('There is already a customer being served. End or forward first.');
        return;
    }

    $.ajax({
        url: '/Terminal/CallNextInQueue',
        type: 'POST',
        data: { terminalId: $('#terminalSelect').val() },
        success: function (response) {
                console.log('stepName:', response.stepName);
                console.log('isLastStep:', response.isLastStep);
                console.log('queueProcessId:', response.queueProcessId);
                console.log('full:', JSON.stringify(response));
            if (response.success && response.queueNumber) {
                $nowServing.text(response.queueNumber);
                $queueNumber.text(response.queueNumber);

                // Store workflow state from response
                currentQueueProcessId = response.queueProcessId || null;
                currentIsLastStep     = response.isLastStep !== false; // default true if not returned
                currentStepName       = response.stepName || '';
                currentStepOrder      = response.stepOrder || 0;

                if (currentStepName) {
                    const total = departmentSteps.length || response.totalSteps || 1;
                    showStepIndicator(currentStepName, currentStepOrder, total);
                    renderProgressBar(departmentSteps, currentStepOrder);
                } else {
                    hideStepIndicator();
                }

                updateActionButtons();
                fetchSkippedQueues();
                refreshWaitingCount();
                openModal();
            } else {
                $nowServing.text('---');
                $queueNumber.text('No Customer In Queue');
                hideStepIndicator();
                currentQueueProcessId = null;
                currentIsLastStep = true;
                updateActionButtons();
                refreshWaitingCount();
                openModal();
            }
        },
        error: function (err) { console.error(err); alert('Error calling next queue'); }
    });
}

// ─── COMPLETE & FORWARD ───────────────────────────────────
function completeAndForward() {
    if (!currentQueueProcessId) {
        endCurrentQueue();
        return;
    }

    $forwardBtn.prop('disabled', true)
                .find('span').text('⏳ Forwarding...');

    $.ajax({
        url: `/Terminal/CompleteStep`,
        type: 'POST',
        data: { queueProcessId: currentQueueProcessId },
        success: function (response) {
            // Queue forwarded — reset teller screen
            $nowServing.text('---');
            $queueNumber.text('---');
            currentQueueProcessId = null;
            currentIsLastStep     = true;
            currentStepName       = '';
            hideStepIndicator();
            updateActionButtons();
            fetchSkippedQueues();
            refreshWaitingCount();
        },
        error: function (err) {
            console.error(err);
            alert('Error forwarding queue to next step');
        },
        complete: function () {
            $forwardBtn.prop('disabled', false)
                        .find('span').text('✅ Done & Forward to Next Step');
        }
    });
}

// ─── CALL AGAIN ───────────────────────────────────────────
function callAgainQueue() {
    const terminalId = $terminalSelect.val();
    if (terminalId === '0') { alert('Please select a terminal first.'); return; }
    const nowServing = nowServingValue();
    $.ajax({
        url: '/Terminal/CallAgainQueue',
        type: 'POST',
        data: { terminalId, queueNumber: nowServing }
    });
}

// ─── END SERVICE ──────────────────────────────────────────
function endCurrentQueue() {
    const terminalId = $terminalSelect.val();
    if (terminalId === '0') { alert('Please select a terminal first.'); return; }
    if (nowServingValue() === '' || nowServingValue() === '---') {
        alert('No customer is currently being served.'); return;
    }

    const queueNumber = $queueNumber.text();
    $.ajax({
        url: '/Terminal/EndQueue',
        type: 'POST',
        data: { queueNumber, terminalId },
        success: function () {
            $nowServing.text('---');
            $queueNumber.text('---');
            currentQueueProcessId = null;
            currentIsLastStep     = true;
            hideStepIndicator();
            updateActionButtons();
            fetchSkippedQueues();
            refreshWaitingCount();
        },
        error: function (err) { console.error(err); alert('Error ending queue'); }
    });
}

// ─── SKIP ─────────────────────────────────────────────────
function skipQueue() {
    const terminalId  = $terminalSelect.val();
    const queueNumber = nowServingValue();
    if (terminalId === '0' || queueNumber === '---') { alert('No active queue to skip.'); return; }
    $.post('/Terminal/SkipQueue', { terminalId, queueNumber })
        .done(() => {
            $nowServing.text('---');
            $queueNumber.text('---');
            currentQueueProcessId = null;
            currentIsLastStep     = true;
            hideStepIndicator();
            updateActionButtons();
            fetchSkippedQueues();
        })
        .fail(() => alert('Failed to skip queue'));
}

// ─── HELPERS ──────────────────────────────────────────────
function formatTime(isoString) {
    if (!isoString) return '—';
    return new Date(isoString).toLocaleTimeString('en-PH', { hour: '2-digit', minute: '2-digit' });
}

// ─── MODAL ────────────────────────────────────────────────
function openModal()  { $queueModal.removeClass('hidden').addClass('flex'); }
function closeModal() { $queueModal.addClass('hidden').removeClass('flex'); }
function toggleSkipPanel() {
    $('#skipPanelExpanded').toggle();
    $('#skipPanelCollapsed').toggle();
}
function toggleUserDropdown() {
    event.stopPropagation();
    $('#userDropdown').toggleClass('show');
}
// ─── SIGNALR ──────────────────────────────────────────────
connection.on('ShowNowCalling', (queuingNumber, userId) => {
    const selectedTerminalId = $terminalSelect.val();
    if (@ViewBag.CurrentUserId === userId) {
        if (queuingNumber !== "No Customer In Queue") {
            $nowServing.text(queuingNumber);
            $queueNumber.text(queuingNumber);
            $terminalSelect.val(selectedTerminalId);
            updateActionButtons();
            fetchSkippedQueues();
            openModal();
        } else {
            $nowServing.text('---');
            $queueNumber.text(queuingNumber);
            $terminalSelect.val(selectedTerminalId);
            updateActionButtons();
            openModal();
        }
    }
});

connection.on("EndQueue", (terminalId, userId) => {
    if (@ViewBag.CurrentUserId == userId) {
        $nowServing.text('---');
        $queueNumber.text('---');
        hideStepIndicator();
        currentQueueProcessId = null;
        currentIsLastStep = true;
        updateActionButtons();
    }
});

connection.on("UpdateSkipQueueList", (userId) => {
    if (@ViewBag.CurrentUserId == userId) fetchSkippedQueues();
});

connection.on("UpdateTerminalNowCalling", (userId, queueNumber) => {
    if (@ViewBag.CurrentUserId == userId) $nowServing.text(queueNumber);
});

connection.on("QueueForwarded", (queueNo, departmentId) => {
    if (isBackOfficeTerminal) {
        refreshProcessingList();
    } else {
        refreshWaitingCount();
    }
});

// ─── SKIPPED QUEUES ───────────────────────────────────────
let skippedQueues = [];

function fetchSkippedQueues() {
    const currentUserId = '@ViewBag.CurrentUserId';
    if (currentUserId === '0') return;
    $.ajax({
        url: '/Terminal/GetAllSkippedQueueToday',
        type: 'GET',
        data: { userId: currentUserId },
        success: function (result) {
            if (!Array.isArray(result)) return;
            skippedQueues = result;
            renderSkipList();
            updateActionButtons();
        }
    });
}

function renderSkipList() {
    const list = $('#skipList');
    const isNotServing = nowServingValue() === '---';
    $('#skipCount, #skipCountCollapsed').text(skippedQueues.length);
    list.empty();
    if (!skippedQueues.length) {
        list.append('<li class="text-center text-gray-500 text-sm py-4">No skipped queues</li>');
        return;
    }
    skippedQueues.forEach((q, i) => {
        list.append(`
                    <li class="skip-item px-3 py-3 rounded-lg">
                        <div class="flex justify-between items-center mb-2">
                            <span class="text-lg font-bold" style="color:var(--pgh-maroon);">🎫 ${q.queueNo}</span>
                            <span class="text-xs font-semibold px-2 py-1 rounded" style="background:var(--pgh-gold);color:var(--pgh-maroon);">${q.terminalName}</span>
                        </div>
                        <div class="flex gap-2">
                            <button class="flex-1 px-3 py-2 text-sm font-semibold rounded-lg ${isNotServing ? '' : 'opacity-50 cursor-not-allowed'}"
                                style="background:var(--pgh-gold);color:var(--pgh-maroon);"
                                ${isNotServing ? `onclick="callSkippedQueue(${i})"` : 'disabled'}>📞 Call</button>
                            <button class="flex-1 px-3 py-2 text-sm font-semibold rounded-lg"
                                style="background:#dc2626;color:#fff;"
                                onclick="endSkippedQueue(${i})">❌ No Show</button>
                        </div>
                    </li>`);
    });
}

function callSkippedQueue(index) {
    const terminalId = $('#terminalSelect').val();
    if (terminalId === '0') { alert('Select terminal first'); return; }
    const queueNumber = skippedQueues[index].queueNo;
    skippedQueues.splice(index, 1);
    $('#nowServingTerminal, #queueNumber').text(queueNumber);
    updateActionButtons();
    renderSkipList();
    $.post('/Terminal/CallAgainQueue', { terminalId, queueNumber })
        .done(async () => {
            await restoreWorkflowState();
            updateActionButtons();
        })
        .fail(() => alert('Failed to recall skipped queue'));
}

function endSkippedQueue(index) {
    const terminalId = $('#terminalSelect').val();
    if (terminalId === '0') { alert('Select terminal first'); return; }
    const queueNumber = skippedQueues[index].queueNo;
    skippedQueues.splice(index, 1);
    renderSkipList();
    updateActionButtons();
    $.post('/Terminal/EndSkippedQueue', { terminalId, queueNumber })
        .fail(() => alert('Failed to end skipped queue'));
}