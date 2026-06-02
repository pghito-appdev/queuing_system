let selectedTerminalTypeId = null;
let selectedTerminalTypeName = '';
let selectedTerminalTypePrefix = '';
let currentQueueNumber = '';

// ====================================
// NEW FUNCTION: Handle Queue After Generation
// ====================================
function handleQueueGeneration(queueNumber, serviceType, datetime) {
    console.log('Queue Generated:');
    console.log('- Queue Number:', queueNumber);
    console.log('- Service Type:', serviceType);
    console.log('- DateTime:', datetime);

    const queueHistory = JSON.parse(localStorage.getItem('queueHistory') || '[]');
    queueHistory.push({
        queueNumber: queueNumber,
        serviceType: serviceType,
        datetime: datetime,
        timestamp: new Date().toISOString()
    });

    if (queueHistory.length > 10) {
        queueHistory.shift();
    }

    localStorage.setItem('queueHistory', JSON.stringify(queueHistory));

    // printTicket(queueNumber, serviceType, datetime);
}

// function printTicket(queueNumber, serviceType, datetime) {
//     const now = datetime || new Date();
//     const dateStr = now.toLocaleDateString('en-PH', { year: 'numeric', month: 'long', day: 'numeric' });
//     const timeStr = now.toLocaleTimeString('en-PH', { hour: '2-digit', minute: '2-digit' });
//     const pageRule = '@' + 'page { size: 80mm auto; margin: 4mm; }';
//     const printContent = `<!DOCTYPE html>
//         <html>
//         <head>
//             <meta charset="UTF-8" />
//             <title>Queue Ticket</title>
//             <style>
//                 @@page { size: 80mm auto; margin: 4mm; }
//                 * { margin: 0; padding: 0; box-sizing: border-box; }
//                 body { font-family: Arial, sans-serif; color: #000; width: 72mm; }
//                 .header { display: flex; align-items: center; justify-content: space-between; padding-bottom: 8px; border-bottom: 1.5px solid #000; margin-bottom: 10px; }
//                 .logo { width: 40px; height: 40px; object-fit: contain; }
//                 .hospital-name { font-size: 9pt; font-weight: 700; text-align: center; flex: 1; padding: 0 6px; line-height: 1.3; }
//                 .divider-dashed { border: none; border-top: 1px dashed #999; margin: 8px 0; }
//                 .label { font-size: 6pt; font-weight: 700; letter-spacing: 2px; color: #555; text-align: center; margin-bottom: 3px; }
//                 .department-section { text-align: center; padding: 8px 0; }
//                 .department-name { font-size: 11pt; font-weight: 900; letter-spacing: 0.5px; }
//                 .queue-section { text-align: center; padding: 10px 0; }
//                 .queue-number { font-size: 42pt; font-weight: 900; letter-spacing: 2px; line-height: 1; }
//                 .service-type { font-size: 8pt; color: #444; text-align: center; margin-top: 4px; }
//                 .datetime { font-size: 8pt; font-weight: 700; text-align: center; margin: 8px 0; }
//                 .footer { font-size: 7pt; color: #555; text-align: center; padding-top: 8px; line-height: 1.6; }
//             </style>
//         </head>
//         <body>
//             <div class="header">
//                 <img src="${window.location.origin}/lib/image/UPLOGO.png" class="logo" alt="UP Seal" />
//                 <div class="hospital-name">UP – PHILIPPINE GENERAL HOSPITAL</div>
//                 <img src="${window.location.origin}/lib/image/pgh logo.png" class="logo" alt="PGH Logo" />
//             </div>
//             <div class="department-section">
//                 <div class="label">DEPARTMENT</div>
//                 <div class="department-name">${selectedTerminalTypeName.toUpperCase()}</div>
//             </div>
//             <hr class="divider-dashed" />
//             <div class="queue-section">
//                 <div class="label">QUEUE NUMBER</div>
//                 <div class="queue-number">${queueNumber}</div>
//                 <div class="service-type">${serviceType}</div>
//             </div>
//             <hr class="divider-dashed" />
//             <div class="datetime">${dateStr} — ${timeStr}</div>
//             <hr class="divider-dashed" />
//             <div class="footer">
//                 Please wait for your number to be called.<br />
//                 Keep this ticket with you at all times.
//             </div>
//         </body>
//         </html>`;

