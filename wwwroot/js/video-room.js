// The video room. The two browsers talk to each other directly (WebRTC); the server only passes on the messages with
// which they find each other. The doctor's side always makes the offer, the patient's side answers.
(async function () {
    const room = document.getElementById('room'), $ = id => document.getElementById(id);
    const { id, role, path, back } = room.dataset, doctor = role === 'clinician';
    const token = room.querySelector('[name=__RequestVerificationToken]').value;
    let stream = null, pc = null, call = 0, after = -1, servers = [], admitted = false, over = false, tries = 0, connected = false, timer = null, missed = 0, wake = null;

    const say = (text, kind) => { const s = $('status'); if (s.textContent !== text) s.textContent = text; s.className = kind || ''; };
    const post = (action, fields) => fetch(`${path}/${action}`, { method: 'POST', body: new URLSearchParams({ id, ...fields, __RequestVerificationToken: token }), redirect: 'manual' });
    const signal = message => post('Signal', { data: JSON.stringify(message) });

    // ── Camera and microphone ──
    async function openDevices() {
        if (!navigator.mediaDevices) { say('This browser cannot use the camera here. Open the page over https in a current browser.', 'bad'); return false; }
        for (const wish of [{ audio: { echoCancellation: true }, video: { width: { ideal: 1280 } } }, { audio: true }]) {
            try { stream = await navigator.mediaDevices.getUserMedia(wish); break; } catch (e) { stream = null; }
        }
        if (!stream) { say('Camera and microphone are blocked or missing. Allow them for this page in the browser and press "Connect again".', 'bad'); $('again').hidden = false; return false; }
        $('own').srcObject = stream;
        if (!stream.getVideoTracks().length) { $('cam').disabled = true; $('cam').textContent = 'No camera'; $('own').hidden = true; }
        return true;
    }
    function toggle(button, kind, on, off) {
        button.addEventListener('click', () => {
            const tracks = stream ? (kind === 'audio' ? stream.getAudioTracks() : stream.getVideoTracks()) : [];
            if (!tracks.length) return;
            const enable = !tracks[0].enabled; tracks.forEach(t => t.enabled = enable);
            button.setAttribute('aria-pressed', String(!enable)); button.textContent = enable ? on : off;
        });
    }
    toggle($('mic'), 'audio', 'Mute microphone', 'Microphone is off');
    toggle($('cam'), 'video', 'Turn camera off', 'Camera is off');

    // ── The call ──
    function fresh(number) {
        if (pc) { pc.onconnectionstatechange = pc.ontrack = null; pc.close(); }
        call = number; connected = false;
        const mine = pc = new RTCPeerConnection({ iceServers: servers });
        stream.getTracks().forEach(t => mine.addTrack(t, stream));
        mine.ontrack = e => { $('other').srcObject = e.streams[0]; };
        mine.onconnectionstatechange = () => {
            if (mine !== pc || over) return;
            if (mine.connectionState === 'connected') { connected = true; tries = 0; $('again').hidden = true; say('Connected', 'good'); keepAwake(); }
            else if (mine.connectionState === 'disconnected') say('The connection is interrupted. Please wait…', 'bad');
            else if (mine.connectionState === 'failed') { post('Problem'); connected = false; retry(); }
        };
        return mine;
    }
    // All addresses are collected before sending, so one offer and one answer are enough.
    const collected = p => new Promise(done => { if (p.iceGatheringState === 'complete') return done(); const t = setTimeout(done, 2500); p.addEventListener('icegatheringstatechange', () => { if (p.iceGatheringState === 'complete') { clearTimeout(t); done(); } }); });
    async function offer() {
        const p = fresh(Date.now());
        await p.setLocalDescription(await p.createOffer());
        await collected(p);
        if (p === pc) await signal({ t: 'offer', call, sdp: p.localDescription.sdp });
    }
    function retry() {
        if (over) return;
        if (++tries > 4) { say('The connection could not be restored. Check your network and press "Connect again".', 'bad'); $('again').hidden = false; return; }
        say('Connecting again…', 'bad');
        setTimeout(() => { if (!connected && !over) begin(); }, 1500 * tries);
    }
    const begin = () => doctor ? signal({ t: 'hello' }) : signal({ t: 'ready' });
    async function receive(m) {
        if (doctor && m.t === 'ready') return offer();
        if (doctor && m.t === 'answer' && m.call === call && pc.signalingState === 'have-local-offer') return pc.setRemoteDescription({ type: 'answer', sdp: m.sdp });
        if (!doctor && m.t === 'hello') return signal({ t: 'ready' });
        if (!doctor && m.t === 'offer') {
            const p = fresh(m.call);
            await p.setRemoteDescription({ type: 'offer', sdp: m.sdp });
            await p.setLocalDescription(await p.createAnswer());
            await collected(p);
            if (p === pc) await signal({ t: 'answer', call: m.call, sdp: p.localDescription.sdp });
        }
    }
    $('again').addEventListener('click', async () => { tries = 0; $('again').hidden = true; if (!stream && !await openDevices()) return; if (admitted) { say('Connecting…'); begin(); } if (!timer) poll(); });
    async function keepAwake() { try { wake = wake || await navigator.wakeLock?.request('screen'); } catch { /* not important */ } }

    // ── What the server knows ──
    async function poll() {
        clearTimeout(timer);
        try {
            const reply = await post('Poll', { after });
            if (reply.status === 429) { timer = setTimeout(poll, 10000); return; }
            // A redirect leads to the sign-in page: the session is over.
            if (reply.type === 'opaqueredirect' || [400, 401, 403, 404].includes(reply.status)) return finish('You are signed out. Sign in again to go on.');
            if (!reply.ok) throw new Error();
            const s = await reply.json();
            missed = 0;
            if (s.state !== 'open') return finish({ ended: 'The video consultation has ended.', cancelled: 'The video consultation was cancelled.' }[s.state] || 'The time of this video consultation is over.');
            const joined = s.admitted && !admitted;
            admitted = s.admitted;
            const starting = after < 0; after = s.last;
            if (doctor) { $('admit').hidden = admitted || !s.otherIsHere; $('extend').hidden = !admitted || s.minutesLeft > 10; }
            if (!admitted) say(doctor ? (s.otherIsHere ? 'The patient is in the waiting room.' : 'The patient is not here yet. You can wait on this page.') : 'You are in the waiting room. The doctor will let you in.');
            else if (joined || starting) { say('Connecting…'); await begin(); }
            else if (!connected && !s.otherIsHere) say(doctor ? 'The patient is not in the room at the moment.' : 'The doctor is not in the room at the moment. Please wait.');
            else if (connected && doctor && s.minutesLeft <= 5) say(`Connected. The room closes in ${s.minutesLeft} minutes.`, 'good');
            for (const m of s.messages) { try { await receive(JSON.parse(m)); } catch (e) { console.warn('message skipped', e.name); } }
        } catch {
            if (!connected && ++missed > 2) say('The server does not answer. Trying again…', 'bad');
        }
        if (!over) timer = setTimeout(poll, connected ? 4000 : 1500);
    }
    function finish(text) {
        over = true; clearTimeout(timer); pc?.close(); stream?.getTracks().forEach(t => t.stop());
        $('controls').querySelectorAll('button').forEach(b => b.hidden = true);
        say(text); const a = document.createElement('a'); a.href = back; a.textContent = ' Go on'; a.style.color = '#fff'; $('status').append(a);
    }

    if (doctor) {
        const act = async (button, action) => { button.disabled = true; const r = await post(action); button.disabled = false; if (r.ok) { button.hidden = true; poll(); } else say((await r.json().catch(() => ({}))).message || 'This did not work. Try again.', 'bad'); };
        $('admit').addEventListener('click', () => act($('admit'), 'Admit'));
        $('extend').addEventListener('click', () => act($('extend'), 'Extend'));
        $('finish').addEventListener('click', () => $('end').showModal());
        $('stay').addEventListener('click', () => $('end').close());
    } else $('leave').addEventListener('click', async () => { over = true; await post('Leave').catch(() => { }); location.href = back; });
    addEventListener('pagehide', () => { stream?.getTracks().forEach(t => t.stop()); pc?.close(); });

    if (!await openDevices()) return;
    try { servers = await (await fetch(`${path}/Servers/${id}`)).json(); } catch { /* direct connection only */ }
    poll();
})();
