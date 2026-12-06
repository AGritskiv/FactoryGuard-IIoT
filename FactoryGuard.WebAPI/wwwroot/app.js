let simInterval = null;
let hubConnection = null;

async function initHmiHub() {
    hubConnection = new signalR.HubConnectionBuilder()
        .withUrl('/hubs/hmi')
        .withAutomaticReconnect()
        .build();

    hubConnection.on('PlcTelemetryUpdated', function(data) {
        updateGauges(data.reading);
        prependTelemetryRow(data.reading);
        if (data.incident) prependIncidentCard(data.incident);
    });

    hubConnection.on('IncidentAcknowledged', function() {
        loadInitialDashboard();
    });

    await hubConnection.start();
}

function updateGauges(r) {
    if (!r) return;
    document.getElementById('valTemp').textContent = r.temperatureC.toFixed(1) + ' °C';
    document.getElementById('valVib').textContent = r.vibrationMmS.toFixed(2) + ' mm/s';
    document.getElementById('valRpm').textContent = r.motorRpm + ' RPM';
    document.getElementById('valPress').textContent = r.pressureBar.toFixed(2) + ' bar';

    const healthEl = document.getElementById('valHealth');
    healthEl.textContent = r.healthScore.toFixed(1) + '%';
    healthEl.className = 'text-2xl font-bold mt-1 ' + (r.isAnomaly ? 'text-red-400' : 'text-emerald-400');

    const badge = document.getElementById('plcStatusBadge');
    if (r.isAnomaly) {
        badge.textContent = 'PLC-S7-1500: ALARM';
        badge.className = 'px-3 py-1 rounded-full bg-red-950 text-red-300 border border-red-700 font-semibold animate-pulse';
    } else {
        badge.textContent = 'PLC-S7-1500: NOMINAL';
        badge.className = 'px-3 py-1 rounded-full bg-emerald-950 text-emerald-300 border border-emerald-700 font-semibold';
    }
}

function prependTelemetryRow(r) {
    const log = document.getElementById('telemetryLog');
    const rowColor = r.isAnomaly ? 'bg-red-950/60 border-red-800 text-red-200' : 'bg-slate-950 border-slate-800 text-slate-300';
    const html = '<div class="p-2.5 rounded border ' + rowColor + ' flex justify-between">' +
        '<span>[' + new Date(r.recordedAt).toLocaleTimeString() + '] ' + r.plcNodeId + '</span>' +
        '<span>T:' + r.temperatureC + 'C | V:' + r.vibrationMmS + 'mm/s | ' + r.motorRpm + 'RPM | Health:' + r.healthScore + '%</span>' +
        '</div>';
    log.insertAdjacentHTML('afterbegin', html);
}

function prependIncidentCard(inc) {
    const list = document.getElementById('incidentsList');
    const ackBtn = inc.acknowledged
        ? '<span class="text-xs text-emerald-400 font-semibold">Acknowledged</span>'
        : '<button onclick="ackIncident(\'' + inc.id + '\')" class="text-xs bg-amber-600 hover:bg-amber-500 text-slate-950 font-semibold px-2.5 py-1 rounded">Acknowledge</button>';
    const html = '<div class="bg-slate-950 border border-red-900/80 rounded-xl p-4 space-y-2">' +
        '<div class="flex justify-between items-center">' +
        '<span class="text-xs font-bold uppercase text-red-400">' + inc.severity + ' &bull; ' + inc.plcNodeId + '</span>' +
        ackBtn + '</div>' +
        '<div class="text-xs font-mono text-slate-400">' + inc.telemetrySnapshot + '</div>' +
        '<div class="text-xs text-slate-200 bg-slate-900 p-2.5 rounded border border-slate-800">' + inc.aiActionPlan + '</div>' +
        '</div>';
    list.insertAdjacentHTML('afterbegin', html);
}

async function sendPlcPulse(injectFault) {
    const payload = injectFault ? {
        plcNodeId: 'PLC-S7-1500-LINE1',
        temperatureC: 94.5 + Math.random() * 5,
        vibrationMmS: 7.8 + Math.random() * 1.5,
        motorRpm: 1620,
        pressureBar: 4.1
    } : {
        plcNodeId: 'PLC-S7-1500-LINE1',
        temperatureC: 60.0 + Math.random() * 5,
        vibrationMmS: 2.1 + Math.random() * 0.6,
        motorRpm: 1475 + Math.floor(Math.random() * 20),
        pressureBar: 6.1 + Math.random() * 0.3
    };

    await fetch('/api/Telemetry/ingest', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload)
    });
}

function toggleSimulator() {
    const btn = document.getElementById('simBtn');
    if (simInterval) {
        clearInterval(simInterval);
        simInterval = null;
btn.textContent = 'Start Auto-PLC Stream';
btn.className = 'bg-slate-800 hover:bg-slate-700 border border-slate-700 px-3 py-1.5 rounded-lg font-medium';
} else {
sendPlcPulse(false);
simInterval = setInterval(function() { sendPlcPulse(false); }, 3000);
btn.textContent = 'Stop Auto-PLC Stream';
btn.className = 'bg-amber-600 text-slate-950 px-3 py-1.5 rounded-lg font-semibold';
}
}
async function ackIncident(id) {
await fetch('/api/Telemetry/incidents/' + id + '/ack', { method: 'PATCH' });
}
async function loadInitialDashboard() {
const res = await fetch('/api/Telemetry/dashboard');
const data = await res.json();
document.getElementById('telemetryLog').innerHTML = '';
document.getElementById('incidentsList').innerHTML = '';
data.recentReadings.slice().reverse().forEach(prependTelemetryRow);
if (data.recentReadings.length > 0) updateGauges(data.recentReadings[0]);
data.incidents.slice().reverse().forEach(prependIncidentCard);
}
initHmiHub();
loadInitialDashboard();