//     const printWindow = window.open('', '_blank', 'width=400,height=600');
//     printWindow.document.write(printContent);
//     printWindow.document.close();
//     printWindow.focus();
//     setTimeout(() => {
//         printWindow.print();
//         printWindow.close();
//     }, 300);
// }

// ─── BULK PRINT ───────────────────────────────────────────

function openBulkModal() {
    const modal = document.getElementById('bulkModal');
    modal.classList.remove('hidden');
    modal.classList.add('flex');
    setTimeout(() => {
        modal.classList.add('modal-backdrop-blur');
        const content = document.getElementById('bulkModalContent');
        content.style.transform = 'scale(0.9)';
        content.style.opacity = '0';
        content.style.transition = 'all 0.3s cubic-bezier(0.34, 1.56, 0.64, 1)';
        setTimeout(() => {
            content.style.transform = 'scale(1)';
            content.style.opacity = '1';
        }, 50);
    }, 10);
}

function closeBulkModal() {
    const modal = document.getElementById('bulkModal');
    const content = document.getElementById('bulkModalContent');
    content.style.transform = 'scale(0.9)';
    content.style.opacity = '0';
    modal.classList.remove('modal-backdrop-blur');
    setTimeout(() => {
        modal.classList.add('hidden');
        modal.classList.remove('flex');
    }, 300);
}

function setBulkCount(n) {
    document.getElementById('bulkCount').value = n;
    document.getElementById('bulkPreviewCount').textContent = n;
    syncBulkPresets(n);
}

function syncBulkPresets(val) {
    document.getElementById('bulkPreviewCount').textContent = val || 0;
    document.querySelectorAll('.bulk-preset').forEach(btn => {
        const isActive = parseInt(btn.dataset.count) === parseInt(val);
        btn.style.background = isActive ? 'var(--pgh-maroon-primary)' : 'rgba(95,3,4,0.08)';
        btn.style.color = isActive ? '#fff' : 'var(--pgh-maroon-primary)';
        btn.style.borderColor = isActive ? 'var(--pgh-maroon-primary)' : 'rgba(95,3,4,0.2)';
    });
}

async function generateAndPrintBulk() {
    const terminalTypeId = document.getElementById('bulkTerminalTypeId').value;
    const count = parseInt(document.getElementById('bulkCount').value);

    if (!count || count < 1 || count > 200) {
        alert('Please enter a count between 1 and 200');
        return;
    }

    const btn = document.getElementById('bulkGenerateBtn');
    const icon = document.getElementById('bulkBtnIcon');
    const text = document.getElementById('bulkBtnText');
    btn.disabled = true;
    btn.style.opacity = '0.6';
    icon.textContent = '⏳';
    text.textContent = ' Generating...';

    try {
        const res = await fetch('/GenerateNumber/GenerateBulk', {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
            body: `terminalTypeId=${terminalTypeId}&count=${count}`
        });

        if (!res.ok) {
            const err = await res.text();
            alert('Error: ' + err);
            return;
        }

        const data = await res.json();
        closeBulkModal();
        // printBulkNumbers(data.numbers, data.terminalTypeName);

    } catch (e) {
        console.error(e);
        alert('Failed to generate bulk numbers');
    } finally {
        btn.disabled = false;
        btn.style.opacity = '1';
        icon.textContent = '🖨️';
        text.textContent = ' Generate & Print';
    }
}

// function printBulkNumbers(numbers, terminalTypeName) {
//     const now = new Date();
//     const dateStr = now.toLocaleDateString('en-US', { weekday: 'long', year: 'numeric', month: 'long', day: 'numeric' });
//     const timeStr = now.toLocaleTimeString('en-US', { hour: '2-digit', minute: '2-digit' });

