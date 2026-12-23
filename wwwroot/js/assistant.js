// Purpose: The help assistant's window on every page. Asks /Chatbot, shows the answer with its sources, and tells the
// server which page is open and which fields are refused. What people type into forms is never read or sent.
(function () {
    'use strict';
    const root = document.getElementById('medyxAssistant');
    if (!root) return;
    const full = root.dataset.full === 'true', fab = document.getElementById('medyxAssistantOpen'), token = root.dataset.token;
    const $ = s => root.querySelector(s), log = $('.ma-log'), input = $('textarea'), sendButton = $('.ma-send'), typing = $('.ma-typing'), language = $('.ma-language');
    const store = {
        get: k => { try { return sessionStorage.getItem('medyx-assistant-' + k); } catch { return null; } },
        set: (k, v) => { try { v === null ? sessionStorage.removeItem('medyx-assistant-' + k) : sessionStorage.setItem('medyx-assistant-' + k, v); } catch { /* storage is turned off */ } }
    };
    let session = store.get('session') || '', state = null, busy = null, lastQuestion = null, lastForm = null;

    // ── Text ──
    const el = (tag, attributes, ...children) => {
        const e = document.createElement(tag);
        for (const [k, v] of Object.entries(attributes || {})) k === 'onclick' ? e.addEventListener('click', v) : v !== null && v !== undefined && e.setAttribute(k, v);
        e.append(...children.filter(c => c !== null && c !== undefined));
        return e;
    };
    // Only bold text and lists are shown as such. Everything else stays text, so an answer can never bring in HTML.
    function inline(target, text) {
        text.split(/(\*\*[^*]+\*\*)/).forEach(part => target.append(/^\*\*[^*]+\*\*$/.test(part) ? el('strong', {}, part.slice(2, -2)) : part.replace(/`/g, '')));
        return target;
    }
    function format(text) {
        const box = el('div', { class: 'ma-text', dir: 'auto' });
        let list = null;
        for (const raw of text.split('\n')) {
            const line = raw.trim(), item = line.match(/^(\d+[.)]|[-*•])\s+(.*)$/);
            if (!line) continue;
            if (item) {
                const tag = /^\d/.test(item[1]) ? 'ol' : 'ul';
                if (!list || list.localName !== tag) { list = el(tag, tag === 'ol' ? { start: parseInt(item[1], 10) } : {}); box.append(list); }
                list.append(inline(el('li'), item[2]));
            } else { list = null; box.append(inline(el('p'), line.replace(/^#+\s*/, ''))); }
        }
        return box;
    }
    function add(who, ...content) {
        const entry = el('div', { class: 'ma-message ma-' + who }, el('span', { class: 'visually-hidden' }, who === 'user' ? 'You:' : 'Assistant:'), ...content);
        log.append(entry);
        log.scrollTop = who === 'user' ? log.scrollHeight : entry.offsetTop - log.offsetTop - 8;
        return entry;
    }
    const error = (message, ...more) => add('assistant', el('div', { class: 'ma-error', role: 'alert' }, message), ...more);

    // ── The page behind the window ──
    const labelOf = e => {
        const own = e.id && document.querySelector('label[for="' + CSS.escape(e.id) + '"]');
        const text = (own || e.closest('label') || e.parentElement?.querySelector('label'))?.textContent || e.getAttribute('aria-label') || e.placeholder || '';
        return text.replace(/\s+/g, ' ').replace(/[*:\s]+$/, '').trim().slice(0, 80);
    };
    const visible = e => e.offsetParent !== null && !root.contains(e);
    function problems() {
        if (full) return [];
        const found = [], forms = [...document.querySelectorAll('form')].filter(f => (f.getAttribute('method') || '').toLowerCase() === 'post' && !root.contains(f));
        for (const form of lastForm && forms.includes(lastForm) ? [lastForm] : forms) {
            for (const e of form.elements) {
                if (!e.willValidate || e.type === 'hidden') continue;
                // Most forms mark required fields for the page's own check, not with the browser's "required".
                const empty = e.dataset.valRequired !== undefined && !['checkbox', 'radio'].includes(e.type) && !e.value.trim();
                if (e.validity.valid && !empty) continue;
                const v = e.validity, name = labelOf(e);
                if (!name) continue;
                found.push(name + ': ' + (v.valueMissing || empty ? 'is empty' : v.rangeUnderflow ? 'is below the lowest allowed value (' + e.min + ')' : v.rangeOverflow ? 'is above the highest allowed value (' + e.max + ')'
                    : v.tooShort ? 'is too short' : v.tooLong ? 'is too long' : 'is not in the expected form') + (visible(e) ? '' : ' (in a part of the form that is folded or on another tab)'));
            }
        }
        // Messages of the server. Text in quotes may repeat what was typed, so it is left out.
        for (const e of document.querySelectorAll('.field-validation-error, .validation-summary-errors li, .alert-danger'))
            if (visible(e) && e.textContent.trim()) found.push(e.textContent.replace(/['"“‘][^'"”’]*['"”’]/g, '…').replace(/\s+/g, ' ').trim().slice(0, 160));
        return [...new Set(found)].slice(0, 12);
    }
    document.addEventListener('focusin', e => { const form = e.target.closest?.('form'); if (form && !root.contains(form)) lastForm = form; });

    function pointAt() {
        toggle(false);
        const hint = el('div', { class: 'ma-hint', role: 'status' }, 'Click the button or field you want explained. Esc cancels.');
        document.body.append(hint);
        document.documentElement.classList.add('ma-pointing');
        const stop = () => {
            document.removeEventListener('click', pick, true); document.removeEventListener('keydown', cancel, true);
            hint.remove(); document.documentElement.classList.remove('ma-pointing'); toggle(true);
        };
        const cancel = e => { if (e.key === 'Escape') { e.preventDefault(); e.stopPropagation(); stop(); } };
        const pick = e => {
            e.preventDefault(); e.stopPropagation();
            const t = e.target.closest('button,a,input,select,textarea,label,th') || e.target, field = t.matches('input:not([type=submit]):not([type=button]),select,textarea,label');
            const name = field ? (t.localName === 'label' ? t.textContent.replace(/[*:\s]+$/, '').trim() : labelOf(t)) : (t.innerText || t.value || t.title || t.getAttribute('aria-label') || '').replace(/\s+/g, ' ').trim();
            stop();
            if (name && name.length <= 80) ask(field ? 'What is the field "' + name + '" for?' : 'What does the button "' + name + '" do?', name);
            else add('assistant', format('That place has no name I can read. Please click directly on a button or a field.'));
        };
        // The click that started this must be over first.
        setTimeout(() => { document.addEventListener('click', pick, true); document.addEventListener('keydown', cancel, true); }, 0);
    }

    // ── Server ──
    async function call(url, data, signal) {
        const options = { headers: { 'X-Requested-With': 'XMLHttpRequest' }, signal, credentials: 'same-origin' };
        if (data) {
            const body = new FormData();
            body.append('__RequestVerificationToken', token);
            for (const [k, v] of Object.entries(data)) (Array.isArray(v) ? v : [v]).forEach(x => x !== null && x !== undefined && body.append(k, x));
            options.method = 'POST'; options.body = body;
        }
        const response = await fetch(url, options);
        if (response.redirected && /login/i.test(response.url)) throw new Error('You were signed out. Reload the page and sign in again.');
        const json = await response.json().catch(() => null);
        if (!response.ok || !json) {
            const message = json?.error || (response.status === 429 ? 'Too many questions at once. Wait a minute and try again.' : response.status === 400 ? 'The page was open for too long. Reload it and try again.' : 'The assistant did not answer.');
            throw Object.assign(new Error(message), { data: json });
        }
        return json;
    }
    const here = () => full ? '' : location.pathname;

    async function ask(question, target) {
        question = (question || '').trim();
        if (!question || busy) return;
        if (!state && !(await load())) return;
        if (state.consentNeeded) { showConsent(question); return; }
        lastQuestion = { question, target };
        $('.ma-start')?.remove();
        log.querySelectorAll('.ma-next').forEach(x => x.remove());
        add('user', el('div', { class: 'ma-text', dir: 'auto' }, question));
        input.value = ''; grow();
        busy = new AbortController(); typing.hidden = false; sendButton.disabled = true; log.setAttribute('aria-busy', 'true');
        const slow = setTimeout(() => { typing.querySelector('span').textContent = 'Still working on it…'; }, 8000), limit = setTimeout(() => busy?.abort(), 100000);
        try {
            const r = await call(root.dataset.ask, { Prompt: question, SessionId: session, LanguageCode: language?.value || 'en', PagePath: here(), PageTarget: target || '', PageProblems: problems() }, busy.signal);
            session = r.sessionId; store.set('session', session); answer(r);
        } catch (e) {
            if (e.data?.requiresConsent) { state = null; await load(); }
            else error(e.name === 'AbortError' ? 'This took too long and was stopped.' : e.message === 'Failed to fetch' ? 'The server cannot be reached. Check your connection.' : e.message,
                el('div', { class: 'ma-tools' }, el('button', { type: 'button', onclick: x => { x.target.closest('.ma-message').remove(); ask(lastQuestion.question, lastQuestion.target); } }, 'Try again')));
        } finally {
            clearTimeout(slow); clearTimeout(limit); busy = null; typing.hidden = true; typing.querySelector('span').textContent = 'Looking it up…'; sendButton.disabled = false; log.removeAttribute('aria-busy');
        }
    }

    function answer(r) {
        const parts = [format(r.answer)];
        if (r.sources.length) parts.push(el('div', { class: 'ma-sources' }, 'Source: ' + r.sources.map(s => s.sourceName).join(' · ')));
        const links = r.sources.filter(s => /^\/(?!\/)/.test(s.sourcePath || '') && s.sourcePath !== location.pathname);
        const open = [...new Map(links.map(s => [s.sourcePath, s])).values()].slice(0, 2);
        if (open.length) parts.push(el('div', { class: 'ma-links' }, ...open.map(s => el('a', { href: s.sourcePath }, 'Open the page' + (open.length > 1 ? ': ' + s.sourceName : '')))));
        const tools = el('div', { class: 'ma-tools' }, el('button', {
            type: 'button', title: 'Copy the answer', onclick: async e => { try { await navigator.clipboard.writeText(r.answer.replace(/\*\*/g, '')); e.target.textContent = 'Copied'; } catch { e.target.textContent = 'Copying is not possible here'; } }
        }, 'Copy'));
        if (state?.signedIn && r.messageId) {
            const rate = type => async e => {
                const row = e.target.closest('.ma-tools');
                try { await call(root.dataset.feedback, { SessionId: session, MessageId: r.messageId, FeedbackType: type }); row.querySelectorAll('.ma-rate').forEach(b => b.remove()); row.append(el('span', { role: 'status' }, 'Thank you.')); }
                catch (x) { row.append(el('span', { role: 'status' }, x.message)); }
            };
            tools.append(el('button', { type: 'button', class: 'ma-rate', onclick: rate('Helpful') }, 'Helpful'), el('button', { type: 'button', class: 'ma-rate', onclick: rate('NotHelpful') }, 'Not helpful'));
            if (state.canEscalate) tools.append(el('button', { type: 'button', class: r.escalationSuggested ? 'ma-strong' : null, onclick: e => askPerson(e.target, r.messageId) }, 'Ask a person'));
        }
        parts.push(tools);
        add('assistant', ...parts);
        if (r.suggestions.length) log.append(el('div', { class: 'ma-next ma-chips', 'aria-label': 'Questions to ask next' }, ...r.suggestions.map(chip)));
    }
    const chip = text => el('button', { type: 'button', class: 'ma-chip', onclick: () => ask(text) }, text);

    function askPerson(button, messageId) {
        const id = 'ma-reason-' + messageId, text = el('textarea', { id, rows: 3, maxlength: 1000 });
        text.value = lastQuestion?.question || '';
        const box = el('form', { class: 'ma-person' }, el('label', { for: id }, 'What do you need help with? Leave out patient names and details.'), text, el('button', { type: 'submit', class: 'ma-strong' }, 'Send to the support staff'));
        box.addEventListener('submit', async e => {
            e.preventDefault();
            if (!text.value.trim()) { text.focus(); return; }
            try {
                const r = await call(root.dataset.escalate, { SessionId: session, MessageId: messageId, Reason: text.value.trim(), EscalationType: 'Support' });
                box.replaceWith(el('p', { role: 'status' }, 'Sent. Your request has the number ' + r.escalationId + '.' + (r.targetContact ? ' Contact: ' + r.targetContact : '')));
            } catch (x) { box.querySelector('[role=alert]')?.remove(); box.append(el('p', { class: 'ma-error', role: 'alert' }, x.message)); }
        });
        button.closest('.ma-message').append(box); button.remove(); text.focus();
    }

    function showConsent(question) {
        log.replaceChildren();
        const box = el('div', { class: 'ma-start' }, format(state.terms));
        if (state.external) box.append(el('label', { class: 'ma-check' }, el('input', { type: 'checkbox' }), ' I agree that my questions are sent to the external provider.'));
        box.append(el('div', { class: 'ma-tools' }, el('button', {
            type: 'button', class: 'ma-strong', onclick: async e => {
                const tick = box.querySelector('input');
                if (tick && !tick.checked) { tick.focus(); return; }
                e.target.disabled = true;
                try {
                    await call(root.dataset.accept, { ConsentedToAiProcessing: true, ConsentedToDataRetention: true, ConsentedToThirdPartyProcessing: !!tick?.checked });
                    state = null; await load(); input.focus();
                    if (question) ask(question);
                } catch (x) { e.target.disabled = false; box.append(el('p', { class: 'ma-error', role: 'alert' }, x.message)); }
            }
        }, 'I agree, start'), el('button', { type: 'button', onclick: () => full ? history.back() : toggle(false) }, 'Not now')));
        log.append(box); log.scrollTop = 0;
    }
    function start() {
        log.replaceChildren(el('div', { class: 'ma-start' },
            format(state.signedIn ? 'What would you like to do? I explain pages, fields and steps in MedyxHMS.' : 'How can I help? I answer questions about signing in and about what the hospital has published here.'),
            el('p', { class: 'ma-note' }, 'No medical advice. I cannot see patient records: please do not enter names or details of patients.'),
            el('div', { class: 'ma-chips' }, ...state.suggestions.map(chip))));
    }

    async function load() {
        if (state) return true;
        try { state = await call(root.dataset.state + '?path=' + encodeURIComponent(here())); }
        catch (e) { log.replaceChildren(el('p', { class: 'ma-error', role: 'alert' }, e.message)); return false; }
        language.replaceChildren(...state.languages.map(l => el('option', { value: l.code }, l.name)));
        language.value = store.get('language') || state.defaultLanguage;
        if (language.selectedIndex < 0) language.selectedIndex = 0;
        language.hidden = state.languages.length < 2;
        $('.ma-history').hidden = $('.ma-delete').hidden = !state.signedIn || state.consentNeeded;
        if (state.consentNeeded) { showConsent(); return true; }
        if (session && state.signedIn && await openSession(session)) return true;
        start();
        return true;
    }
    async function openSession(id) {
        try {
            const r = await call(root.dataset.history + '?sessionId=' + encodeURIComponent(id));
            if (!r.messages.length) { session = ''; store.set('session', null); return false; }
            session = id; store.set('session', id); log.replaceChildren();
            r.messages.forEach(m => add(m.user ? 'user' : 'assistant', m.user ? el('div', { class: 'ma-text', dir: 'auto' }, m.content) : format(m.content)));
            const last = r.messages.filter(m => m.user).pop();
            if (last) lastQuestion = { question: last.content };
            log.scrollTop = log.scrollHeight;
            return true;
        } catch { return false; }
    }

    // ── Window ──
    function toggle(open) {
        if (full) return;
        root.hidden = !open; fab.hidden = open; fab.setAttribute('aria-expanded', open); store.set('open', open ? '1' : null);
        if (open) load().then(ok => ok && !state.consentNeeded && input.focus()); else fab.focus({ preventScroll: true });
    }
    const grow = () => { input.style.height = 'auto'; input.style.height = Math.min(input.scrollHeight + 2, 140) + 'px'; };
    fab?.addEventListener('click', () => toggle(true));
    document.querySelectorAll('[data-open-assistant]').forEach(b => b.addEventListener('click', e => { e.preventDefault(); toggle(true); }));
    $('.ma-close')?.addEventListener('click', () => toggle(false));
    $('.ma-size')?.addEventListener('click', e => { const large = root.classList.toggle('ma-large'); store.set('large', large ? '1' : null); e.currentTarget.setAttribute('aria-pressed', large); });
    if (store.get('large')) { root.classList.add('ma-large'); $('.ma-size')?.setAttribute('aria-pressed', 'true'); }
    $('.ma-new').addEventListener('click', async () => { if (busy) return; session = ''; store.set('session', null); state = null; if (await load() && !state.consentNeeded) input.focus(); });
    $('.ma-about')?.addEventListener('click', () => { if (state && !state.consentNeeded) ask('What can I do on this page?'); });
    $('.ma-point')?.addEventListener('click', () => { if (state && !state.consentNeeded) pointAt(); });
    language.addEventListener('change', () => store.set('language', language.value));
    $('.ma-history').addEventListener('click', async () => {
        try {
            const r = await call(root.dataset.sessions);
            log.replaceChildren(el('h3', {}, 'Earlier conversations'),
                r.sessions.length ? el('div', { class: 'ma-chips' }, ...r.sessions.map(s => el('button', { type: 'button', class: 'ma-chip', onclick: () => openSession(s.id) }, s.started + ' – ' + s.title))) : el('p', {}, 'There are none.'),
                el('div', { class: 'ma-tools' }, el('button', { type: 'button', onclick: async () => { if (!session || !(await openSession(session))) start(); } }, 'Back')));
        } catch (e) { error(e.message); }
    });
    $('.ma-delete').addEventListener('click', async () => {
        if (!confirm('Delete all your conversations with the assistant and withdraw your consent? This cannot be undone. Requests you sent to the support staff stay until they are dealt with.')) return;
        try { await call(root.dataset.forget, {}); session = ''; store.set('session', null); state = null; await load(); } catch (e) { error(e.message); }
    });
    $('.ma-ask').addEventListener('submit', e => { e.preventDefault(); ask(input.value); });
    input.addEventListener('keydown', e => { if (e.key === 'Enter' && !e.shiftKey && !e.isComposing) { e.preventDefault(); ask(input.value); } });
    input.addEventListener('input', grow);
    root.addEventListener('keydown', e => { if (e.key === 'Escape' && !full) { e.stopPropagation(); toggle(false); } });

    if (full) { if (root.dataset.session) session = root.dataset.session; load(); }
    else if (store.get('open')) { root.hidden = false; fab.hidden = true; fab.setAttribute('aria-expanded', 'true'); load(); }
})();
