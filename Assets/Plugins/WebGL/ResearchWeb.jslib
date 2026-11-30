mergeInto(LibraryManager.library, {
  ResearchDownload: function (namePtr, textPtr) {
    var name = UTF8ToString(namePtr);
    var text = UTF8ToString(textPtr);
    var blob = new Blob([text], { type: 'text/plain;charset=utf-8' });
    var a = document.createElement('a');
    a.href = URL.createObjectURL(blob);
    a.download = name;
    document.body.appendChild(a);
    a.click();
    document.body.removeChild(a);
  },

  ResearchDeviceInfo: function () {
    var s = navigator.userAgent + ' | ' + screen.width + 'x' + screen.height + ' | dpr ' + window.devicePixelRatio;
    var size = lengthBytesUTF8(s) + 1;
    var buf = _malloc(size);
    stringToUTF8(s, buf, size);
    return buf;
  },

  // The browser's clock in milliseconds; key events are stamped with the same clock.
  ResearchPerfNow: function () {
    return performance.now();
  },

  // Listens for Space (guard) and the left mouse button (attack) and stamps each change with performance.now(),
  // so a press is timed when it happens, not when the next frame is drawn.
  ResearchInputInit: function () {
    if (window.__rin) { return; }
    var r = window.__rin = { q: [], g: false, a: false };
    function push(k, d) { r.q.push(k + ',' + d + ',' + performance.now().toFixed(3)); }
    document.addEventListener('keydown', function (e) {
      if (e.code === 'Space') {
        if (!r.g && !e.repeat) { r.g = true; push(0, 1); }
        e.preventDefault();
      }
    }, true);
    document.addEventListener('keyup', function (e) {
      if (e.code === 'Space') {
        if (r.g) { r.g = false; push(0, 0); }
        e.preventDefault();
      }
    }, true);
    document.addEventListener('mousedown', function (e) {
      if (e.button === 0 && !r.a) { r.a = true; push(1, 1); }
    }, true);
    document.addEventListener('mouseup', function (e) {
      if (e.button === 0 && r.a) { r.a = false; push(1, 0); }
    }, true);
    window.addEventListener('blur', function () {
      if (r.g) { r.g = false; push(0, 0); }
      if (r.a) { r.a = false; push(1, 0); }
    });
  },

  // "k,d,t;k,d,t;..." : k 0 = guard, 1 = attack; d 1 = down, 0 = up; t = performance.now() in ms
  ResearchInputPoll: function () {
    var r = window.__rin;
    var s = r ? r.q.join(';') : '';
    if (r) { r.q = []; }
    var size = lengthBytesUTF8(s) + 1;
    var buf = _malloc(size);
    stringToUTF8(s, buf, size);
    return buf;
  },

  // The address of the researcher's receiving script (window.RESEARCH_UPLOAD_URL, set in config.js next to the page); empty = no upload.
  ResearchUploadUrl: function () {
    var s = (window.RESEARCH_UPLOAD_URL || '');
    var size = lengthBytesUTF8(s) + 1;
    var buf = _malloc(size);
    stringToUTF8(s, buf, size);
    return buf;
  },

  // Sends the whole session text to the receiving script. State: 0 = running, 1 = received ("OK" came back), 2 = failed.
  ResearchUploadStart: function (urlPtr, namePtr, textPtr) {
    var url = UTF8ToString(urlPtr), name = UTF8ToString(namePtr), text = UTF8ToString(textPtr);
    // v20.1: a request that does not answer within 25 s counts as failed (v20.0 waited for ever, and a single request whose
    // answer never came back stopped every later upload); only the newest request may set the state
    var id = window.__uplId = (window.__uplId || 0) + 1;
    function set(st, msg) { if (window.__uplId === id) { window.__upl = { state: st, msg: String(msg || '').slice(0, 120) }; } }
    set(0, '');
    var ctl = (typeof AbortController !== 'undefined') ? new AbortController() : null;
    var timer = setTimeout(function () { set(2, 'timeout after 25 s'); if (ctl) { try { ctl.abort(); } catch (e) { } } }, 25000);
    try {
      fetch(url + (url.indexOf('?') < 0 ? '?' : '&') + 'name=' + encodeURIComponent(name), {
        method: 'POST', body: text, headers: { 'Content-Type': 'text/plain;charset=utf-8' }, signal: ctl ? ctl.signal : undefined
      }).then(function (r) { return r.text(); }).then(function (t) {
        clearTimeout(timer);
        set((t || '').trim().indexOf('OK') === 0 ? 1 : 2, t);
      }).catch(function (e) { clearTimeout(timer); set(2, e); });
    } catch (e) { clearTimeout(timer); set(2, e); }
  },

  ResearchUploadState: function () { return window.__upl ? window.__upl.state : -1; },

  ResearchUploadMessage: function () {
    var s = window.__upl ? window.__upl.msg : '';
    var size = lengthBytesUTF8(s) + 1;
    var buf = _malloc(size);
    stringToUTF8(s, buf, size);
    return buf;
  },

  // v20: page address parameters (?check=1 and so on), the study setting of config.js, the browser's small storage,
  // and a plain GET (the receiving script's answer for a nickname).
  ResearchQueryParam: function (namePtr) {
    var n = UTF8ToString(namePtr), s = '';
    try {
      var m = new RegExp('[?&]' + n + '=([^&#]*)').exec(window.location.search);
      s = m ? decodeURIComponent(m[1]) : '';
    } catch (e) { s = ''; }
    var size = lengthBytesUTF8(s) + 1, buf = _malloc(size);
    stringToUTF8(s, buf, size);
    return buf;
  },

  ResearchStudyConfig: function () { return window.RESEARCH_STUDY === true ? 1 : 0; },

  ResearchStoreGet: function (keyPtr) {
    var s = '';
    try { s = window.localStorage.getItem(UTF8ToString(keyPtr)) || ''; } catch (e) { s = ''; }
    var size = lengthBytesUTF8(s) + 1, buf = _malloc(size);
    stringToUTF8(s, buf, size);
    return buf;
  },

  ResearchStoreSet: function (keyPtr, valPtr) {
    try { window.localStorage.setItem(UTF8ToString(keyPtr), UTF8ToString(valPtr)); } catch (e) { }
  },

  ResearchHttpGetStart: function (urlPtr) {
    window.__http = { state: 0, body: '' };
    try {
      fetch(UTF8ToString(urlPtr)).then(function (r) { return r.text(); }).then(function (t) {
        window.__http = { state: 1, body: t || '' };
      }).catch(function (e) { window.__http = { state: 2, body: String(e).slice(0, 120) }; });
    } catch (e) { window.__http = { state: 2, body: String(e).slice(0, 120) }; }
  },

  ResearchHttpState: function () { return window.__http ? window.__http.state : -1; },

  ResearchHttpBody: function () {
    var s = window.__http ? window.__http.body : '';
    var size = lengthBytesUTF8(s) + 1, buf = _malloc(size);
    stringToUTF8(s, buf, size);
    return buf;
  }
});