//     Build ticket HTML — 2 per row for A4
//     const tickets = numbers.map(n => `
//         <div class="ticket">
//             <div class="ticket-header">PGH Queuing System</div>
//             <div class="ticket-type">${terminalTypeName}</div>
//             <div class="ticket-number">${n}</div>
//             <div class="ticket-footer">
//                 <div>${dateStr}</div>
//                 <div>${timeStr}</div>
//                 <div>Please wait for your number to be called</div>
//             </div>
//         </div>
//     `).join('');

//     const printContent = `
//         <!DOCTYPE html>
//         <html>
//         <head>
//             <title>Bulk Queue Numbers</title>
//             <style>
//                 * { margin: 0; padding: 0; box-sizing: border-box; }
//                 body { font-family: Arial, sans-serif; background: #fff; }
//                 .grid {
//                     display: grid;
//                     grid-template-columns: repeat(2, 1fr);
//                     gap: 8px;
//                     padding: 12px;
//                 }
//                 .ticket {
//                     border: 2px solid #5F0304;
//                     border-radius: 8px;
//                     padding: 12px 8px;
//                     text-align: center;
//                     page-break-inside: avoid;
//                 }
//                 .ticket-header {
//                     font-size: 10px;
//                     font-weight: 700;
//                     color: #5F0304;
//                     text-transform: uppercase;
//                     letter-spacing: 1px;
//                     margin-bottom: 4px;
//                 }
//                 .ticket-type {
//                     font-size: 11px;
//                     font-weight: 600;
//                     color: #333;
//                     margin-bottom: 6px;
//                 }
//                 .ticket-number {
//                     font-size: 36px;
//                     font-weight: 900;
//                     color: #5F0304;
//                     letter-spacing: 2px;
//                     border: 2px solid #F2B02E;
//                     border-radius: 6px;
//                     padding: 6px 4px;
//                     background: rgba(242,176,46,0.1);
//                     margin-bottom: 6px;
//                 }
//                 .ticket-footer {
//                     font-size: 9px;
//                     color: #666;
//                     line-height: 1.5;
//                 }
//                 @media print {
//                     body { -webkit-print-color-adjust: exact; print-color-adjust: exact; }
//                 }
//             </style>
//         </head>
//         <body>
//             <div class="grid">${tickets}</div>
//         </body>
//         </html>
//     `;

//     const win = window.open('', '', 'height=800,width=700');
//     win.document.write(printContent);
//     win.document.close();
//     win.focus();
//     setTimeout(() => { win.print(); win.close(); }, 400);
// }

// Close bulk modal on backdrop click
document.getElementById('bulkModal')?.addEventListener('click', function (e) {
    if (e.target === this) closeBulkModal();
});

function openSelectionModal() {
    const modal = document.getElementById('selectionModal');
    modal.classList.remove('hidden');
    modal.classList.add('flex');

    setTimeout(() => {
        modal.classList.add('modal-backdrop-blur');
        const content = document.getElementById('selectionModalContent');
        content.style.transform = 'scale(0.9)';
        content.style.opacity = '0';
        content.style.transition = 'all 0.3s cubic-bezier(0.34, 1.56, 0.64, 1)';

        setTimeout(() => {
            content.style.transform = 'scale(1)';
            content.style.opacity = '1';
        }, 50);
    }, 10);
}

function closeSelectionModal() {
    const modal = document.getElementById('selectionModal');
    const content = document.getElementById('selectionModalContent');

    content.style.transform = 'scale(0.9)';
    content.style.opacity = '0';
    modal.classList.remove('modal-backdrop-blur');

    setTimeout(() => {
        modal.classList.add('hidden');
        modal.classList.remove('flex');

        // Reset selection
        document.querySelectorAll('.terminal-card').forEach(card => {
            card.classList.remove('selected');
        });
        document.getElementById('selectedTypeDisplay').classList.add('hidden');
        document.getElementById('confirmBtn').disabled = true;
        document.getElementById('confirmBtn').style.opacity = '0.5';
        document.getElementById('confirmBtn').style.cursor = 'not-allowed';
        selectedTerminalTypeId = null;
    }, 300);
}

