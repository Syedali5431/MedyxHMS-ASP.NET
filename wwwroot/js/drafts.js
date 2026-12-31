// Drafts of notes: asks for a draft, shows every line beside the entry of the record and puts only marked lines into the text.
(function () {
    'use strict';
    if (window.medyxDrafts) return;
    window.medyxDrafts = true;

    function setUp(panel) {
        var form = panel.closest('form'), target = document.getElementById(panel.dataset.draftTarget);
        var part = function (name) { return panel.querySelector('[data-draft-' + name + ']'); };
        var ask = part('ask'), take = part('take'), status = part('status'), result = part('result'), lines = part('lines'), id = null, taken = '';
        if (!form || !target) return;

        function el(tag, text, className) { var e = document.createElement(tag); if (text) e.textContent = text; if (className) e.className = className; return e; }
        function say(text, bad) { status.textContent = text; status.className = 'small mt-2' + (bad ? ' text-danger' : ''); }
        function answer(r) {
            return r.json().catch(function () { return {}; }).then(function (body) {
                if (!r.ok || r.redirected) throw new Error(body.problem || 'The draft is not available now. Write the text yourself.');
                return body;
            });
        }
        function post(url, values) {
            var data = new URLSearchParams(values);
            data.append('__RequestVerificationToken', form.elements.__RequestVerificationToken.value);
            return fetch(url, { method: 'POST', body: data, headers: { 'Accept': 'application/json' } }).then(answer);
        }
        function stop(problem) { ask.disabled = false; say(problem.message || String(problem), true); }

        ask.addEventListener('click', function () {
            ask.disabled = true; result.hidden = true; id = null;
            say('The draft is being written. This can take up to two minutes. You can go on writing.');
            post('/Drafts/Start', { kind: panel.dataset.draftKind, patientId: panel.dataset.draftPatient, encounterType: panel.dataset.draftEncounter, encounterId: panel.dataset.draftEncounterId })
                .then(function (r) { id = r.id; wait(0); }).catch(stop);
        });

        function wait(faults) {
            setTimeout(function () {
                fetch('/Drafts/State/' + id, { headers: { 'Accept': 'application/json' } }).then(answer).then(function (d) {
                    if (d.status === 'Writing') return wait(0);
                    ask.disabled = false;
                    if (d.status !== 'Ready') return say(d.problem, true);
                    show(d);
                }).catch(function (e) { if (faults < 3) wait(faults + 1); else stop(e); });
            }, 1500);
        }

        function list(box, items, title, line) {
            var ul = box.querySelector('ul'); ul.replaceChildren(); box.hidden = !items.length;
            box.querySelector('summary').textContent = title + ' (' + items.length + ')';
            items.forEach(function (i) { ul.appendChild(line(i)); });
        }

        function show(d) {
            say('Draft by ' + d.model + '. It is not part of the record.');
            lines.replaceChildren();
            d.lines.filter(function (l) { return !l.leftOut; }).forEach(function (l) {
                var row = el('div', '', 'form-check border-bottom py-1'), box = el('input', '', 'form-check-input'), label = el('label', l.text, 'form-check-label');
                box.type = 'checkbox'; box.value = l.number; box.id = 'draft-' + id + '-' + l.number; label.htmlFor = box.id;
                box.addEventListener('change', count);
                row.append(box, label);
                if (l.look) row.appendChild(el('div', '⚠ ' + l.look, 'small fw-semibold draft-look'));
                l.sources.forEach(function (s) { row.appendChild(el('div', 'Record: ' + s, 'small text-muted')); });
                lines.appendChild(row);
            });
            list(part('missing-box'), d.missing, 'In the record but not in the draft', function (m) {
                return el('li', m.text + (m.sent ? '' : ' (not given to the program: too long)'), m.important ? 'fw-semibold' : 'text-muted');
            });
            list(part('left-box'), d.lines.filter(function (l) { return l.leftOut; }), 'Left out by the check', function (l) {
                var li = el('li'); li.append(el('s', l.text), document.createTextNode(' ' + l.leftOut)); return li;
            });
            result.hidden = false; count();
        }

        function marked() { return Array.from(lines.querySelectorAll('input:checked')); }
        function count() { take.disabled = !marked().length; }

        take.addEventListener('click', function () {
            take.disabled = true;
            var values = [['id', id]].concat(marked().map(function (b) { return ['lines', b.value]; }));
            post('/Drafts/Take', values).then(function (r) {
                // Taken again: the earlier lines are replaced when they were not touched. What the doctor wrote stays.
                var now = target.value;
                if (taken && now.indexOf(taken) >= 0) now = now.replace(taken, function () { return r.text; });
                else now = now.trim() ? now.replace(/\s+$/, '') + '\n' + r.text : r.text;
                if (target.maxLength > 0 && now.length > target.maxLength) throw new Error('The text would be longer than ' + target.maxLength + ' characters. Mark fewer lines.');
                target.value = now; taken = r.text; part('id').value = id;
                target.dispatchEvent(new Event('input', { bubbles: true })); target.focus();
                say('The lines are in the text. Read it, change it where needed and save it yourself.'); count();
            }).catch(function (e) { say(e.message, true); count(); });
        });
    }
    document.querySelectorAll('.draft-panel').forEach(setUp);
})();
