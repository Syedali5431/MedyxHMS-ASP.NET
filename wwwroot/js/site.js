// What buttons do, without script inside the HTML: the security policy refuses scripts that are not part of the page.
//   data-confirm="Sure?"            asks first (on a button, link or form)
//   data-do="print|close|reload|back|submit|click"   (click: data-target="#id")
//   data-set="#field" data-value="x"  fills a field before the form is sent
//   data-busy="Working…"            switches the button of a form off while it is sent
//   data-call="name" data-args="a|$id|$value"   calls a function of the page; $id reads data-id, $value the value
//   data-on="change"                for data-do and data-call on lists and fields (otherwise: click)
(function () {
    'use strict';
    const stop = e => { e.preventDefault(); e.stopImmediatePropagation(); };

    function run(el, e) {
        if (el.dataset.set) { const field = document.querySelector(el.dataset.set); if (field) field.value = el.dataset.value; }
        if (el.dataset.confirm && el.tagName !== 'FORM' && !window.confirm(el.dataset.confirm)) return stop(e);
        for (const name of (el.dataset.call || '').split(' ').filter(Boolean)) {
            const action = window[name];
            // Only functions that the page itself has written, never one of the browser.
            if (typeof action !== 'function' || /\[native code\]/.test(Function.prototype.toString.call(action))) continue;
            const args = 'args' in el.dataset ? el.dataset.args.split('|').map(a => a === '$value' ? el.value : a[0] === '$' ? el.dataset[a.slice(1)] : /^-?\d{1,15}$/.test(a) ? Number(a) : a) : [];
            action.apply(el, args);
        }
        switch (el.dataset.do) {
            case 'print': window.print(); break;
            case 'close': window.close(); break;
            case 'reload': window.location.reload(); break;
            case 'back': window.history.back(); break;
            case 'submit': el.form && el.form.submit(); break;
            case 'click': document.querySelector(el.dataset.target)?.click(); break;
        }
    }

    const find = e => e.target.closest && e.target.closest('[data-confirm], [data-do], [data-call], [data-set]');
    document.addEventListener('click', e => { const el = find(e); if (el && el.tagName !== 'FORM' && !el.dataset.on && !el.disabled) run(el, e); }, true);
    document.addEventListener('change', e => { const el = find(e); if (el && el.dataset.on === 'change') run(el, e); });
    document.addEventListener('submit', e => {
        const form = e.target;
        if (form.dataset.confirm && !window.confirm(form.dataset.confirm)) return stop(e);
        if (form.dataset.busy) { const button = form.querySelector('button'); if (button) { button.disabled = true; button.innerText = form.dataset.busy; } }
    }, true);

    // The question for new notices tells the server whether the person did something since the last one. Without activity the
    // sign-in ends after the time set by the hospital; the page then leaves for the sign-in, so that no record stays on the screen.
    let active = false;
    for (const kind of ['keydown', 'pointerdown', 'wheel', 'touchmove']) window.addEventListener(kind, () => { active = true; }, { passive: true, capture: true });
    window.medyxNotices = login => {
        const headers = { 'X-Requested-With': 'XMLHttpRequest' }; if (active) headers['X-User-Active'] = '1'; active = false;
        return fetch('/Notifications/UnreadCount', { headers }).then(r => { if (r.status === 401 || (r.redirected && /\/Login/i.test(r.url))) location.href = login; return r; });
    };

    // A second click never sends the same form twice. Listens on the window, so that checks of the page that stop the form come first.
    const free = form => { delete form.dataset.sent; form.querySelectorAll('[data-waits]').forEach(b => { b.classList.remove('disabled'); delete b.dataset.waits; }); };
    window.addEventListener('submit', e => {
        const form = e.target;
        // getAttribute: in a form with a field called "method", form.method is that field.
        if ((form.getAttribute('method') || '').toLowerCase() !== 'post' || e.defaultPrevented) return;
        if (form.dataset.sent) return e.preventDefault();
        form.dataset.sent = '1';
        form.querySelectorAll('button[type=submit]:not(.disabled), button:not([type]):not(.disabled)').forEach(b => { b.classList.add('disabled'); b.dataset.waits = '1'; });
        setTimeout(() => free(form), 8000);
    });
    window.addEventListener('pageshow', e => { if (e.persisted) document.querySelectorAll('form[data-sent]').forEach(free); });

    // Wide tables that scroll can also be reached and scrolled with the keyboard.
    function reachable() {
        for (const box of document.querySelectorAll('.table-responsive, .overflow-auto')) {
            if (box.scrollWidth > box.clientWidth + 1 || box.scrollHeight > box.clientHeight + 1) { if (!box.hasAttribute('tabindex')) { box.tabIndex = 0; if (!box.hasAttribute('role')) { box.setAttribute('role', 'region'); box.setAttribute('aria-label', 'Table, scroll to see more'); } } }
        }
    }
    window.addEventListener('load', reachable); window.addEventListener('resize', reachable);

    // Forms offer the newest 100 patients. When there are more, a search box above the list finds all others.
    for (const list of document.querySelectorAll('select[data-patient-list]')) {
        if (list.options.length < 100) continue;
        const box = document.createElement('input'), first = [...list.options].map(o => o.cloneNode(true)), note = document.createElement('div');
        box.type = 'search'; box.className = 'form-control mb-1'; box.placeholder = 'Search all patients: name, number or phone'; box.setAttribute('aria-label', 'Search all patients by name, number or phone'); box.autocomplete = 'off';
        note.className = 'form-text'; note.setAttribute('role', 'status'); note.textContent = 'The list shows the newest patients.';
        list.before(box); list.after(note); let timer, asked = 0;
        box.addEventListener('keydown', e => { if (e.key === 'Enter') e.preventDefault(); });
        box.addEventListener('input', () => {
            clearTimeout(timer); timer = setTimeout(async () => {
                const q = box.value.trim(), mine = ++asked;
                const show = (options, text) => { list.replaceChildren(...options); note.textContent = text; list.dispatchEvent(new Event('change', { bubbles: true })); };
                if (q.length < 2) { show(first.map(o => o.cloneNode(true)), 'The list shows the newest patients.'); return; }
                try {
                    const reply = await fetch('/PatientLookup?q=' + encodeURIComponent(q)); if (!reply.ok) throw new Error(reply.status);
                    const found = await reply.json(); if (mine !== asked) return;
                    const options = found.map(p => new Option(p.text + ' - ' + p.detail, p.id)); if (first[0] && !(Number(first[0].value) > 0)) options.unshift(first[0].cloneNode(true));
                    if (found.length === 1) options[options.length - 1].selected = true;
                    show(options, found.length === 0 ? 'No patient found.' : found.length === 15 ? 'The first 15 patients. Type more to narrow the search.' : found.length + (found.length === 1 ? ' patient found.' : ' patients found.'));
                } catch { if (mine === asked) note.textContent = 'The search did not work. Please try again.'; }
            }, 250);
        });
    }
})();
