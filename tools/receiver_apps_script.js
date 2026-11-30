// Receiving script for the Parry study (Google Apps Script), version for v20. Paste it into the project at script.google.com
// (replace the old code), change TOKEN to the same secret word as before, and deploy a NEW VERSION of the web app
// (Deploy > Manage deployments > edit > New version). See docs/web-upload-setup.md.
//
// It does three things:
//  1. doPost: keeps one text file per session in the Drive folder FOLDER_NAME (sending the same session again updates it)
//     and notes the nickname's progress (rounds done) when the page sends it;
//  2. doGet?action=assign&code=NICK: gives a new nickname one of the six orders A..F - the order with the fewest players who
//     finished or were active in the last hour (ties: random) - and tells an old nickname its order and rounds done;
//  3. doGet without an action: says that it is running.
var FOLDER_NAME = 'ParryStudyData';
var TOKEN = 'change-this-secret-word';   // must be the same as the token in the address in config.js
var MAX_CHARS = 5000000;
var ACTIVE_MS = 60 * 60 * 1000;          // a player counts as active for an hour after the last sign of life
var ORDERS = ['A', 'B', 'C', 'D', 'E', 'F'];
var CODE_RE = /^[A-Za-z0-9_-]{1,24}$/;
// The designer's own test nicknames (they start with dev- ; the old test nickname xu) are given an order like everybody else
// but are NOT counted when the script looks for the order with the fewest players.
var DESIGNER_RE = /^(dev-|xu$)/;

function json_(o) {
  return ContentService.createTextOutput(JSON.stringify(o)).setMimeType(ContentService.MimeType.JSON);
}

function readRec_(props, code) {
  var raw = props.getProperty('p_' + code);
  if (!raw) { return null; }
  try { return JSON.parse(raw); } catch (err) { return null; }
}

function pickOrder_(props, now) {
  var all = props.getProperties();
  var counts = {};
  ORDERS.forEach(function (o) { counts[o] = 0; });
  for (var k in all) {
    if (k.indexOf('p_') !== 0) { continue; }
    if (DESIGNER_RE.test(k.substring(2))) { continue; }
    var r;
    try { r = JSON.parse(all[k]); } catch (err) { continue; }
    if (!r || !counts.hasOwnProperty(r.order)) { continue; }
    if (r.done >= 6 || now - r.last < ACTIVE_MS) { counts[r.order]++; }
  }
  var min = 1e9;
  ORDERS.forEach(function (o) { if (counts[o] < min) { min = counts[o]; } });
  var best = ORDERS.filter(function (o) { return counts[o] === min; });
  return best[Math.floor(Math.random() * best.length)];
}

function doGet(e) {
  var p = (e && e.parameter) ? e.parameter : {};
  if (p.action !== 'assign') { return ContentService.createTextOutput('Parry study receiver is running'); }
  if (String(p.token || '') !== TOKEN) { return json_({ error: 'token' }); }
  var code = String(p.code || '');
  if (!CODE_RE.test(code)) { return json_({ error: 'code' }); }
  var lock = LockService.getScriptLock();
  lock.waitLock(15000);
  try {
    var props = PropertiesService.getScriptProperties();
    var now = Date.now();
    var rec = readRec_(props, code);
    if (!rec) { rec = { order: pickOrder_(props, now), done: 0, created: now, last: now }; }
    else { rec.last = now; }
    props.setProperty('p_' + code, JSON.stringify(rec));
    return json_({ order: rec.order, done: rec.done });
  } finally {
    lock.releaseLock();
  }
}

function doPost(e) {
  try {
    var name = String(e.parameter.name || '');
    var token = String(e.parameter.token || '');
    if (token !== TOKEN) { return ContentService.createTextOutput('REJECTED token'); }
    if (!/^session_\d{8}_\d{6}_[A-Za-z0-9_-]{1,24}_v[0-9.]+\.txt$/.test(name)) { return ContentService.createTextOutput('REJECTED name'); }
    var text = e.postData ? e.postData.contents : '';
    if (!text || text.length > MAX_CHARS) { return ContentService.createTextOutput('REJECTED size'); }
    var folders = DriveApp.getFoldersByName(FOLDER_NAME);
    var folder = folders.hasNext() ? folders.next() : DriveApp.createFolder(FOLDER_NAME);
    var files = folder.getFilesByName(name);
    if (files.hasNext()) { files.next().setContent(text); } else { folder.createFile(name, text, MimeType.PLAIN_TEXT); }
    // progress of the nickname (only the study page sends code, order and done)
    var code = String(e.parameter.code || '');
    var order = String(e.parameter.order || '');
    var done = parseInt(e.parameter.done, 10);
    if (CODE_RE.test(code) && ORDERS.indexOf(order) >= 0 && done >= 0 && done <= 6) {
      var lock = LockService.getScriptLock();
      lock.waitLock(15000);
      try {
        var props = PropertiesService.getScriptProperties();
        var now = Date.now();
        var rec = readRec_(props, code) || { order: order, done: 0, created: now, last: now };
        rec.done = Math.max(rec.done, done);
        rec.last = now;
        props.setProperty('p_' + code, JSON.stringify(rec));
      } finally {
        lock.releaseLock();
      }
    }
    return ContentService.createTextOutput('OK');
  } catch (err) {
    return ContentService.createTextOutput('ERROR ' + err);
  }
}