function selectTerminalType(id, name, prefix) {
    // Remove previous selection
    document.querySelectorAll('.terminal-card').forEach(card => {
        card.classList.remove('selected');
    });

    // Add selected class
    const selectedCard = document.querySelector(`[data-terminal-id="${id}"]`);
    selectedCard.classList.add('selected');

    // Update selection
    selectedTerminalTypeId = id;
    selectedTerminalTypeName = name;
    selectedTerminalTypePrefix = prefix;

    // Show selected display
    document.getElementById('selectedTypeName').textContent = `${name} (${prefix})`;
    document.getElementById('selectedTypeDisplay').classList.remove('hidden');

    // Enable confirm button
    const confirmBtn = document.getElementById('confirmBtn');
    confirmBtn.disabled = false;
    confirmBtn.style.opacity = '1';
    confirmBtn.style.cursor = 'pointer';
    confirmBtn.onmouseover = function () {
        this.style.background = '#f5c85c';
        this.style.transform = 'translateY(-2px)';
    };
    confirmBtn.onmouseout = function () {
        this.style.background = 'var(--pgh-gold)';
        this.style.transform = 'translateY(0)';
    };
}

async function confirmAndGenerate() {
    if (!selectedTerminalTypeId) {
        alert('⚠️ Please select a service type');
        return;
    }

    const confirmBtn = document.getElementById('confirmBtn');
    const btnIcon = document.getElementById('confirmBtnIcon');
    const btnText = document.getElementById('confirmBtnText');

    // Disable button and show loading
    confirmBtn.disabled = true;
    confirmBtn.style.opacity = '0.6';
    confirmBtn.style.cursor = 'not-allowed';
    btnIcon.textContent = '⏳';
    btnText.textContent = 'Generating...';

    try {
        const response = await fetch(`/GenerateNumber/GenerateNumber?terminalTypeId=${selectedTerminalTypeId}&department=${currentDepartment}`);
        const queueNumber = await response.text();

        if (queueNumber.startsWith('ERROR')) {
            alert(queueNumber);
            return;
        }

        currentQueueNumber = queueNumber;

        // Get current datetime
        const generatedDateTime = new Date();

        // ====================================
        // CALL THE NEW FUNCTION HERE
        // ====================================
        handleQueueGeneration(
            queueNumber,
            `${selectedTerminalTypeName} (${selectedTerminalTypePrefix})`,
            generatedDateTime
        );

        // Close selection modal
        closeSelectionModal();

        // Show success modal after a brief delay
        setTimeout(() => {
            showSuccessModal(queueNumber, generatedDateTime);
            // createConfetti();
        }, 400);

    } catch (error) {
        console.error('Error:', error);
        alert('❌ Failed to generate queue number. Please try again.');
    } finally {
        // Reset button
        confirmBtn.disabled = false;
        confirmBtn.style.opacity = '1';
        confirmBtn.style.cursor = 'pointer';
        btnIcon.textContent = '🎟️';
        btnText.textContent = 'Confirm & Generate';
    }
}

