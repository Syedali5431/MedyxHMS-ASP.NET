// Which addresses did the program really answer during the tests? Reads the request log of the test copies (start them with the
// log level of Microsoft.AspNetCore.Hosting.Diagnostics set to Information) and writes requests.json for qa-reports.js.
//   MEDYX_RESULTS=<folder> node requests.js <log> [<log> ...]
const fs = require('fs'), path = require('path');
const dir = process.env.MEDYX_RESULTS || path.join(__dirname, 'results'), inventory = JSON.parse(fs.readFileSync(path.join(dir, 'inventory.json'), 'utf8'));
const exact = new Map(), wild = []; // "/Patient/Edit" also answers "/Patient/Edit/5"; "{id:int}" stands for one part
for (const e of inventory) { const parts = e.Route.toLowerCase().split('/').filter(Boolean); if (parts.some(p => p.startsWith('{'))) wild.push([e, parts]); else { exact.set(e.Method + ' ' + parts.join('/'), e); if (parts.at(-1) === 'index') exact.set(e.Method + ' ' + parts.slice(0, -1).join('/'), e); } }
const find = (method, url) => { const parts = url.toLowerCase().split('/').filter(Boolean).map(decodeURIComponent), whole = method + ' ' + parts.join('/'); return exact.get(whole) || (wild.find(([e, p]) => e.Method === method && p.length === parts.length && p.every((x, i) => x.startsWith('{') || x === parts[i])) || [])[0] || exact.get(method + ' ' + parts.slice(0, -1).join('/')); };
const seen = {}, other = {};
for (const file of process.argv.slice(2)) for (const line of fs.readFileSync(file, 'utf8').split('\n')) {
  const m = line.match(/Request finished HTTP\/\S+ (\S+) https?:\/\/[^\/]+(\/[^? ]*)\S* - (\d{3}) .*?([\d.,]+)ms/); if (!m || !/^(GET|POST|PUT|DELETE)$/.test(m[1])) continue;
  let e; try { e = find(m[1], m[2]); } catch { continue; } if (!e) { if (!/\.\w{2,5}$/.test(m[2])) other[m[1] + ' ' + m[2].replace(/\d+/g, '#')] = 1; continue; }
  const s = seen[e.Method + ' ' + e.Route] ??= { n: 0, status: {} }; s.n++; s.status[m[3]] = (s.status[m[3]] || 0) + 1;
}
// Refused by sign-in, rights or the form token (401, 403, 400, or only redirects to the sign-in page) is not "carried out".
fs.writeFileSync(path.join(dir, 'requests.json'), JSON.stringify(seen, null, 1));
const posts = inventory.filter(e => e.Method !== 'GET'), never = l => l.filter(e => { const s = seen[e.Method + ' ' + e.Route]; return !s || !Object.keys(s.status).some(c => /^(200|201|202|204|302)$/.test(c)); });
console.log(`${Object.keys(seen).length} of ${inventory.length} addresses asked; saving actions never answered with success: ${never(posts).length} of ${posts.length}`); console.log(never(posts).map(e => e.Route).join(' ')); console.log('5xx:', Object.entries(seen).filter(([, s]) => Object.keys(s.status).some(c => c[0] === '5')).map(([k, s]) => k + JSON.stringify(s.status)).join(' '));
const g = inventory.filter(e => e.Method === 'GET'); console.log(`pages and files never answered with success: ${never(g).length} of ${g.length}`); if (process.env.LIST) console.log(never(g).map(e => e.Route).join(' '));
