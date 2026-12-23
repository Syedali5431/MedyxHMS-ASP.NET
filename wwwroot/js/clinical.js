// Clinical pages: patient picker, keeping the open tab, and protection against double submission.
(function () {
    'use strict';

    // Patient picker: type at least two letters, then choose with mouse or keyboard.
    document.querySelectorAll('[data-patient-picker]').forEach(function (box) {
        var text = box.querySelector('input[type=text]'), id = box.querySelector('input[type=hidden]'), list = null, timer = null, sequence = 0;
        function close() { if (list) { list.remove(); list = null; } text.setAttribute('aria-expanded', 'false'); }
        function choose(item) { id.value = item.id; text.value = item.text + ' (' + item.detail.split(' · ')[0] + ')'; text.setCustomValidity(''); close(); text.focus(); if (box.dataset.go) location.href = box.dataset.go + item.id; }
        function show(items) {
            close();
            list = document.createElement('div'); list.className = 'picker-list';
            if (!items.length) { var none = document.createElement('div'); none.className = 'p-2 text-muted small'; none.textContent = 'No patient found.'; list.appendChild(none); }
            items.forEach(function (item) {
                var b = document.createElement('button'); b.type = 'button';
                var name = document.createElement('strong'), detail = document.createElement('div');
                name.textContent = item.text; detail.textContent = item.detail; detail.className = 'small text-muted';
                b.append(name, detail); b.addEventListener('click', function () { choose(item); }); list.appendChild(b);
            });
            box.appendChild(list); text.setAttribute('aria-expanded', 'true');
        }
        text.addEventListener('input', function () {
            id.value = ''; clearTimeout(timer);
            if (box.dataset.required !== undefined) text.setCustomValidity('Choose a patient from the list.');
            var q = text.value.trim(); if (q.length < 2) { close(); return; }
            timer = setTimeout(function () {
                var mine = ++sequence;
                fetch('/PatientLookup?q=' + encodeURIComponent(q), { headers: { 'Accept': 'application/json' } })
                    .then(function (r) { return r.ok ? r.json() : []; })
                    .then(function (items) { if (mine === sequence) show(items); })
                    .catch(close);
            }, 250);
        });
        text.addEventListener('keydown', function (e) {
            if (e.key === 'Escape') close();
            if (e.key === 'ArrowDown' && list && list.querySelector('button')) { e.preventDefault(); list.querySelector('button').focus(); }
        });
        box.addEventListener('keydown', function (e) {
            if (!list || document.activeElement.parentNode !== list) return;
            if (e.key === 'ArrowDown' && document.activeElement.nextSibling) { e.preventDefault(); document.activeElement.nextSibling.focus(); }
            if (e.key === 'ArrowUp') { e.preventDefault(); (document.activeElement.previousSibling || text).focus(); }
            if (e.key === 'Escape') { close(); text.focus(); }
        });
        document.addEventListener('click', function (e) { if (!box.contains(e.target)) close(); });
        if (box.dataset.required !== undefined && !id.value) text.setCustomValidity('Choose a patient from the list.');
    });

    // The tab that was open stays open after saving.
    document.querySelectorAll('[data-keep-tab]').forEach(function (tabs) {
        var key = 'tab:' + location.pathname;
        tabs.querySelectorAll('[data-bs-toggle="tab"]').forEach(function (t) { t.addEventListener('shown.bs.tab', function () { sessionStorage.setItem(key, t.id); }); });
        var wanted = location.hash ? document.querySelector('[data-bs-target="' + CSS.escape(location.hash).replace('\\#', '#') + '"]') : document.getElementById(sessionStorage.getItem(key) || '');
        if (wanted && window.bootstrap) bootstrap.Tab.getOrCreateInstance(wanted).show();
    });

    // A second click never sends the same form twice.
    document.addEventListener('submit', function (e) {
        var form = e.target; if (form.method !== 'post' || e.defaultPrevented) return;
        if (form.dataset.sent) { e.preventDefault(); return; }
        form.dataset.sent = '1';
        form.querySelectorAll('button[type=submit], button:not([type])').forEach(function (b) { b.classList.add('disabled'); });
        setTimeout(function () { delete form.dataset.sent; form.querySelectorAll('.disabled').forEach(function (b) { b.classList.remove('disabled'); }); }, 8000);
    });

    // Sections that belong to one choice: <select data-shows="x"> with <div data-when-x="A|B">.
    document.querySelectorAll('[data-shows]').forEach(function (select) {
        var name = 'data-when-' + select.dataset.shows;
        function apply() {
            document.querySelectorAll('[' + name + ']').forEach(function (part) {
                var on = part.getAttribute(name).split('|').indexOf(select.value) >= 0;
                part.hidden = !on; part.querySelectorAll('input,select,textarea').forEach(function (f) { f.disabled = !on; });
            });
        }
        select.addEventListener('change', apply); apply();
    });
})();

// Medicine links: typing a name offers the entries of the reference in use; choosing one also fills in its code system.
(function () {
    const list = document.getElementById('referenceItems');
    if (!list) return;
    let timer, found = [];
    document.addEventListener('input', function (e) {
        const box = e.target.closest('[data-reference-code]');
        if (!box) return;
        const hit = found.find(i => i.code === box.value);
        if (hit) { box.form.elements.codeSystem.value = hit.codeSystem; return; }
        clearTimeout(timer);
        timer = setTimeout(async function () {
            if (box.value.trim().length < 2) return;
            const reply = await fetch('/MedicineReference/Search?q=' + encodeURIComponent(box.value.trim()));
            if (!reply.ok) return;
            found = await reply.json();
            list.replaceChildren(...found.map(i => { const o = document.createElement('option'); o.value = i.code; o.label = i.name + ' (' + i.ingredients + ')'; return o; }));
        }, 300);
    });
})();

// Parts that come from another system are loaded after the page.
document.querySelectorAll('[data-load]').forEach(async function (box) {
    try {
        const reply = await fetch(box.dataset.load);
        box.innerHTML = reply.ok ? await reply.text() : 'This part could not be loaded.';
    } catch { box.textContent = 'This part could not be loaded.'; }
});