function showSuccessModal(queueNumber, generatedDateTime) {
    const modal = document.getElementById('successModal');
    const queueNumberDisplay = document.getElementById('queueNumber');
    const successTerminalType = document.getElementById('successTerminalType');
    const generatedDate = document.getElementById('generatedDate');
    const generatedTime = document.getElementById('generatedTime');

    const now = generatedDateTime || new Date();

    // Update content
    queueNumberDisplay.textContent = queueNumber;
    successTerminalType.textContent = `${selectedTerminalTypeName} (${selectedTerminalTypePrefix})`;
    generatedDate.textContent = now.toLocaleDateString('en-US', {
        weekday: 'long',
        year: 'numeric',
        month: 'long',
        day: 'numeric'
    });
    generatedTime.textContent = now.toLocaleTimeString('en-US', {
        hour: '2-digit',
        minute: '2-digit',
        second: '2-digit'
    });

    // Show modal
    modal.classList.remove('hidden');
    modal.classList.add('flex');

    setTimeout(() => {
        modal.classList.add('modal-backdrop-blur');
        const content = document.getElementById('successModalContent');
        content.style.transform = 'scale(0.8)';
        content.style.opacity = '0';
        content.style.transition = 'all 0.4s cubic-bezier(0.34, 1.56, 0.64, 1)';

        setTimeout(() => {
            content.style.transform = 'scale(1)';
            content.style.opacity = '1';
        }, 50);
    }, 10);
}

function closeSuccessModal() {
    const modal = document.getElementById('successModal');
    const content = document.getElementById('successModalContent');

    content.style.transform = 'scale(0.8)';
    content.style.opacity = '0';
    modal.classList.remove('modal-backdrop-blur');

    setTimeout(() => {
        modal.classList.add('hidden');
        modal.classList.remove('flex');
    }, 300);
}

// function printNumber() {
//     const now = new Date();
//     const printContent = `
//                 <html>
//                 <head>
//                     <title>Queue Number</title>
//                     <style>
//                         body {
//                             font-family: Arial, sans-serif;
//                             text-align: center;
//                             padding: 40px;
//                         }
//                         .queue-number {
//                             font-size: 72px;
//                             font-weight: bold;
//                             color: #5F0304;
//                             margin: 30px 0;
//                             padding: 20px;
//                             border: 4px solid #F2B02E;
//                             display: inline-block;
//                         }
//                         .info {
//                             font-size: 18px;
//                             margin: 10px 0;
//                         }
//                     </style>
//                 </head>
//                 <body>
//                     <h1>Queuing System</h1>
//                     <div class="queue-number">${currentQueueNumber}</div>
//                     <div class="info"><strong>Service Type:</strong> ${selectedTerminalTypeName}</div>
//                     <div class="info"><strong>Code:</strong> ${selectedTerminalTypePrefix}</div>
//                     <div class="info"><strong>Date:</strong> ${now.toLocaleDateString()}</div>
//                     <div class="info"><strong>Time:</strong> ${now.toLocaleTimeString()}</div>
//                     <p>Please wait for your number to be called</p>
//                 </body>
//                 </html>
//             `;

//     const printWindow = window.open('', '', 'height=600,width=800');
//     printWindow.document.write(printContent);
//     printWindow.document.close();
//     printWindow.focus();
//     setTimeout(() => {
//         printWindow.print();
//         printWindow.close();
//     }, 250);
// }

function createConfetti() {
    const colors = ['#F2B02E', '#5F0304', '#ffffff'];
    const confettiCount = 30;

    for (let i = 0; i < confettiCount; i++) {
        setTimeout(() => {
            const confetti = document.createElement('div');
            confetti.className = 'confetti';
            confetti.style.left = Math.random() * window.innerWidth + 'px';
            confetti.style.background = colors[Math.floor(Math.random() * colors.length)];
            confetti.style.animationDelay = Math.random() * 0.3 + 's';
            document.body.appendChild(confetti);

            setTimeout(() => confetti.remove(), 3000);
        }, i * 50);
    }
}

// Close modals on backdrop click
document.getElementById('selectionModal')?.addEventListener('click', function (e) {
    if (e.target === this) {
        closeSelectionModal();
    }
});

document.getElementById('successModal')?.addEventListener('click', function (e) {
    if (e.target === this) {
        closeSuccessModal();
    }
});

// Keyboard shortcuts
document.addEventListener('keydown', function (e) {
    if (e.key === 'Escape') {
        closeSelectionModal();
        closeSuccessModal();
    }
});