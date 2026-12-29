using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace AuraWall
{
    public static class PresetGenerator
    {
        private const string CommonBridgeScript = @"
<style>html{background:#03050c;}body{animation:__auraFadeIn 420ms ease-out both;}@keyframes __auraFadeIn{from{opacity:0;}to{opacity:1;}}</style>
<script>
(function(){
  if (location.hash === '#thumb') {
    var origGetCtx = HTMLCanvasElement.prototype.getContext;
    HTMLCanvasElement.prototype.getContext = function(type, attrs) {
      if (type === 'webgl' || type === 'webgl2' || type === 'experimental-webgl') {
        attrs = Object.assign({}, attrs || {}, { preserveDrawingBuffer: true });
      }
      return origGetCtx.call(this, type, attrs);
    };
    window.__auraThumbMode = true;
  }
})();
window.__aura = {
  params: {},
  audio: { bands: new Float32Array(32), bass: 0, mid: 0, treble: 0, peak: 0 },
  mouse: { x: 0.5, y: 0.5, down: false },
  mouseTarget: { x: 0.5, y: 0.5 },
  paused: false,
  muted: false,
  fpsLimit: 60,
  lastFrameTime: 0,
  lastRenderTime: 0,
  dt: 0.016667,
  disposed: false,
  rafId: 0
};
window.__auraUpdateParams = function(p) {
  window.__aura.params = Object.assign({}, window.__aura.params, p || {});
  if (typeof window.onAuraParams === 'function') window.onAuraParams(window.__aura.params);
};
window.__auraAudioData = function(a) {
  if (a) window.__aura.audio = a;
  if (typeof window.onAuraAudio === 'function') window.onAuraAudio(window.__aura.audio);
};
window.__auraMouse = function(x, y, down) {
  window.__aura.mouseTarget.x = x;
  window.__aura.mouseTarget.y = y;
  window.__aura.mouse.down = !!down;
  if (typeof window.onAuraMouse === 'function') window.onAuraMouse(window.__aura.mouse);
};
window.__auraState = function(s) {
  if (!s) return;
  window.__aura.paused = !!s.paused;
  window.__aura.muted = !!s.muted;
  if (s.fpsLimit !== undefined) window.__aura.fpsLimit = s.fpsLimit;
  if (typeof window.onAuraState === 'function') window.onAuraState(s);
};
window.__auraSmoothMouse = function() {
  var dt = window.__aura.dt || 0.016;
  var alpha = 1 - Math.exp(-20 * dt);
  window.__aura.mouse.x += (window.__aura.mouseTarget.x - window.__aura.mouse.x) * alpha;
  window.__aura.mouse.y += (window.__aura.mouseTarget.y - window.__aura.mouse.y) * alpha;
};
window.__auraShouldRender = function(now) {
  if (window.__aura.disposed || window.__aura.paused) return false;
  var fps = window.__aura.fpsLimit || 0;
  // At 60+ FPS or Unlimited, never manually drop VSync frames (eliminates 16ms/33ms frame-pacing judder!)
  if (fps <= 0 || fps >= 60) {
    if (window.__aura.lastRenderTime > 0) {
      var rawDt = (now - window.__aura.lastRenderTime) * 0.001;
      window.__aura.dt = Math.min(0.05, Math.max(0.001, rawDt));
    }
    window.__aura.lastRenderTime = now;
    window.__auraSmoothMouse();
    return true;
  }
  var interval = 1000 / fps;
  var elapsed = now - window.__aura.lastFrameTime;
  if (elapsed < interval * 0.92) return false;
  window.__aura.lastFrameTime = now;
  window.__aura.dt = Math.min(0.1, Math.max(0.004, elapsed * 0.001));
  window.__auraSmoothMouse();
  return true;
};
window.__auraFallback = function(reason) {
  document.body.innerHTML = '<div style=""position:fixed;inset:0;background:radial-gradient(circle at 25% 25%, rgba(0,240,255,0.16), transparent 55%), radial-gradient(circle at 80% 75%, rgba(139,92,246,0.2), transparent 55%), #050811;display:flex;align-items:flex-end;justify-content:flex-end;padding:24px;font-family:Segoe UI,sans-serif;color:rgba(255,255,255,0.45);font-size:12px;"">AuraWall Fallback: ' + (reason || 'safe mode') + '</div>';
};
window.__auraDispose = function() {
  window.__aura.disposed = true;
  if (window.__aura.rafId) cancelAnimationFrame(window.__aura.rafId);
  if (window.__aura._visRaf) cancelAnimationFrame(window.__aura._visRaf);
  if (window.__aura._clkInt) clearInterval(window.__aura._clkInt);
  if (window.__aura._dimInt) clearInterval(window.__aura._dimInt);
  if (window.__aura._thumbAudInt) clearInterval(window.__aura._thumbAudInt);
  try {
    document.querySelectorAll('video').forEach(function(v){ v.pause(); v.removeAttribute('src'); v.load(); });
    document.querySelectorAll('canvas').forEach(function(cv){
      var gl = cv.getContext('webgl') || cv.getContext('webgl2');
      if (gl) { var ext = gl.getExtension('WEBGL_lose_context'); if (ext) ext.loseContext(); }
    });
  } catch(e){}
};

// Universal Global Customizable Clock Overlay
(function(){
  var clkEl = null, clkTime = null, clkDate = null, clkGreet = null, clkCfg = null;
  var daysRu = ['воскресенье','понедельник','вторник','среда','четверг','пятница','суббота'];
  var monthsRu = ['января','февраля','марта','апреля','мая','июня','июля','августа','сентября','октября','ноября','декабря'];
  function pad2(n){ return n < 10 ? '0' + n : '' + n; }

  function ensureClockDom() {
    if (clkEl || !document.body) return;
    clkEl = document.createElement('div');
    clkEl.id = '__auraGlobalClock';
    clkEl.style.cssText = 'position:fixed;z-index:9999;pointer-events:none;display:none;transition:all 0.25s ease;text-align:center;';
    clkTime = document.createElement('div');
    clkTime.style.cssText = 'line-height:1;letter-spacing:3px;';
    clkDate = document.createElement('div');
    clkDate.style.cssText = 'margin-top:10px;opacity:0.82;letter-spacing:1.2px;text-transform:capitalize;';
    clkGreet = document.createElement('div');
    clkGreet.style.cssText = 'margin-top:8px;opacity:0.75;letter-spacing:2.4px;text-transform:uppercase;display:none;';
    clkEl.appendChild(clkTime);
    clkEl.appendChild(clkDate);
    clkEl.appendChild(clkGreet);
    document.body.appendChild(clkEl);
  }

  var lastClkTimeStr = '', lastClkDateStr = '', lastClkGreetStr = '', lastClkDay = -1, lastClkLang = '';
  function tickClockText() {
    if (window.__aura.paused || !clkCfg || !clkCfg.Enabled || !clkEl || !clkTime) return;
    var c = clkCfg;
    var now = new Date();
    var h = now.getHours();
    var suf = '';
    if (c.Use24h === false) { suf = h >= 12 ? ' PM' : ' AM'; h = h % 12; if (h === 0) h = 12; }
    var tStr = pad2(h) + ':' + pad2(now.getMinutes()) + (c.ShowSeconds !== false ? ':' + pad2(now.getSeconds()) : '') + suf;
    if (tStr !== lastClkTimeStr) { lastClkTimeStr = tStr; clkTime.textContent = tStr; }
    var activeLang = (lastMwData && lastMwData.lang) || 'ru';
    var dayKey = now.getDate();
    if (dayKey !== lastClkDay || activeLang !== lastClkLang || !lastClkDateStr) {
      lastClkDay = dayKey;
      lastClkLang = activeLang;
      var locMap = { uk:'uk-UA', ru:'ru-RU', en:'en-US', pl:'pl-PL', de:'de-DE', fr:'fr-FR', es:'es-ES', it:'it-IT', ja:'ja-JP', ko:'ko-KR' };
      var dStr;
      try {
        dStr = now.toLocaleDateString(locMap[activeLang] || 'ru-RU', { weekday:'long', day:'numeric', month:'long', year:'numeric' });
      } catch(e) {
        dStr = daysRu[now.getDay()] + ', ' + now.getDate() + ' ' + monthsRu[now.getMonth()] + ' ' + now.getFullYear();
      }
      if (dStr !== lastClkDateStr) { lastClkDateStr = dStr; clkDate.textContent = dStr; }
    }
    if (clkGreet && c.ShowGreeting) {
      var customG = (c.CustomGreeting || '').trim();
      if (!customG) {
        var hr2 = now.getHours();
        var gIdx = hr2 >= 5 && hr2 < 12 ? 0 : (hr2 >= 12 && hr2 < 18 ? 1 : (hr2 >= 18 && hr2 < 23 ? 2 : 3));
        var gMap = {
          uk: ['ДОБРОГО РАНКУ','ДОБРИЙ ДЕНЬ','ДОБРИЙ ВЕЧІР','ДОБРОЇ НОЧІ'],
          ru: ['ДОБРОЕ УТРО','ДОБРЫЙ ДЕНЬ','ДОБРЫЙ ВЕЧЕР','ДОБРОЙ НОЧИ'],
          en: ['GOOD MORNING','GOOD AFTERNOON','GOOD EVENING','GOOD NIGHT'],
          pl: ['DZIEŃ DOBRY','MIŁEGO DNIA','DOBRY WIECZÓR','DOBRANOC'],
          de: ['GUTEN MORGEN','GUTEN TAG','GUTEN ABEND','GUTE NACHT'],
          fr: ['BONJOUR','BON APRÈS-MIDI','BONSOIR','BONNE NUIT'],
          es: ['BUENOS DÍAS','BUENAS TARDES','BUENAS NOCHES','BUENAS NOCHES'],
          it: ['BUONGIORNO','BUON POMERIGGIO','BUONASERA','BUONANOTTE'],
          ja: ['おはようございます','こんにちは','こんばんは','おやすみなさい'],
          ko: ['좋은 아침이에요','좋은 오후예요','좋은 저녁이에요','안녕히 주무세요']
        };
        customG = (gMap[activeLang] || gMap.ru)[gIdx];
      }
      if (customG !== lastClkGreetStr) { lastClkGreetStr = customG; clkGreet.textContent = customG; }
    }
  }

  function renderGlobalClock() {
    if (!clkCfg || !clkCfg.Enabled) {
      if (clkEl) clkEl.style.display = 'none';
      return;
    }
    ensureClockDom();
    if (!clkEl) return;

    var c = clkCfg;
    clkEl.style.display = 'block';
    clkEl.style.opacity = ((c.Opacity !== undefined ? c.Opacity : 95) / 100);
    clkEl.style.fontFamily = (c.Font || 'Segoe UI') + ', Segoe UI, sans-serif';
    clkEl.style.color = c.TextColor || '#ffffff';

    // Positioning
    clkEl.style.top = 'auto'; clkEl.style.bottom = 'auto';
    clkEl.style.left = 'auto'; clkEl.style.right = 'auto';
    clkEl.style.transform = 'none';
    var pos = c.Position || 'center';
    if (pos === 'center') { clkEl.style.top = '50%'; clkEl.style.left = '50%'; clkEl.style.transform = 'translate(-50%,-50%)'; clkEl.style.textAlign = 'center'; }
    else if (pos === 'top-center') { clkEl.style.top = '56px'; clkEl.style.left = '50%'; clkEl.style.transform = 'translateX(-50%)'; clkEl.style.textAlign = 'center'; }
    else if (pos === 'bottom-left') { clkEl.style.bottom = '52px'; clkEl.style.left = '60px'; clkEl.style.textAlign = 'left'; }
    else if (pos === 'bottom-right') { clkEl.style.bottom = '52px'; clkEl.style.right = '60px'; clkEl.style.textAlign = 'right'; }
    else if (pos === 'top-left') { clkEl.style.top = '52px'; clkEl.style.left = '60px'; clkEl.style.textAlign = 'left'; }
    else if (pos === 'top-right') { clkEl.style.top = '52px'; clkEl.style.right = '60px'; clkEl.style.textAlign = 'right'; }

    // Style presets
    var st = c.Style || 'glass';
    var glow = c.GlowStrength !== undefined ? c.GlowStrength : 18;
    var gCol = c.GlowColor || '#00f0ff';
    var useGlass = c.GlassBackdrop !== false && (st === 'glass' || st === 'neon');
    if (useGlass) {
      clkEl.style.padding = '26px 46px';
      clkEl.style.borderRadius = '24px';
      clkEl.style.background = st === 'neon' ? 'rgba(5,8,17,0.52)' : 'rgba(255,255,255,0.06)';
      clkEl.style.backdropFilter = 'blur(20px)';
      clkEl.style.border = st === 'neon' ? ('1.5px solid ' + gCol + '88') : '1px solid rgba(255,255,255,0.16)';
      clkEl.style.boxShadow = st === 'neon' ? ('0 0 ' + (glow + 12) + 'px ' + gCol + '44, inset 0 0 20px ' + gCol + '22') : '0 20px 60px rgba(0,0,0,0.45)';
    } else {
      clkEl.style.padding = '0';
      clkEl.style.background = 'transparent';
      clkEl.style.backdropFilter = 'none';
      clkEl.style.border = 'none';
      clkEl.style.boxShadow = 'none';
    }

    var sz = c.FontSize || 84;
    clkTime.style.fontSize = sz + 'px';
    clkTime.style.fontWeight = st === 'poster' ? '800' : (st === 'neon' ? '600' : '200');
    clkTime.style.textShadow = glow > 0 ? ('0 0 ' + glow + 'px ' + gCol + ', 0 4px 20px rgba(0,0,0,0.65)') : '0 4px 20px rgba(0,0,0,0.65)';
    clkDate.style.fontSize = Math.max(13, Math.round(sz * 0.22)) + 'px';
    clkDate.style.display = c.ShowDate !== false ? 'block' : 'none';
    if (clkGreet) {
      if (c.ShowGreeting) {
        clkGreet.style.fontSize = Math.max(10, Math.round(sz * 0.16)) + 'px';
        clkGreet.style.color = gCol;
        clkGreet.style.display = 'block';
      } else {
        clkGreet.style.display = 'none';
      }
    }
    lastClkTimeStr = ''; lastClkDateStr = ''; lastClkGreetStr = '';
    tickClockText();
  }

  // Universal Global Audio Visualizer + Interactive Desktop Cursor Effects (WASAPI + Mouse)
  var visCv = null, visCtx = null, visRaf = 0, smoothBands = new Float32Array(32);
  var curParts = [], curTrail = [], clickWaves = [], lastCurX = -1, lastCurY = -1;
  var waveGrad = null, waveGradKey = '';
  function ensureVisDom() {
    if (visCv || !document.body) return;
    visCv = document.createElement('canvas');
    visCv.id = '__auraGlobalVis';
    visCv.style.cssText = 'position:fixed;inset:0;width:100%;height:100%;z-index:9998;pointer-events:none;display:none;background:transparent !important;';
    document.body.appendChild(visCv);
    visCtx = visCv.getContext('2d');
    var resizeVis = function(){ if (visCv) { visCv.width = innerWidth; visCv.height = innerHeight; waveGradKey = ''; } };
    addEventListener('resize', resizeVis);
    resizeVis();
  }
  function hasOverlayActive() {
    return clkCfg && (clkCfg.VisualizerEnabled || (clkCfg.CursorEffect && clkCfg.CursorEffect !== 'none'));
  }
  function drawGlobalVis(now) {
    if (!hasOverlayActive() || window.__aura.disposed) {
      visRaf = 0; window.__aura._visRaf = 0;
      if (visCv) visCv.style.display = 'none';
      return;
    }
    visRaf = requestAnimationFrame(drawGlobalVis);
    window.__aura._visRaf = visRaf;
    if (window.__aura.paused) return;
    ensureVisDom();
    if (!visCv || !visCtx) return;
    if (visCv.style.display !== 'block') { visCv.style.display = 'block'; visCv.style.opacity = '1'; }
    var W = visCv.width, H = visCv.height;
    visCtx.clearRect(0, 0, W, H);

    // 1. Audio Visualizer Layer
    if (clkCfg.VisualizerEnabled) {
      var bands = (window.__aura.audio && window.__aura.audio.bands) || null;
      for (var i = 0; i < 32; i++) {
        var target = bands ? (bands[i] || 0) : 0;
        smoothBands[i] += (target - smoothBands[i]) * 0.24;
      }
      var col = clkCfg.VisualizerColor || '#38bdf8';
      var maxH = clkCfg.VisualizerHeight || 110;
      var mode = clkCfg.VisualizerStyle || 'bars';
      visCtx.globalAlpha = (clkCfg.VisualizerOpacity !== undefined ? clkCfg.VisualizerOpacity : 80) / 100;
      if (mode === 'bars') {
        var total = 64, gap = 4;
        var bw = Math.max(3, (W * 0.72) / total - gap);
        var startX = (W - total * (bw + gap)) * 0.5;
        visCtx.fillStyle = col;
        for (var b = 0; b < total; b++) {
          var bi = b < 32 ? (31 - b) : (b - 32);
          var bh = Math.max(3, smoothBands[bi] * maxH);
          visCtx.fillRect(startX + b * (bw + gap), H - bh - 18, bw, bh);
        }
      } else if (mode === 'wave') {
        visCtx.beginPath();
        visCtx.moveTo(0, H);
        for (var j = 0; j < 64; j++) {
          var ji = j < 32 ? (31 - j) : (j - 32);
          visCtx.lineTo((j / 63) * W, H - 16 - smoothBands[ji] * maxH);
        }
        visCtx.lineTo(W, H);
        visCtx.closePath();
        var gk = H + ':' + maxH + ':' + col;
        if (gk !== waveGradKey) {
          waveGradKey = gk;
          waveGrad = visCtx.createLinearGradient(0, H - maxH - 20, 0, H);
          waveGrad.addColorStop(0, col + '88');
          waveGrad.addColorStop(1, col + '05');
        }
        visCtx.fillStyle = waveGrad;
        visCtx.fill();
        visCtx.strokeStyle = col;
        visCtx.lineWidth = 2.4;
        visCtx.stroke();
      } else if (mode === 'ring') {
        var cx = W * 0.5, cy = H * 0.5;
        var baseR = Math.min(W, H) * 0.22;
        visCtx.strokeStyle = col;
        visCtx.lineWidth = 3;
        visCtx.beginPath();
        for (var k = 0; k < 64; k++) {
          var ki = k & 31;
          var ang = (k / 64) * 6.2831853 - 1.5707963;
          var ca = Math.cos(ang), sa = Math.sin(ang);
          var len = 6 + smoothBands[ki] * (maxH * 0.85);
          visCtx.moveTo(cx + ca * baseR, cy + sa * baseR);
          visCtx.lineTo(cx + ca * (baseR + len), cy + sa * (baseR + len));
        }
        visCtx.stroke();
      }
      visCtx.globalAlpha = 1;
    }

    // 2. Interactive Desktop Cursor Effects Layer (zero per-frame array allocations)
    var cFx = clkCfg.CursorEffect || 'none';
    if (cFx !== 'none') {
      var mx = (window.__aura.mouseTarget ? window.__aura.mouseTarget.x : (window.__aura.mouse.x || 0.5)) * W;
      var my = (window.__aura.mouseTarget ? window.__aura.mouseTarget.y : (window.__aura.mouse.y || 0.5)) * H;
      var cCol = clkCfg.CursorColor || '#38bdf8';
      if (pendingClicks.length > 0) {
        for (var pci = 0; pci < pendingClicks.length; pci++) {
          var pc = pendingClicks[pci];
          clickWaves.push({ x: pc.x, y: pc.y, r: 8, life: 1, w: 3.4 });
          clickWaves.push({ x: pc.x, y: pc.y, r: 2, life: 0.85, w: 1.8 });
          for (var cb = 0; cb < 12; cb++) {
            var ang2 = (cb / 12) * 6.2831853 + Math.random() * 0.4;
            var sp = 2.4 + Math.random() * 3.6;
            curParts.push({ x: pc.x, y: pc.y, vx: Math.cos(ang2) * sp, vy: Math.sin(ang2) * sp, life: 1, r: 2.2 + Math.random() * 1.8 });
          }
        }
        pendingClicks.length = 0;
        if (clickWaves.length > 20) clickWaves.splice(0, clickWaves.length - 20);
      }

      var dxM = mx - lastCurX, dyM = my - lastCurY;
      var moved = (lastCurX >= 0) && (dxM > 2 || dxM < -2 || dyM > 2 || dyM < -2);
      if (moved) {
        if (cFx === 'sparks') {
          for (var s = 0; s < 3; s++) {
            curParts.push({ x: mx, y: my, vx: (Math.random() - 0.5) * 3.2, vy: (Math.random() - 0.5) * 3.2 - 0.4, life: 1, r: 1.6 + Math.random() * 2.4 });
          }
          if (curParts.length > 90) curParts.splice(0, curParts.length - 90);
        } else if (cFx === 'comet') {
          curTrail.push({ x: mx, y: my, life: 1 });
          if (curTrail.length > 26) curTrail.shift();
        } else if (cFx === 'ripples') {
          if (dxM * dxM + dyM * dyM > 484) {
            curParts.push({ x: mx, y: my, r: 6, life: 1 });
            if (curParts.length > 18) curParts.shift();
          }
        }
      }
      lastCurX = mx; lastCurY = my;

      if (cFx === 'sparks') {
        visCtx.fillStyle = cCol;
        var sw = 0;
        for (var p = 0; p < curParts.length; p++) {
          var pt = curParts[p];
          pt.x += pt.vx; pt.y += pt.vy; pt.life -= 0.032;
          if (pt.life <= 0) continue;
          curParts[sw++] = pt;
          visCtx.globalAlpha = pt.life;
          visCtx.beginPath(); visCtx.arc(pt.x, pt.y, pt.r * pt.life, 0, 6.2831853); visCtx.fill();
        }
        curParts.length = sw;
      } else if (cFx === 'comet') {
        visCtx.strokeStyle = cCol;
        visCtx.lineCap = 'round';
        var tw = 0, tLen = curTrail.length;
        for (var t = 0; t < tLen; t++) {
          var tr = curTrail[t];
          tr.life -= 0.045;
          if (t > 0 && tr.life > 0) {
            visCtx.globalAlpha = tr.life * 0.85;
            visCtx.lineWidth = Math.max(1, (t / tLen) * 6);
            visCtx.beginPath(); visCtx.moveTo(curTrail[t - 1].x, curTrail[t - 1].y); visCtx.lineTo(tr.x, tr.y); visCtx.stroke();
          }
          if (tr.life > 0) curTrail[tw++] = tr;
        }
        curTrail.length = tw;
      } else if (cFx === 'ripples' || cFx === 'clickwave') {
        visCtx.fillStyle = cCol;
        visCtx.strokeStyle = cCol;
        visCtx.lineWidth = 1.8;
        var rw = 0;
        for (var r = 0; r < curParts.length; r++) {
          var rp = curParts[r];
          if (rp.vx !== undefined) {
            rp.x += rp.vx; rp.y += rp.vy; rp.vx *= 0.96; rp.vy *= 0.96; rp.life -= 0.032;
            if (rp.life <= 0) continue;
            curParts[rw++] = rp;
            visCtx.globalAlpha = rp.life;
            visCtx.beginPath(); visCtx.arc(rp.x, rp.y, rp.r * rp.life, 0, 6.2831853); visCtx.fill();
          } else {
            rp.r += 2.6; rp.life -= 0.028;
            if (rp.life <= 0) continue;
            curParts[rw++] = rp;
            visCtx.globalAlpha = rp.life * 0.7;
            visCtx.beginPath(); visCtx.arc(rp.x, rp.y, rp.r, 0, 6.2831853); visCtx.stroke();
          }
        }
        curParts.length = rw;
      }
      // Render click shockwave rings for all active cursor modes
      if (clickWaves.length > 0) {
        visCtx.strokeStyle = cCol;
        var cww = 0;
        for (var cw = 0; cw < clickWaves.length; cw++) {
          var wv = clickWaves[cw];
          wv.r += 4.6; wv.life -= 0.032;
          if (wv.life <= 0) continue;
          clickWaves[cww++] = wv;
          visCtx.globalAlpha = wv.life * 0.85;
          visCtx.lineWidth = wv.w * wv.life;
          visCtx.beginPath(); visCtx.arc(wv.x, wv.y, wv.r, 0, 6.2831853); visCtx.stroke();
        }
        clickWaves.length = cww;
      }
      visCtx.globalAlpha = 1;
    }
  }

  // Universal Glass System Telemetry HUD (CPU / RAM)
  var sysEl = null, sysCpuTxt = null, sysRamTxt = null, sysCpuBar = null, sysRamBar = null;
  function ensureSysHudDom() {
    if (sysEl || !document.body) return;
    sysEl = document.createElement('div');
    sysEl.id = '__auraSysHud';
    sysEl.style.cssText = 'position:fixed;z-index:9999;pointer-events:none;display:none;min-width:190px;padding:12px 16px;border-radius:16px;background:rgba(5,9,20,0.62);backdrop-filter:blur(18px);border:1px solid rgba(56,189,248,0.28);box-shadow:0 12px 32px rgba(0,0,0,0.5),inset 0 1px 0 rgba(255,255,255,0.12);font-family:Cascadia Mono,Consolas,Segoe UI,monospace;color:#f1f5f9;';
    sysEl.innerHTML =
      '<div style=""font-size:9px;letter-spacing:1.8px;color:#38bdf8;margin-bottom:8px;opacity:0.9;"">AURAWALL · SYSTEM HUD</div>' +
      '<div style=""display:flex;justify-content:space-between;font-size:11px;margin-bottom:4px;""><span style=""color:#94a3b8;"">CPU</span><span id=""__awCpuVal"">0%</span></div>' +
      '<div style=""height:3px;border-radius:99px;background:rgba(255,255,255,0.1);overflow:hidden;margin-bottom:8px;""><div id=""__awCpuBar"" style=""height:100%;width:100%;background:linear-gradient(90deg,#0284c7,#38bdf8);transform-origin:left;transform:scaleX(0.05);transition:transform 400ms ease;""></div></div>' +
      '<div style=""display:flex;justify-content:space-between;font-size:11px;margin-bottom:4px;""><span style=""color:#94a3b8;"">RAM</span><span id=""__awRamVal"">0%</span></div>' +
      '<div style=""height:3px;border-radius:99px;background:rgba(255,255,255,0.1);overflow:hidden;""><div id=""__awRamBar"" style=""height:100%;width:100%;background:linear-gradient(90deg,#38bdf8,#e0f2fe);transform-origin:left;transform:scaleX(0.05);transition:transform 400ms ease;""></div></div>';
    document.body.appendChild(sysEl);
    sysCpuTxt = document.getElementById('__awCpuVal');
    sysRamTxt = document.getElementById('__awRamVal');
    sysCpuBar = document.getElementById('__awCpuBar');
    sysRamBar = document.getElementById('__awRamBar');
  }
  function renderSysHudLayout() {
    if (!clkCfg || !clkCfg.SystemHudEnabled) {
      if (sysEl) sysEl.style.display = 'none';
      return;
    }
    ensureSysHudDom();
    if (!sysEl) return;
    sysEl.style.display = 'block';
    sysEl.style.top = 'auto'; sysEl.style.bottom = 'auto'; sysEl.style.left = 'auto'; sysEl.style.right = 'auto';
    var p = clkCfg.SystemHudPosition || 'top-right';
    if (p === 'top-left') { sysEl.style.top = '28px'; sysEl.style.left = '28px'; }
    else if (p === 'bottom-left') { sysEl.style.bottom = '68px'; sysEl.style.left = '28px'; }
    else if (p === 'bottom-right') { sysEl.style.bottom = '68px'; sysEl.style.right = '28px'; }
    else { sysEl.style.top = '28px'; sysEl.style.right = '28px'; }
  }
  window.__auraSysStats = function(st) {
    if (!st || !clkCfg || !clkCfg.SystemHudEnabled) return;
    ensureSysHudDom();
    if (sysCpuTxt) sysCpuTxt.textContent = (st.cpu || 0) + '%';
    if (sysRamTxt) sysRamTxt.textContent = (st.ram || 0) + '% · ' + (st.usedGb || 0) + '/' + (st.totalGb || 0) + ' GB';
    if (sysCpuBar) sysCpuBar.style.transform = 'scaleX(' + Math.max(0.03, Math.min(1, (st.cpu || 0) / 100)) + ')';
    if (sysRamBar) sysRamBar.style.transform = 'scaleX(' + Math.max(0.03, Math.min(1, (st.ram || 0) / 100)) + ')';
  };

  // Universal Smart Night Dimmer & Eye-Care Overlay (applies cleanly over ANY wallpaper)
  var dimEl = null;
  function renderDimmerOverlay() {
    if (!clkCfg) return;
    var str = clkCfg.DimmerStrength || 0;
    var autoNight = !!clkCfg.AutoNightDimmer;
    var warm = !!clkCfg.WarmNightFilter;
    var hr = new Date().getHours();
    var isNight = (hr >= 22 || hr < 7);
    var effective = autoNight ? (isNight ? Math.max(str, 35) : str) : str;
    if (effective <= 0 && !(warm && (!autoNight || isNight))) {
      if (dimEl) dimEl.style.display = 'none';
      return;
    }
    if (!dimEl && document.body) {
      dimEl = document.createElement('div');
      dimEl.id = '__auraDimmer';
      dimEl.style.cssText = 'position:fixed;inset:0;z-index:9997;pointer-events:none;transition:background 450ms ease,opacity 450ms ease;';
      document.body.appendChild(dimEl);
    }
    if (!dimEl) return;
    dimEl.style.display = 'block';
    var op = Math.max(0, Math.min(0.78, effective / 100));
    dimEl.style.background = (warm && (!autoNight || isNight))
      ? ('rgba(24, 12, 4, ' + Math.max(op, 0.16).toFixed(2) + ')')
      : ('rgba(2, 4, 10, ' + op.toFixed(2) + ')');
  }

  // Universal Now Playing & Live Weather Glass HUD Widgets (interactive buttons + free drag + custom colors)
  var npEl = null, npTrackEl = null, npSrcEl = null, npEqEl = null, npHeaderEl = null;
  var npBtnPrev = null, npBtnPlay = null, npBtnNext = null;
  var wthEl = null, wthMainEl = null, wthSubEl = null;
  var lastMwData = null;
  var pendingClicks = [];
  var dragState = { target: null, offX: 0, offY: 0, wasDown: false, lastClickMs: 0 };

  function placeWidget(el, pos, scalePct, freeX, freeY) {
    if (!el) return;
    var sc = Math.max(0.65, Math.min(1.6, (scalePct || 100) / 100));
    el.style.top = 'auto'; el.style.bottom = 'auto'; el.style.left = 'auto'; el.style.right = 'auto';
    if (freeX !== undefined && freeY !== undefined && freeX >= 0 && freeY >= 0) {
      el.style.left = freeX + '%';
      el.style.top = freeY + '%';
      el.style.transformOrigin = 'top left';
      el.style.transform = 'scale(' + sc + ')';
      return;
    }
    if (pos === 'top-left') { el.style.top = '28px'; el.style.left = '28px'; el.style.transformOrigin = 'top left'; el.style.transform = 'scale(' + sc + ')'; }
    else if (pos === 'top-right') { el.style.top = '28px'; el.style.right = '28px'; el.style.transformOrigin = 'top right'; el.style.transform = 'scale(' + sc + ')'; }
    else if (pos === 'top-center') { el.style.top = '28px'; el.style.left = '50%'; el.style.transformOrigin = 'top center'; el.style.transform = 'translateX(-50%) scale(' + sc + ')'; }
    else if (pos === 'bottom-right') { el.style.bottom = '68px'; el.style.right = '28px'; el.style.transformOrigin = 'bottom right'; el.style.transform = 'scale(' + sc + ')'; }
    else if (pos === 'bottom-center') { el.style.bottom = '68px'; el.style.left = '50%'; el.style.transformOrigin = 'bottom center'; el.style.transform = 'translateX(-50%) scale(' + sc + ')'; }
    else { el.style.bottom = '68px'; el.style.left = '28px'; el.style.transformOrigin = 'bottom left'; el.style.transform = 'scale(' + sc + ')'; }
  }

  function ensureMediaWeatherDom() {
    if (!document.body) return;
    if (!document.getElementById('__awWidgetAnimCss')) {
      var ws = document.createElement('style');
      ws.id = '__awWidgetAnimCss';
      ws.textContent =
        '@keyframes __awNpEq{0%{transform:scaleY(0.25);}100%{transform:scaleY(1);}}' +
        '.__awNpEq{display:inline-flex;align-items:flex-end;gap:2px;height:12px;}' +
        '.__awNpEq i{width:2.5px;height:12px;border-radius:2px;background:var(--aw-np-acc,#38bdf8);display:block;transform-origin:bottom;animation:__awNpEq 0.55s ease-in-out infinite alternate;}' +
        '.__awNpEq i:nth-child(2){animation-delay:0.18s;opacity:0.75;}.__awNpEq i:nth-child(3){animation-delay:0.34s;}' +
        '.__awMbtn{width:26px;height:26px;border-radius:8px;display:inline-flex;align-items:center;justify-content:center;background:rgba(255,255,255,0.06);border:1px solid rgba(255,255,255,0.12);color:inherit;transition:transform 140ms ease,background 140ms ease,border-color 140ms ease;}' +
        '.__awMbtn.hov{transform:scale(1.16);background:rgba(255,255,255,0.18);border-color:var(--aw-np-acc,#38bdf8);}' +
        '.__awMbtn.act{transform:scale(0.86);background:var(--aw-np-acc,#38bdf8);color:#030712;}' +
        '.__awMbtn svg{transition:transform 220ms cubic-bezier(0.22,1,0.36,1),opacity 180ms ease;}' +
        '.__awMbtn.pop svg{animation:__awBtnPop 280ms cubic-bezier(0.22,1,0.36,1);}' +
        '@keyframes __awBtnPop{0%{transform:scale(0.55) rotate(-18deg);opacity:0.4;}60%{transform:scale(1.18) rotate(4deg);opacity:1;}100%{transform:scale(1) rotate(0deg);opacity:1;}}' +
        '@keyframes __awTrackIn{0%{opacity:0;transform:translateY(5px);}100%{opacity:1;transform:translateY(0);}}' +
        '.__awTrackAnim{animation:__awTrackIn 260ms cubic-bezier(0.22,1,0.36,1);}' +
        '.__awNpEq i{transition:transform 260ms ease,opacity 260ms ease;}' +
        '.__awNpEq.paused i{animation:none !important;opacity:0.28;transform:scaleY(0.26);}' +
        '#__auraNowPlaying.__awNpPaused{filter:saturate(0.55);}';
      document.head.appendChild(ws);
    }
    if (!npEl) {
      npEl = document.createElement('div');
      npEl.id = '__auraNowPlaying';
      npEl.style.cssText = 'position:fixed;z-index:9999;pointer-events:none;display:none;min-width:250px;max-width:390px;font-family:Segoe UI,sans-serif;color:#f1f5f9;transition:opacity 240ms ease,box-shadow 200ms ease;';
      npEl.innerHTML =
        '<div style=""display:flex;align-items:center;justify-content:space-between;gap:14px;"">' +
          '<div style=""min-width:0;flex:1;"">' +
            '<div id=""__awNpHdr"" style=""display:flex;align-items:center;gap:8px;margin-bottom:4px;"">' +
              '<span id=""__awNpEq"" class=""__awNpEq""><i></i><i></i><i></i></span>' +
              '<span id=""__awNpSrc"" style=""font-family:Cascadia Mono,Consolas,monospace;font-size:9.5px;letter-spacing:1.6px;color:#38bdf8;"">NOW PLAYING</span>' +
            '</div>' +
            '<div id=""__awNpTrack"" style=""font-size:13.5px;font-weight:600;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;""></div>' +
          '</div>' +
          '<div style=""display:flex;align-items:center;gap:5px;flex-shrink:0;"">' +
            '<span id=""__awBtnPrev"" class=""__awMbtn""><svg width=""12"" height=""12"" viewBox=""0 0 24 24"" fill=""none"" stroke=""currentColor"" stroke-width=""2.2"" stroke-linecap=""round"" stroke-linejoin=""round""><polygon points=""19 20 9 12 19 4 19 20""/><line x1=""5"" y1=""19"" x2=""5"" y2=""5""/></svg></span>' +
            '<span id=""__awBtnPlay"" class=""__awMbtn""><svg width=""12"" height=""12"" viewBox=""0 0 24 24"" fill=""none"" stroke=""currentColor"" stroke-width=""2.2"" stroke-linecap=""round"" stroke-linejoin=""round""><polygon points=""4 5 13 12 4 19 4 5""/><line x1=""17"" y1=""5"" x2=""17"" y2=""19""/><line x1=""21"" y1=""5"" x2=""21"" y2=""19""/></svg></span>' +
            '<span id=""__awBtnNext"" class=""__awMbtn""><svg width=""12"" height=""12"" viewBox=""0 0 24 24"" fill=""none"" stroke=""currentColor"" stroke-width=""2.2"" stroke-linecap=""round"" stroke-linejoin=""round""><polygon points=""5 4 15 12 5 20 5 4""/><line x1=""19"" y1=""5"" x2=""19"" y2=""19""/></svg></span>' +
          '</div>' +
        '</div>';
      document.body.appendChild(npEl);
      npTrackEl = document.getElementById('__awNpTrack');
      npSrcEl = document.getElementById('__awNpSrc');
      npEqEl = document.getElementById('__awNpEq');
      npHeaderEl = document.getElementById('__awNpHdr');
      npBtnPrev = document.getElementById('__awBtnPrev');
      npBtnPlay = document.getElementById('__awBtnPlay');
      npBtnNext = document.getElementById('__awBtnNext');
    }
    if (!wthEl) {
      wthEl = document.createElement('div');
      wthEl.id = '__auraWeather';
      wthEl.style.cssText = 'position:fixed;z-index:9999;pointer-events:none;display:none;font-family:Cascadia Mono,Consolas,Segoe UI,monospace;color:#e0f2fe;transition:opacity 240ms ease,box-shadow 200ms ease;';
      wthEl.innerHTML =
        '<div id=""__awWthMain"" style=""font-size:12px;font-weight:600;letter-spacing:0.6px;""></div>' +
        '<div id=""__awWthSub"" style=""font-size:10px;opacity:0.78;margin-top:4px;display:none;""></div>';
      document.body.appendChild(wthEl);
      wthMainEl = document.getElementById('__awWthMain');
      wthSubEl = document.getElementById('__awWthSub');
    }
  }

  var rectCacheTs = 0, npRectC = null, wthRectC = null, prevRectC = null, playRectC = null, nextRectC = null;
  function invalidateWidgetRects() { rectCacheTs = 0; }
  addEventListener('resize', invalidateWidgetRects);
  function refreshWidgetRects() {
    var nowMs = Date.now();
    if (nowMs - rectCacheTs < 550) return;
    rectCacheTs = nowMs;
    npRectC = (npEl && npEl.style.display !== 'none') ? npEl.getBoundingClientRect() : null;
    wthRectC = (wthEl && wthEl.style.display !== 'none') ? wthEl.getBoundingClientRect() : null;
    prevRectC = (npRectC && npBtnPrev) ? npBtnPrev.getBoundingClientRect() : null;
    playRectC = (npRectC && npBtnPlay) ? npBtnPlay.getBoundingClientRect() : null;
    nextRectC = (npRectC && npBtnNext) ? npBtnNext.getBoundingClientRect() : null;
  }
  function hitRect(r, px, py) {
    return r && r.width > 0 && px >= r.left && px <= r.right && py >= r.top && py <= r.bottom;
  }

  function handleDesktopWidgetsMouse(nx, ny, down) {
    var hasNp = npEl && npEl.style.display !== 'none';
    var hasWth = wthEl && wthEl.style.display !== 'none';
    var justDown = down && !dragState.wasDown;
    var justUp = !down && dragState.wasDown;
    dragState.wasDown = down;
    if (!hasNp && !hasWth && !dragState.target) return false;

    var px = nx * window.innerWidth;
    var py = ny * window.innerHeight;
    if (justDown) rectCacheTs = 0;
    refreshWidgetRects();

    // 1. Hover states for media buttons on desktop widget (using cached rects -> zero layout thrash)
    if (hasNp) {
      var hPrev = hitRect(prevRectC, px, py);
      var hPlay = hitRect(playRectC, px, py);
      var hNext = hitRect(nextRectC, px, py);
      if (npBtnPrev) npBtnPrev.classList.toggle('hov', hPrev);
      if (npBtnPlay) npBtnPlay.classList.toggle('hov', hPlay);
      if (npBtnNext) npBtnNext.classList.toggle('hov', hNext);

      if (justDown && (hPrev || hPlay || hNext)) {
        var nowMs = Date.now();
        if (nowMs - dragState.lastClickMs > 260) {
          dragState.lastClickMs = nowMs;
          var cmd = hPrev ? 'mediaPrev' : (hPlay ? 'mediaPlayPause' : 'mediaNext');
          var actBtn = hPrev ? npBtnPrev : (hPlay ? npBtnPlay : npBtnNext);
          if (actBtn) { actBtn.classList.add('act'); setTimeout(function(){ if (actBtn) actBtn.classList.remove('act'); }, 180); }
          if (hPlay) {
            npOptimisticUntil = nowMs + 950;
            applyNpPlayState(!npCurPaused, true);
          } else {
            npOptimisticUntil = nowMs + 600;
            applyNpPlayState(false, false);
          }
          if (window.chrome && window.chrome.webview) window.chrome.webview.postMessage(cmd);
        }
        return true;
      }
    }

    // 2. Free drag-and-drop for Now Playing & Weather widgets directly on desktop
    if (justDown) {
      if (hasNp && hitRect(npRectC, px, py)) {
        dragState.target = 'np';
        dragState.offX = px - npRectC.left;
        dragState.offY = py - npRectC.top;
        return true;
      } else if (hasWth && hitRect(wthRectC, px, py)) {
        dragState.target = 'wth';
        dragState.offX = px - wthRectC.left;
        dragState.offY = py - wthRectC.top;
        return true;
      }
    } else if (down && dragState.target) {
      var el = dragState.target === 'np' ? npEl : wthEl;
      if (el) {
        var xPct = Math.max(0, Math.min(96, ((px - dragState.offX) / Math.max(1, window.innerWidth)) * 100));
        var yPct = Math.max(0, Math.min(94, ((py - dragState.offY) / Math.max(1, window.innerHeight)) * 100));
        var sc = dragState.target === 'np' ? ((clkCfg && clkCfg.NowPlayingScale) || 100) : ((clkCfg && clkCfg.WeatherScale) || 100);
        placeWidget(el, '', sc, xPct, yPct);
        if (clkCfg) {
          if (dragState.target === 'np') { clkCfg.NowPlayingX = xPct; clkCfg.NowPlayingY = yPct; }
          else { clkCfg.WeatherX = xPct; clkCfg.WeatherY = yPct; }
        }
      }
    } else if (justUp && dragState.target) {
      var tgt = dragState.target;
      dragState.target = null;
      invalidateWidgetRects();
      if (clkCfg && window.chrome && window.chrome.webview) {
        var fx = tgt === 'np' ? clkCfg.NowPlayingX : clkCfg.WeatherX;
        var fy = tgt === 'np' ? clkCfg.NowPlayingY : clkCfg.WeatherY;
        if (fx >= 0 && fy >= 0) {
          window.chrome.webview.postMessage('moveWidget:' + tgt + ':' + fx.toFixed(1) + ':' + fy.toFixed(1));
        }
      }
    }
  }

  var origAuraMouse = window.__auraMouse;
  window.__auraMouse = function(x, y, down) {
    var prevDown = !!dragState.wasDown;
    if (origAuraMouse) origAuraMouse(x, y, down);
    var consumed = false;
    try { consumed = !!handleDesktopWidgetsMouse(x, y, !!down); } catch(e) {}
    if (!consumed && down && !prevDown && clkCfg && clkCfg.CursorEffect && clkCfg.CursorEffect !== 'none') {
      pendingClicks.push({ x: x * window.innerWidth, y: y * window.innerHeight });
    }
  };

  function applyMediaWeatherStyle() {
    if (!clkCfg) return;
    ensureMediaWeatherDom();
    var c = clkCfg;
    if (npEl) {
      var npSt = c.NowPlayingStyle || 'glass';
      var npOp = (c.NowPlayingOpacity !== undefined ? c.NowPlayingOpacity : 92) / 100;
      var npTxt = c.NowPlayingTextColor || '#f1f5f9';
      var npAcc = c.NowPlayingAccentColor || '#38bdf8';
      npEl.style.opacity = String(npOp);
      npEl.style.color = npTxt;
      npEl.style.setProperty('--aw-np-acc', npAcc);
      if (npSrcEl) npSrcEl.style.color = npAcc;
      if (!dragState.target || dragState.target !== 'np') {
        placeWidget(npEl, c.NowPlayingPosition || 'bottom-left', c.NowPlayingScale || 100, c.NowPlayingX, c.NowPlayingY);
      }
      if (npSt === 'minimal') {
        npEl.style.padding = '4px 6px'; npEl.style.borderRadius = '0'; npEl.style.background = 'transparent';
        npEl.style.backdropFilter = 'none'; npEl.style.border = 'none'; npEl.style.boxShadow = 'none';
        npEl.style.textShadow = '0 2px 12px rgba(0,0,0,0.85)';
      } else if (npSt === 'neon') {
        npEl.style.padding = '12px 18px'; npEl.style.borderRadius = '16px'; npEl.style.background = 'rgba(4,8,18,0.72)';
        npEl.style.backdropFilter = 'blur(20px)'; npEl.style.border = '1.5px solid ' + npAcc;
        npEl.style.boxShadow = '0 0 26px ' + npAcc + '48, inset 0 0 14px ' + npAcc + '20';
      } else if (npSt === 'pill') {
        npEl.style.padding = '8px 18px'; npEl.style.borderRadius = '99px'; npEl.style.background = 'rgba(5,9,20,0.68)';
        npEl.style.backdropFilter = 'blur(18px)'; npEl.style.border = '1px solid ' + npAcc + '55';
        npEl.style.boxShadow = '0 10px 28px rgba(0,0,0,0.45)';
      } else {
        npEl.style.padding = '11px 16px'; npEl.style.borderRadius = '16px'; npEl.style.background = 'rgba(5,9,20,0.64)';
        npEl.style.backdropFilter = 'blur(18px)'; npEl.style.border = '1px solid ' + npAcc + '4a';
        npEl.style.boxShadow = '0 12px 32px rgba(0,0,0,0.5), inset 0 1px 0 rgba(255,255,255,0.12)';
      }
      if (npEqEl) npEqEl.style.display = c.NowPlayingShowEq !== false ? 'inline-flex' : 'none';
      if (npSrcEl) npSrcEl.style.display = c.NowPlayingShowSource !== false ? 'inline' : 'none';
      if (npHeaderEl) npHeaderEl.style.display = (c.NowPlayingShowEq !== false || c.NowPlayingShowSource !== false) ? 'flex' : 'none';
    }
    if (wthEl) {
      var wSt = c.WeatherStyle || 'pill';
      var wOp = (c.WeatherOpacity !== undefined ? c.WeatherOpacity : 92) / 100;
      var wTxt = c.WeatherTextColor || '#e0f2fe';
      var wAcc = c.WeatherAccentColor || '#38bdf8';
      wthEl.style.opacity = String(wOp);
      wthEl.style.color = wTxt;
      if (!dragState.target || dragState.target !== 'wth') {
        placeWidget(wthEl, c.WeatherPosition || 'top-left', c.WeatherScale || 100, c.WeatherX, c.WeatherY);
      }
      if (wSt === 'minimal') {
        wthEl.style.padding = '4px 6px'; wthEl.style.borderRadius = '0'; wthEl.style.background = 'transparent';
        wthEl.style.backdropFilter = 'none'; wthEl.style.border = 'none'; wthEl.style.boxShadow = 'none';
        wthEl.style.textShadow = '0 2px 12px rgba(0,0,0,0.85)';
      } else if (wSt === 'card') {
        wthEl.style.padding = '12px 18px'; wthEl.style.borderRadius = '16px'; wthEl.style.background = 'rgba(5,9,20,0.66)';
        wthEl.style.backdropFilter = 'blur(18px)'; wthEl.style.border = '1px solid ' + wAcc + '52';
        wthEl.style.boxShadow = '0 12px 32px rgba(0,0,0,0.5), inset 0 1px 0 rgba(255,255,255,0.12)';
      } else {
        wthEl.style.padding = '9px 16px'; wthEl.style.borderRadius = '99px'; wthEl.style.background = 'rgba(5,9,20,0.62)';
        wthEl.style.backdropFilter = 'blur(18px)'; wthEl.style.border = '1px solid ' + wAcc + '4a';
        wthEl.style.boxShadow = '0 10px 28px rgba(0,0,0,0.45), inset 0 1px 0 rgba(255,255,255,0.12)';
      }
      if (wthSubEl && lastMwData) {
        var showDet = c.WeatherShowDetails !== false && wSt === 'card' && lastMwData.weatherDetails;
        wthSubEl.style.display = showDet ? 'block' : 'none';
      }
    }
  }

  var SVG_PLAY_BTN = '<svg width=""12"" height=""12"" viewBox=""0 0 24 24"" fill=""currentColor"" stroke=""none""><polygon points=""6 4 20 12 6 20 6 4""/></svg>';
  var SVG_PAUSE_BTN = '<svg width=""12"" height=""12"" viewBox=""0 0 24 24"" fill=""none"" stroke=""currentColor"" stroke-width=""2.4"" stroke-linecap=""round"" stroke-linejoin=""round""><rect x=""6"" y=""4"" width=""4"" height=""16"" rx=""1""/><rect x=""14"" y=""4"" width=""4"" height=""16"" rx=""1""/></svg>';
  var npCurPaused = false;
  var npOptimisticUntil = 0;
  var npLastTrackStr = '';

  function applyNpPlayState(paused, animateBtn) {
    var changed = (npCurPaused !== !!paused);
    npCurPaused = !!paused;
    var srcName = (lastMwData && lastMwData.source) ? lastMwData.source : 'NOW PLAYING';
    if (npSrcEl) {
      npSrcEl.textContent = srcName + (npCurPaused ? ' · PAUSED' : ' · LIVE');
      npSrcEl.style.opacity = npCurPaused ? '0.62' : '1';
    }
    if (npEqEl) npEqEl.classList.toggle('paused', npCurPaused);
    if (npEl) npEl.classList.toggle('__awNpPaused', npCurPaused);
    if (npBtnPlay) {
      var wantSvg = npCurPaused ? SVG_PLAY_BTN : SVG_PAUSE_BTN;
      if (npBtnPlay.innerHTML !== wantSvg) npBtnPlay.innerHTML = wantSvg;
      if (animateBtn || changed) {
        npBtnPlay.classList.remove('pop');
        void npBtnPlay.offsetWidth;
        npBtnPlay.classList.add('pop');
      }
    }
  }

  window.__auraMediaWeather = function(d) {
    if (!d) return;
    lastMwData = d;
    ensureMediaWeatherDom();
    applyMediaWeatherStyle();
    if (clkCfg && clkCfg.Enabled) renderGlobalClock();
    if (npEl) {
      if (d.nowPlaying && d.track) {
        npEl.style.display = 'block';
        if (npTrackEl && d.track !== npLastTrackStr) {
          npLastTrackStr = d.track;
          npTrackEl.textContent = d.track;
          npTrackEl.classList.remove('__awTrackAnim');
          void npTrackEl.offsetWidth;
          npTrackEl.classList.add('__awTrackAnim');
        }
        var incomingPaused = !!d.isPaused;
        if (Date.now() >= npOptimisticUntil || incomingPaused === npCurPaused) {
          applyNpPlayState(incomingPaused, false);
        } else {
          if (npSrcEl) npSrcEl.textContent = (d.source || 'NOW PLAYING') + (npCurPaused ? ' · PAUSED' : ' · LIVE');
        }
      } else {
        npEl.style.display = 'none';
      }
    }
    if (wthEl) {
      if (d.weather && d.weatherText) {
        wthEl.style.display = 'block';
        if (wthMainEl) wthMainEl.textContent = d.weatherText;
        if (wthSubEl) {
          var showDet = clkCfg && clkCfg.WeatherShowDetails !== false && (clkCfg.WeatherStyle === 'card') && d.weatherDetails;
          wthSubEl.textContent = d.weatherDetails || '';
          wthSubEl.style.display = showDet ? 'block' : 'none';
        }
      } else {
        wthEl.style.display = 'none';
      }
    }
  };

  window.__auraUpdateClock = function(cfg) {
    clkCfg = cfg;
    invalidateWidgetRects();
    renderGlobalClock();
    renderSysHudLayout();
    renderDimmerOverlay();
    applyMediaWeatherStyle();
    if (npEl && (!cfg || !cfg.NowPlayingEnabled)) npEl.style.display = 'none';
    if (wthEl && (!cfg || !cfg.WeatherEnabled)) wthEl.style.display = 'none';
    if (hasOverlayActive()) {
      if (!visRaf) visRaf = requestAnimationFrame(drawGlobalVis);
    } else if (visCv) {
      visCv.style.display = 'none';
    }
  };
  window.__aura._dimInt = setInterval(function(){ if (!window.__aura.paused && clkCfg && clkCfg.AutoNightDimmer) renderDimmerOverlay(); }, 30000);
  window.__aura._clkInt = setInterval(function(){ if (!window.__aura.paused && clkCfg && clkCfg.Enabled) tickClockText(); }, 500);
})();

window.__auraCaptureThumb = function(tw, th) {
  try {
    var list = document.querySelectorAll('canvas');
    var best = null, bestArea = 0;
    for (var i = 0; i < list.length; i++) {
      var c = list[i];
      var area = (c.width || 0) * (c.height || 0);
      if (area > bestArea) { best = c; bestArea = area; }
    }
    if (!best || bestArea < 64) return '';
    var w = tw || 480, h = th || 270;
    var out = document.createElement('canvas');
    out.width = w; out.height = h;
    var ctx = out.getContext('2d');
    ctx.fillStyle = '#060812';
    ctx.fillRect(0, 0, w, h);
    var sw = best.width, sh = best.height;
    var scale = Math.max(w / sw, h / sh);
    var dw = sw * scale, dh = sh * scale;
    ctx.drawImage(best, (w - dw) * 0.5, (h - dh) * 0.5, dw, dh);
    return out.toDataURL('image/jpeg', 0.86);
  } catch (e) { return ''; }
};
if (window.__auraThumbMode) {
  (function(){
    var ph = 0.6;
    function pumpSyntheticAudio() {
      if (window.__aura.disposed) return;
      ph += 0.18;
      var bands = window.__aura.audio.bands;
      for (var i = 0; i < 32; i++) {
        var norm = i / 31;
        bands[i] = Math.max(0.08, Math.min(0.95, 0.52 + 0.34 * Math.sin(ph + i * 0.42) * (1.0 - norm * 0.35)));
      }
      window.__aura.audio.bass = 0.66 + 0.14 * Math.sin(ph);
      window.__aura.audio.mid = 0.54 + 0.12 * Math.cos(ph * 1.3);
      window.__aura.audio.treble = 0.46 + 0.10 * Math.sin(ph * 1.7);
      window.__aura.audio.peak = 0.72;
      if (typeof window.onAuraAudio === 'function') {
        try { window.onAuraAudio(window.__aura.audio); } catch(e){}
      }
    }
    setTimeout(pumpSyntheticAudio, 60);
    window.__aura._thumbAudInt = setInterval(pumpSyntheticAudio, 75);
  })();
}
window.addEventListener('beforeunload', window.__auraDispose);
</script>";

        private const string PresetsStampSuffix = "_thumb5";

        public static List<WallpaperItem> EnsureBuiltInPresets()
        {
            string presetsDir = ConfigStore.PresetsDir;
            string verFile = Path.Combine(presetsDir, ".presets_ver");
            string expectedVer = AppUpdater.CurrentVersion + PresetsStampSuffix;
            bool needsWrite = true;
            try
            {
                if (File.Exists(verFile) && File.ReadAllText(verFile).Trim() == expectedVer)
                    needsWrite = false;
            }
            catch { }

            List<WallpaperItem> items = new List<WallpaperItem>();

            // 1. Aurora Borealis Shader (WebGL)
            string auroraPath = Path.Combine(presetsDir, "aurora_shader.html");
            if (needsWrite || !File.Exists(auroraPath)) File.WriteAllText(auroraPath, GetAuroraShaderHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_aurora",
                Title = "Северное сияние (WebGL)",
                Type = "shader",
                Category = "Шейдеры",
                Author = "AuraWall",
                Description = "Процедурный GLSL-шейдер северного сияния со звёздами и реакцией на звук.",
                EntryPath = auroraPath,
                AccentColor = "#22d3ee",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Range("speed", "Скорость", 0.1, 3.0, 0.1, 1.0),
                    Color("color1", "Основной цвет", "#00f5a0"),
                    Color("color2", "Вторичный цвет", "#00d9f5"),
                    Range("stars", "Яркость звёзд", 0.0, 2.0, 0.1, 1.0),
                    Range("audioBoost", "Реакция на звук", 0.0, 2.5, 0.1, 1.0)
                },
                Params = DefaultParams(
                    "speed", 1.0, "color1", "#00f5a0", "color2", "#00d9f5", "stars", 1.0, "audioBoost", 1.0)
            });

            // 2. Neon Audio Spectrum
            string neonPath = Path.Combine(presetsDir, "neon_spectrum.html");
            if (needsWrite || !File.Exists(neonPath)) File.WriteAllText(neonPath, GetNeonSpectrumHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_neon_audio",
                Title = "Неоновый аудио-спектр",
                Type = "audio",
                Category = "Аудио-реактивные",
                Author = "AuraWall",
                Description = "64-полосный круговой и линейный WASAPI-визуализатор с басовым импульсом.",
                EntryPath = neonPath,
                AccentColor = "#f43f5e",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("primaryColor", "Цвет спектра", "#f43f5e"),
                    Color("secondaryColor", "Цвет свечения", "#38bdf8"),
                    Range("sensitivity", "Чувствительность", 0.3, 3.0, 0.1, 1.2),
                    Toggle("showClock", "Показывать часы", true),
                    Select("mode", "Режим", "Кольцо + Волны", new List<string> { "Кольцо + Волны", "Только кольцо", "Горизонтальные бары" })
                },
                Params = DefaultParams(
                    "primaryColor", "#f43f5e", "secondaryColor", "#38bdf8", "sensitivity", 1.2, "showClock", true, "mode", "Кольцо + Волны")
            });

            // 3. Cyberpunk Matrix Rain
            string matrixPath = Path.Combine(presetsDir, "cyber_matrix.html");
            if (needsWrite || !File.Exists(matrixPath)) File.WriteAllText(matrixPath, GetMatrixHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_matrix",
                Title = "Киберпанк Матрица",
                Type = "web",
                Category = "Интерактивные",
                Author = "AuraWall",
                Description = "Потоки неоновых символов с отталкиванием от курсора и аудио-ускорением.",
                EntryPath = matrixPath,
                AccentColor = "#10b981",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("glyphColor", "Цвет символов", "#10b981"),
                    Color("bgColor", "Цвет фона", "#030712"),
                    Range("speed", "Скорость падения", 0.3, 3.0, 0.1, 1.0),
                    Range("density", "Плотность", 10, 32, 2, 18),
                    Toggle("mouseRepel", "Реакция на курсор", true)
                },
                Params = DefaultParams(
                    "glyphColor", "#10b981", "bgColor", "#030712", "speed", 1.0, "density", 18, "mouseRepel", true)
            });

            // 4. Constellation Particles
            string particlesPath = Path.Combine(presetsDir, "constellation.html");
            if (needsWrite || !File.Exists(particlesPath)) File.WriteAllText(particlesPath, GetConstellationHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_constellation",
                Title = "Созвездия и Частицы",
                Type = "web",
                Category = "Интерактивные",
                Author = "AuraWall",
                Description = "Интерактивная сеть частиц, притягивающихся к курсору и пульсирующих под бит.",
                EntryPath = particlesPath,
                AccentColor = "#8b5cf6",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("particleColor", "Цвет частиц", "#a78bfa"),
                    Color("bgTop", "Градиент верх", "#0f172a"),
                    Color("bgBottom", "Градиент низ", "#1e1b4b"),
                    Range("count", "Количество частиц", 30, 180, 10, 90),
                    Range("speed", "Скорость", 0.2, 2.5, 0.1, 1.0)
                },
                Params = DefaultParams(
                    "particleColor", "#a78bfa", "bgTop", "#0f172a", "bgBottom", "#1e1b4b", "count", 90, "speed", 1.0)
            });

            // 5. Liquid Plasma Shader
            string plasmaPath = Path.Combine(presetsDir, "liquid_plasma.html");
            if (needsWrite || !File.Exists(plasmaPath)) File.WriteAllText(plasmaPath, GetPlasmaShaderHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_plasma",
                Title = "Жидкая плазма (WebGL)",
                Type = "shader",
                Category = "Шейдеры",
                Author = "AuraWall",
                Description = "Плавные металлические волны в реальном времени с интерактивным откликом на мышь.",
                EntryPath = plasmaPath,
                AccentColor = "#ec4899",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("tintA", "Оттенок A", "#6366f1"),
                    Color("tintB", "Оттенок B", "#ec4899"),
                    Range("speed", "Скорость течения", 0.2, 2.5, 0.1, 0.9),
                    Range("scale", "Масштаб волн", 1.0, 6.0, 0.5, 3.0)
                },
                Params = DefaultParams(
                    "tintA", "#6366f1", "tintB", "#ec4899", "speed", 0.9, "scale", 3.0)
            });

            // 6. Minimalist Glass Clock HUD
            string clockPath = Path.Combine(presetsDir, "glass_hud.html");
            if (needsWrite || !File.Exists(clockPath)) File.WriteAllText(clockPath, GetGlassHudHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_glass_hud",
                Title = "Стеклянный HUD и Часы",
                Type = "web",
                Category = "Виджеты",
                Author = "AuraWall",
                Description = "Минималистичный рабочий стол с живым градиентом, часами и аудио-кольцом.",
                EntryPath = clockPath,
                AccentColor = "#38bdf8",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("accent", "Акцентный цвет", "#38bdf8"),
                    Color("bg1", "Фон 1", "#090d16"),
                    Color("bg2", "Фон 2", "#111827"),
                    Toggle("showSeconds", "Показывать секунды", true),
                    Toggle("use24h", "24-часовой формат", true)
                },
                Params = DefaultParams(
                    "accent", "#00f0ff", "bg1", "#050811", "bg2", "#111827", "showSeconds", true, "use24h", true)
            });

            // 7. Cyberpunk Synthwave Horizon
            string synthPath = Path.Combine(presetsDir, "synthwave_horizon.html");
            if (needsWrite || !File.Exists(synthPath)) File.WriteAllText(synthPath, GetSynthwaveHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_synthwave",
                Title = "Синтвейв Горизонт (3D)",
                Type = "web",
                Category = "Интерактивные",
                Author = "AuraWall",
                Description = "Бесконечная 3D-сетка ретровейва, неоновое солнце, горы и пульсация под бас.",
                EntryPath = synthPath,
                AccentColor = "#f472b6",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("gridColor", "Цвет сетки", "#00f0ff"),
                    Color("sunTop", "Солнце (верх)", "#fde047"),
                    Color("sunBottom", "Солнце (низ)", "#f43f5e"),
                    Range("speed", "Скорость полёта", 0.2, 3.0, 0.1, 1.0),
                    Toggle("showSun", "Показывать солнце", true)
                },
                Params = DefaultParams(
                    "gridColor", "#00f0ff", "sunTop", "#fde047", "sunBottom", "#f43f5e", "speed", 1.0, "showSun", true)
            });

            // 8. Black Hole Event Horizon (WebGL)
            string bhPath = Path.Combine(presetsDir, "black_hole.html");
            if (needsWrite || !File.Exists(bhPath)) File.WriteAllText(bhPath, GetBlackHoleShaderHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_blackhole",
                Title = "Горизонт Событий (WebGL)",
                Type = "shader",
                Category = "Шейдеры",
                Author = "AuraWall",
                Description = "Аккреционный диск чёрной дыры с гравитационным свечением и реакцией на звук.",
                EntryPath = bhPath,
                AccentColor = "#fb923c",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("ringColor", "Цвет аккреции", "#fb923c"),
                    Color("glowColor", "Цвет ореола", "#8b5cf6"),
                    Range("spin", "Скорость вращения", 0.2, 3.0, 0.1, 1.0),
                    Range("radius", "Размер ядра", 0.12, 0.35, 0.01, 0.22)
                },
                Params = DefaultParams(
                    "ringColor", "#fb923c", "glowColor", "#8b5cf6", "spin", 1.0, "radius", 0.22)
            });

            // 9. Starfield Warp 3D
            string warpPath = Path.Combine(presetsDir, "starfield_warp.html");
            if (needsWrite || !File.Exists(warpPath)) File.WriteAllText(warpPath, GetStarfieldWarpHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_warp",
                Title = "Гиперпрыжок (3D Warp)",
                Type = "web",
                Category = "Интерактивные",
                Author = "AuraWall",
                Description = "Полёт сквозь звёздное поле в 3D с управлением курсором и ускорением под бас.",
                EntryPath = warpPath,
                AccentColor = "#38bdf8",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("starColor", "Цвет звёзд", "#e0f2fe"),
                    Color("trailColor", "Цвет шлейфа", "#38bdf8"),
                    Range("speed", "Скорость варпа", 0.3, 4.0, 0.1, 1.2),
                    Range("count", "Количество звёзд", 150, 700, 50, 350)
                },
                Params = DefaultParams("starColor", "#e0f2fe", "trailColor", "#38bdf8", "speed", 1.2, "count", 350)
            });

            // 10. Glacial Ocean Waves (WebGL)
            string oceanPath = Path.Combine(presetsDir, "glacial_ocean.html");
            if (needsWrite || !File.Exists(oceanPath)) File.WriteAllText(oceanPath, GetOceanShaderHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_ocean",
                Title = "Ночной Океан (WebGL)",
                Type = "shader",
                Category = "Шейдеры",
                Author = "AuraWall",
                Description = "Спокойные ночные волны с ледяным отражением горизонта и реакцией на звук.",
                EntryPath = oceanPath,
                AccentColor = "#38bdf8",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("waterColor", "Оттенок воды", "#0c4a6e"),
                    Color("glintColor", "Цвет бликов", "#38bdf8"),
                    Range("speed", "Скорость волн", 0.2, 2.5, 0.1, 0.8),
                    Range("chop", "Высота волн", 0.5, 2.5, 0.1, 1.2)
                },
                Params = DefaultParams("waterColor", "#0c4a6e", "glintColor", "#38bdf8", "speed", 0.8, "chop", 1.2)
            });

            // 11. Minimalist Topography Lines
            string topoPath = Path.Combine(presetsDir, "topography_lines.html");
            if (needsWrite || !File.Exists(topoPath)) File.WriteAllText(topoPath, GetTopographyHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_topography",
                Title = "Топография (Minimal)",
                Type = "web",
                Category = "Шейдеры",
                Author = "AuraWall",
                Description = "Минималистичные анимированные топографические линии с реакцией на мышь и звук.",
                EntryPath = topoPath,
                AccentColor = "#38bdf8",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("lineColor", "Цвет линий", "#38bdf8"),
                    Color("bgColor", "Цвет фона", "#040710"),
                    Range("speed", "Скорость течения", 0.2, 2.5, 0.1, 0.7),
                    Range("levels", "Плотность линий", 6, 18, 1, 11)
                },
                Params = DefaultParams("lineColor", "#38bdf8", "bgColor", "#040710", "speed", 0.7, "levels", 11)
            });

            // 12. 3D Isometric Glass Wave
            string isoPath = Path.Combine(presetsDir, "isometric_wave.html");
            if (needsWrite || !File.Exists(isoPath)) File.WriteAllText(isoPath, GetIsometricWaveHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_isometric",
                Title = "Изометрическая Волна (3D)",
                Type = "web",
                Category = "Интерактивные",
                Author = "AuraWall",
                Description = "Минималистичная 3D-матрица изометрических колонн с волной от курсора и баса.",
                EntryPath = isoPath,
                AccentColor = "#38bdf8",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("topColor", "Цвет граней", "#38bdf8"),
                    Color("bgColor", "Цвет фона", "#040710"),
                    Range("speed", "Скорость волны", 0.2, 2.5, 0.1, 1.0),
                    Range("height", "Амплитуда", 15, 75, 5, 42)
                },
                Params = DefaultParams("topColor", "#38bdf8", "bgColor", "#040710", "speed", 1.0, "height", 42)
            });

            // 13. Fluid Ink Silk Shader (WebGL)
            string inkPath = Path.Combine(presetsDir, "fluid_ink.html");
            if (needsWrite || !File.Exists(inkPath)) File.WriteAllText(inkPath, GetFluidInkShaderHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_ink",
                Title = "Жидкие Чернила (WebGL)",
                Type = "shader",
                Category = "Шейдеры",
                Author = "AuraWall",
                Description = "Гипнотические тёмные шёлковые потоки с вихрями от курсора и аудио-свечением.",
                EntryPath = inkPath,
                AccentColor = "#38bdf8",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("inkColor", "Цвет свечения", "#38bdf8"),
                    Color("baseColor", "Цвет базы", "#040710"),
                    Range("speed", "Скорость потока", 0.2, 2.5, 0.1, 0.75),
                    Range("contrast", "Контраст шёлка", 0.6, 2.2, 0.1, 1.3)
                },
                Params = DefaultParams("inkColor", "#38bdf8", "baseColor", "#040710", "speed", 0.75, "contrast", 1.3)
            });

            // 14. Obsidian Liquid Mercury (WebGL)
            string mercPath = Path.Combine(presetsDir, "liquid_mercury.html");
            if (needsWrite || !File.Exists(mercPath)) File.WriteAllText(mercPath, GetLiquidMercuryShaderHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_mercury",
                Title = "Жидкая Ртуть (WebGL)",
                Type = "shader",
                Category = "Шейдеры",
                Author = "AuraWall",
                Description = "Тёмный жидкий металл с зеркальными ледяными бликами, рябью от курсора и басовой волной.",
                EntryPath = mercPath,
                AccentColor = "#38bdf8",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("specColor", "Цвет бликов", "#e0f2fe"),
                    Color("rimColor", "Неоновый отблеск", "#38bdf8"),
                    Range("speed", "Скорость течения", 0.2, 2.5, 0.1, 0.85),
                    Range("gloss", "Глянец металла", 0.5, 2.5, 0.1, 1.4)
                },
                Params = DefaultParams("specColor", "#e0f2fe", "rimColor", "#38bdf8", "speed", 0.85, "gloss", 1.4)
            });

            // 15. Cyber Rain Window (Interactive Canvas)
            string rainPath = Path.Combine(presetsDir, "cyber_rain_window.html");
            if (needsWrite || !File.Exists(rainPath)) File.WriteAllText(rainPath, GetCyberRainWindowHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_cyber_rain",
                Title = "Ночной Дождь на Стекле",
                Type = "web",
                Category = "Интерактивные",
                Author = "AuraWall",
                Description = "Реалистичные капли дождя на ночном окне с размытыми огнями города и параллаксом.",
                EntryPath = rainPath,
                AccentColor = "#38bdf8",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("accentColor", "Цвет огней", "#38bdf8"),
                    Range("density", "Интенсивность дождя", 30, 160, 10, 85),
                    Range("speed", "Скорость капель", 0.4, 2.2, 0.1, 1.0),
                    Range("bokeh", "Огни города", 10, 50, 5, 26)
                },
                Params = DefaultParams("accentColor", "#38bdf8", "density", 85, "speed", 1.0, "bokeh", 26)
            });

            // 16. Solar Eclipse Corona (WebGL + WASAPI)
            string eclPath = Path.Combine(presetsDir, "solar_eclipse.html");
            if (needsWrite || !File.Exists(eclPath)) File.WriteAllText(eclPath, GetSolarEclipseShaderHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_eclipse",
                Title = "Солнечное Затмение (WebGL)",
                Type = "audio",
                Category = "Аудио-реактивные",
                Author = "AuraWall",
                Description = "Полное затмение с живой плазменной короной, реагирующей на басы и курсор мыши.",
                EntryPath = eclPath,
                AccentColor = "#38bdf8",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("coronaColor", "Цвет короны", "#38bdf8"),
                    Color("coreRim", "Цвет кромки", "#e0f2fe"),
                    Range("speed", "Скорость плазмы", 0.2, 2.5, 0.1, 1.0),
                    Range("audioBoost", "Реакция на бас", 0.0, 2.5, 0.1, 1.3)
                },
                Params = DefaultParams("coronaColor", "#38bdf8", "coreRim", "#e0f2fe", "speed", 1.0, "audioBoost", 1.3)
            });

            // 17. Deep Space Nebula (WebGL)
            string nebPath = Path.Combine(presetsDir, "deep_nebula.html");
            if (needsWrite || !File.Exists(nebPath)) File.WriteAllText(nebPath, GetDeepNebulaShaderHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_deep_nebula",
                Title = "Глубокая Туманность (WebGL)",
                Type = "shader",
                Category = "Шейдеры",
                Author = "AuraWall",
                Description = "Объёмная космическая туманность со звёздными полями, 3D-параллаксом и басовым свечением.",
                EntryPath = nebPath,
                AccentColor = "#38bdf8",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("nebColor1", "Цвет облаков", "#0ea5e9"),
                    Color("nebColor2", "Цвет ядра", "#e0f2fe"),
                    Range("speed", "Скорость дрейфа", 0.2, 2.5, 0.1, 0.7),
                    Range("stars", "Яркость звёзд", 0.2, 2.5, 0.1, 1.2)
                },
                Params = DefaultParams("nebColor1", "#0ea5e9", "nebColor2", "#e0f2fe", "speed", 0.7, "stars", 1.2)
            });

            // 18. Cyber Horizon Grid (WebGL)
            string horPath = Path.Combine(presetsDir, "cyber_horizon.html");
            if (needsWrite || !File.Exists(horPath)) File.WriteAllText(horPath, GetCyberHorizonShaderHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_cyber_horizon",
                Title = "Кибер-Горизонт (WebGL)",
                Type = "shader",
                Category = "Интерактивные",
                Author = "AuraWall",
                Description = "Бесконечная перспективная неоновая сетка с горизонтом и аудио-импульсом.",
                EntryPath = horPath,
                AccentColor = "#38bdf8",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("gridColor", "Цвет сетки", "#38bdf8"),
                    Color("glowColor", "Свечение горизонта", "#e0f2fe"),
                    Range("speed", "Скорость полёта", 0.2, 3.0, 0.1, 1.2),
                    Range("density", "Плотность сетки", 4.0, 16.0, 1.0, 9.0)
                },
                Params = DefaultParams("gridColor", "#38bdf8", "glowColor", "#e0f2fe", "speed", 1.2, "density", 9.0)
            });

            // 19. 3D Glacial DNA Helix
            string dnaPath = Path.Combine(presetsDir, "dna_helix.html");
            if (needsWrite || !File.Exists(dnaPath)) File.WriteAllText(dnaPath, GetDnaHelixHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_dna_helix",
                Title = "Спираль ДНК (3D)",
                Type = "web",
                Category = "Интерактивные",
                Author = "AuraWall",
                Description = "Объёмная 3D-спираль ДНК из световых частиц с наклоном от курсора и басовой пульсацией.",
                EntryPath = dnaPath,
                AccentColor = "#38bdf8",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("strand1", "Цвет нити 1", "#38bdf8"),
                    Color("strand2", "Цвет нити 2", "#e0f2fe"),
                    Range("speed", "Скорость вращения", 0.2, 2.5, 0.1, 1.0),
                    Range("nodes", "Плотность узлов", 24, 64, 4, 42)
                },
                Params = DefaultParams("strand1", "#38bdf8", "strand2", "#e0f2fe", "speed", 1.0, "nodes", 42)
            });

            // 20. Quantum Wave Interference (WebGL)
            string qwPath = Path.Combine(presetsDir, "quantum_waves.html");
            if (needsWrite || !File.Exists(qwPath)) File.WriteAllText(qwPath, GetQuantumWavesShaderHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_quantum_waves",
                Title = "Квантовые Волны (WebGL)",
                Type = "shader",
                Category = "Шейдеры",
                Author = "AuraWall",
                Description = "Физическая интерференция квантовых волн с интерактивным источником под курсором мыши.",
                EntryPath = qwPath,
                AccentColor = "#38bdf8",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("waveColor", "Цвет волн", "#38bdf8"),
                    Color("peakColor", "Цвет гребней", "#e0f2fe"),
                    Range("speed", "Скорость волн", 0.2, 2.8, 0.1, 1.1),
                    Range("freq", "Частота", 14, 46, 2, 26)
                },
                Params = DefaultParams("waveColor", "#38bdf8", "peakColor", "#e0f2fe", "speed", 1.1, "freq", 26)
            });

            // 21. Cyber City Parallax (Interactive Canvas)
            string cityPath = Path.Combine(presetsDir, "cyber_city.html");
            if (needsWrite || !File.Exists(cityPath)) File.WriteAllText(cityPath, GetCyberCityHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_cyber_city",
                Title = "Ночной Кибер-Мегаполис",
                Type = "web",
                Category = "Интерактивные",
                Author = "AuraWall",
                Description = "Многослойный силуэт футуристичного города с огнями, трассерами дронов и 3D-параллаксом.",
                EntryPath = cityPath,
                AccentColor = "#38bdf8",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("neonColor", "Цвет неона", "#38bdf8"),
                    Range("speed", "Скорость трафика", 0.3, 2.5, 0.1, 1.0),
                    Range("parallax", "Глубина параллакса", 10, 60, 5, 32)
                },
                Params = DefaultParams("neonColor", "#38bdf8", "speed", 1.0, "parallax", 32)
            });

            // 22. Neural Constellation 3D (Interactive)
            string neuPath = Path.Combine(presetsDir, "neural_constellation.html");
            if (needsWrite || !File.Exists(neuPath)) File.WriteAllText(neuPath, GetNeuralConstellationHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_neural",
                Title = "Нейронная Сеть (3D)",
                Type = "web",
                Category = "Интерактивные",
                Author = "AuraWall",
                Description = "Живые нейронные связи, притягивающиеся к курсору мыши и вспыхивающие в такт музыке.",
                EntryPath = neuPath,
                AccentColor = "#38bdf8",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("nodeColor", "Цвет узлов", "#e0f2fe"),
                    Color("linkColor", "Цвет связей", "#38bdf8"),
                    Range("count", "Число нейронов", 40, 140, 10, 85),
                    Range("speed", "Скорость дрейфа", 0.2, 2.5, 0.1, 0.9)
                },
                Params = DefaultParams("nodeColor", "#e0f2fe", "linkColor", "#38bdf8", "count", 85, "speed", 0.9)
            });

            // 23. Glacial Crystal Prism (WebGL)
            string cryPath = Path.Combine(presetsDir, "glacial_crystal.html");
            if (needsWrite || !File.Exists(cryPath)) File.WriteAllText(cryPath, GetGlacialCrystalShaderHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_crystal",
                Title = "Ледяная Призма (WebGL)",
                Type = "shader",
                Category = "Шейдеры",
                Author = "AuraWall",
                Description = "Геометрические преломления ледяного кристалла с бликами от курсора и басовой глубиной.",
                EntryPath = cryPath,
                AccentColor = "#38bdf8",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("prismColor", "Цвет призмы", "#38bdf8"),
                    Color("edgeColor", "Цвет граней", "#e0f2fe"),
                    Range("speed", "Скорость вращения", 0.2, 2.5, 0.1, 0.8),
                    Range("scale", "Размер граней", 2.0, 9.0, 0.5, 4.5)
                },
                Params = DefaultParams("prismColor", "#38bdf8", "edgeColor", "#e0f2fe", "speed", 0.8, "scale", 4.5)
            });

            // 24. Snowfall Serenity (Atmospheric Canvas)
            string snowPath = Path.Combine(presetsDir, "snowfall_serenity.html");
            if (needsWrite || !File.Exists(snowPath)) File.WriteAllText(snowPath, GetSnowfallSerenityHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_snowfall",
                Title = "Ночной Снегопад (3D)",
                Type = "web",
                Category = "Интерактивные",
                Author = "AuraWall",
                Description = "Спокойный 3D-снегопад с ветром от курсора, мягким лунным светом и сиянием под музыку.",
                EntryPath = snowPath,
                AccentColor = "#e0f2fe",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("glowColor", "Лунное свечение", "#38bdf8"),
                    Range("count", "Количество снежинок", 80, 320, 20, 180),
                    Range("speed", "Скорость падения", 0.3, 2.2, 0.1, 0.9)
                },
                Params = DefaultParams("glowColor", "#38bdf8", "count", 180, "speed", 0.9)
            });

            // 25. Orbital Gyro Rings 3D (Interactive Canvas)
            string orbPath = Path.Combine(presetsDir, "orbital_rings.html");
            if (needsWrite || !File.Exists(orbPath)) File.WriteAllText(orbPath, GetOrbitalRingsHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_orbital",
                Title = "Орбитальный Гироскоп (3D)",
                Type = "audio",
                Category = "Аудио-реактивные",
                Author = "AuraWall",
                Description = "Футуристичный 3D-гироскоп из световых колец с реакцией на курсор и бас WASAPI.",
                EntryPath = orbPath,
                AccentColor = "#38bdf8",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("ringColor", "Цвет колец", "#38bdf8"),
                    Color("coreColor", "Цвет ядра", "#e0f2fe"),
                    Range("speed", "Скорость вращения", 0.2, 2.8, 0.1, 1.0),
                    Range("rings", "Количество колец", 4, 12, 1, 7)
                },
                Params = DefaultParams("ringColor", "#38bdf8", "coreColor", "#e0f2fe", "speed", 1.0, "rings", 7)
            });

            // 26. Interstellar Wormhole (WebGL)
            string wormPath = Path.Combine(presetsDir, "wormhole_tunnel.html");
            if (needsWrite || !File.Exists(wormPath)) File.WriteAllText(wormPath, GetWormholeShaderHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_wormhole",
                Title = "Кротовая Нора (WebGL)",
                Type = "shader",
                Category = "Шейдеры",
                Author = "AuraWall X",
                Description = "3D-туннель пространства-времени с управлением направлением от мыши и басовым ускорением.",
                EntryPath = wormPath,
                AccentColor = "#38bdf8",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("tunnelColor", "Цвет туннеля", "#38bdf8"),
                    Color("coreGlow", "Свечение центра", "#e0f2fe"),
                    Range("speed", "Скорость полёта", 0.2, 3.0, 0.1, 1.1),
                    Range("twist", "Закручивание", 0.0, 3.0, 0.1, 1.2)
                },
                Params = DefaultParams("tunnelColor", "#38bdf8", "coreGlow", "#e0f2fe", "speed", 1.1, "twist", 1.2)
            });

            // 27. Bioluminescent Deep Waves (WebGL)
            string bioPath = Path.Combine(presetsDir, "biolum_waves.html");
            if (needsWrite || !File.Exists(bioPath)) File.WriteAllText(bioPath, GetBiolumWavesShaderHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_biolum",
                Title = "Биолюминесценция (WebGL)",
                Type = "shader",
                Category = "Шейдеры",
                Author = "AuraWall X",
                Description = "Светящийся ночной планктон в мягких волнах океана с интерактивным сиянием под курсором.",
                EntryPath = bioPath,
                AccentColor = "#38bdf8",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("glowColor", "Цвет свечения", "#38bdf8"),
                    Color("foamColor", "Цвет гребней", "#e0f2fe"),
                    Range("speed", "Скорость течения", 0.2, 2.5, 0.1, 0.85)
                },
                Params = DefaultParams("glowColor", "#38bdf8", "foamColor", "#e0f2fe", "speed", 0.85)
            });

            // 28. AuraWall X Signature Core (WebGL + WASAPI)
            string axPath = Path.Combine(presetsDir, "aurawall_x_core.html");
            if (needsWrite || !File.Exists(axPath)) File.WriteAllText(axPath, GetAuraXSignatureShaderHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "preset_aura_x",
                Title = "AuraWall X Signature (WebGL)",
                Type = "audio",
                Category = "Аудио-реактивные",
                Author = "AuraWall X",
                Description = "Фирменный юбилейный 3D-шейдер AuraWall X с энергетическим полем и аудио-пульсацией.",
                EntryPath = axPath,
                AccentColor = "#38bdf8",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("primaryColor", "Цвет поля", "#38bdf8"),
                    Color("highlightColor", "Цвет ядра", "#e0f2fe"),
                    Range("speed", "Скорость поля", 0.2, 2.5, 0.1, 1.0),
                    Range("audioBoost", "Реакция на бас", 0.0, 2.5, 0.1, 1.4)
                },
                Params = DefaultParams("primaryColor", "#38bdf8", "highlightColor", "#e0f2fe", "speed", 1.0, "audioBoost", 1.4)
            });

            // 13. Familiar 2.0: 3D Dot-Matrix Torus (AuraWall Midnight Violet + Electric Cyan aesthetic)
            string fTorusPath = Path.Combine(presetsDir, "familiar_torus.html");
            if (needsWrite || !File.Exists(fTorusPath)) File.WriteAllText(fTorusPath, GetFamiliarTorusHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "familiar_torus",
                Title = "Dot-Matrix Torus 3D (AuraWall)",
                Type = "audio",
                Category = "Аудио-реактивные",
                Author = "AuraWall · Familiar",
                Description = "3D матричный тор из светящихся LED-точек с фиолетово-циановым контуром и пульсирующим ядром в стиле AuraWall.",
                EntryPath = fTorusPath,
                AccentColor = "#8b5cf6",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("accentColor", "Цвет контура", "#8b5cf6"),
                    Range("speed", "Скорость", 0.2, 2.5, 0.1, 1.0),
                    Range("audioBoost", "Реакция на бас", 0.0, 2.5, 0.1, 1.3)
                },
                Params = DefaultParams("accentColor", "#8b5cf6", "speed", 1.0, "audioBoost", 1.3)
            });

            // 14. Familiar 2.0: 3D Ringed Saturn Planet
            string fSaturnPath = Path.Combine(presetsDir, "familiar_saturn.html");
            if (needsWrite || !File.Exists(fSaturnPath)) File.WriteAllText(fSaturnPath, GetFamiliarSaturnHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "familiar_saturn",
                Title = "Ringed Saturn 3D (AuraWall)",
                Type = "audio",
                Category = "Аудио-реактивные",
                Author = "AuraWall · Familiar",
                Description = "3D планета с кольцами в глубоком фиолетово-космическом пространстве и циановым сиянием орбиты.",
                EntryPath = fSaturnPath,
                AccentColor = "#38bdf8",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Range("speed", "Скорость", 0.2, 2.5, 0.1, 1.0),
                    Range("audioBoost", "Реакция на бас", 0.0, 2.5, 0.1, 1.2)
                },
                Params = DefaultParams("speed", 1.0, "audioBoost", 1.2)
            });

            // 15. Familiar 2.0: Hyperdrive Starfield
            string fWarpPath = Path.Combine(presetsDir, "familiar_warp.html");
            if (needsWrite || !File.Exists(fWarpPath)) File.WriteAllText(fWarpPath, GetFamiliarWarpHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "familiar_warp",
                Title = "Hyperdrive Starfield (AuraWall)",
                Type = "audio",
                Category = "Аудио-реактивные",
                Author = "AuraWall · Familiar",
                Description = "Сверхсветовой полёт сквозь фиолетово-циановые звёзды с центральным ядром и аудио-ускорением.",
                EntryPath = fWarpPath,
                AccentColor = "#a78bfa",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Range("speed", "Скорость", 0.2, 3.0, 0.1, 1.0),
                    Range("audioBoost", "Реакция на бас", 0.0, 2.5, 0.1, 1.4)
                },
                Params = DefaultParams("speed", 1.0, "audioBoost", 1.4)
            });

            // 16. Familiar 2.0: Neon Energy Ribbons (AuraWall Midnight Violet + Electric Cyan + Neon Magenta)
            string fRibbonsPath = Path.Combine(presetsDir, "familiar_ribbons.html");
            if (needsWrite || !File.Exists(fRibbonsPath)) File.WriteAllText(fRibbonsPath, GetFamiliarRibbonsHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "familiar_ribbons",
                Title = "Neon Energy Ribbons (AuraWall)",
                Type = "audio",
                Category = "Аудио-реактивные",
                Author = "AuraWall · Familiar",
                Description = "Светящиеся 3D энергетические ленты Лиссажу с неоновым свечением, параллаксом курсора и откликом на бас.",
                EntryPath = fRibbonsPath,
                AccentColor = "#c084fc",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("accentColor", "Цвет энергии", "#c084fc"),
                    Range("speed", "Скорость", 0.2, 2.5, 0.1, 1.0),
                    Range("audioBoost", "Реакция на бас", 0.0, 2.5, 0.1, 1.4)
                },
                Params = DefaultParams("accentColor", "#c084fc", "speed", 1.0, "audioBoost", 1.4)
            });

            // 17. Familiar 2.0: Dot-Matrix Audio Ring (AuraWall Midnight Violet + Electric Cyan)
            string fDotRingPath = Path.Combine(presetsDir, "familiar_dotring.html");
            if (needsWrite || !File.Exists(fDotRingPath)) File.WriteAllText(fDotRingPath, GetFamiliarDotRingHtml(), Encoding.UTF8);
            items.Add(new WallpaperItem
            {
                Id = "familiar_dotring",
                Title = "Dot-Matrix Audio Ring (AuraWall)",
                Type = "audio",
                Category = "Аудио-реактивные",
                Author = "AuraWall · Familiar",
                Description = "64-лучевое LED матричное аудио-кольцо с топографическими контурами и нижней волной спектра в палитре AuraWall.",
                EntryPath = fDotRingPath,
                AccentColor = "#8b5cf6",
                IsBuiltIn = true,
                IsAudioReactive = true,
                ParamSchema = new List<ParamDef>
                {
                    Color("accentColor", "Цвет спектра", "#8b5cf6"),
                    Range("speed", "Скорость", 0.2, 2.5, 0.1, 1.0),
                    Range("audioBoost", "Реакция на бас", 0.0, 2.5, 0.1, 1.4)
                },
                Params = DefaultParams("accentColor", "#8b5cf6", "speed", 1.0, "audioBoost", 1.4)
            });

            if (needsWrite)
            {
                try { File.WriteAllText(verFile, expectedVer); } catch { }
            }
            return items;
        }

        private static ParamDef Range(string key, string label, double min, double max, double step, double def)
        {
            return new ParamDef { Key = key, Label = label, Type = "range", Min = min, Max = max, Step = step, DefaultValue = def };
        }

        private static ParamDef Color(string key, string label, string def)
        {
            return new ParamDef { Key = key, Label = label, Type = "color", DefaultValue = def };
        }

        private static ParamDef Toggle(string key, string label, bool def)
        {
            return new ParamDef { Key = key, Label = label, Type = "toggle", DefaultValue = def };
        }

        private static ParamDef Select(string key, string label, string def, List<string> opts)
        {
            return new ParamDef { Key = key, Label = label, Type = "select", DefaultValue = def, Options = opts };
        }

        private static Dictionary<string, object> DefaultParams(params object[] kv)
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            for (int i = 0; i + 1 < kv.Length; i += 2)
            {
                d[kv[i].ToString()] = kv[i + 1];
            }
            return d;
        }

        public static string GenerateMediaWrapperHtml(string mediaUrl, bool isVideo)
        {
            string safeUrl = (mediaUrl ?? "").Replace("'", "%27");
            string tag = isVideo
                ? "<video id='media' src='" + safeUrl + "' autoplay muted loop playsinline oncanplay='this.play().catch(function(){})' onerror=\"window.__auraFallback('Ошибка видеофайла')\"></video><video id='mediaBlur' src='" + safeUrl + "' autoplay muted loop playsinline style='display:none;'></video>"
                : "<img id='media' src='" + safeUrl + "' onerror=\"window.__auraFallback('Ошибка изображения')\" /><img id='mediaBlur' src='" + safeUrl + "' style='display:none;' />";

            return @"<!DOCTYPE html>
<html>
<head>
<meta charset='utf-8'>
<style>
  html, body { margin:0; padding:0; width:100%; height:100%; overflow:hidden; background:#000; }
  #wrap { width:100%; height:100%; display:flex; align-items:center; justify-content:center; position:relative; }
  #media, #mediaBlur { width:100%; height:100%; object-fit:cover; display:block; }
  #mediaBlur { position:absolute; inset:0; pointer-events:none; transition:filter 220ms ease; }
  #upCanvas { position:absolute; inset:0; width:100%; height:100%; display:none; pointer-events:none; }
  #fx { position:fixed; inset:0; width:100%; height:100%; pointer-events:none; z-index:5; display:none; }
  #vignette { position:fixed; inset:0; pointer-events:none; z-index:6; transition: opacity 0.25s; opacity:0; }
  #scanlines {
    position:fixed; inset:0; pointer-events:none; z-index:7; display:none;
    background: repeating-linear-gradient(to bottom, rgba(0,0,0,0.22) 0px, rgba(0,0,0,0.22) 1px, transparent 1px, transparent 3px);
  }
  #clockOverlay {
    position:fixed; bottom:48px; left:64px; z-index:20; color:rgba(255,255,255,0.94);
    font-family:'Segoe UI',sans-serif; text-shadow:0 4px 24px rgba(0,0,0,0.75);
    pointer-events:none; display:none;
  }
  #clockOverlay .time { font-size:72px; font-weight:200; letter-spacing:2px; line-height:1; }
  #clockOverlay .date { font-size:18px; opacity:0.8; margin-top:6px; text-transform:capitalize; }
</style>
" + CommonBridgeScript + @"
</head>
<body>
<div id='wrap'>" + tag + @"<canvas id='upCanvas'></canvas></div>
<svg width='0' height='0' style='position:absolute;width:0;height:0;pointer-events:none;' aria-hidden='true'>
  <defs>
    <filter id='__awSvgUp' color-interpolation-filters='sRGB'>
      <feConvolveMatrix id='__awUpConv' order='3' kernelMatrix='0 -0.4 0 -0.4 2.6 -0.4 0 -0.4 0' preserveAlpha='true' edgeMode='duplicate'/>
      <feComponentTransfer id='__awUpTone'>
        <feFuncR id='__awUpR' type='linear' slope='1.04' intercept='-0.02'/>
        <feFuncG id='__awUpG' type='linear' slope='1.04' intercept='-0.02'/>
        <feFuncB id='__awUpB' type='linear' slope='1.04' intercept='-0.02'/>
      </feComponentTransfer>
    </filter>
  </defs>
</svg>
<canvas id='fx'></canvas>
<div id='vignette'></div>
<div id='scanlines'></div>
<div id='clockOverlay'><div class='time' id='ct'></div><div class='date' id='cd'></div></div>
<script>
var media = document.getElementById('media');
var mediaBlur = document.getElementById('mediaBlur');
var upCanvas = document.getElementById('upCanvas');
var wrap = document.getElementById('wrap');
var fxCanvas = document.getElementById('fx');
var fxCtx = fxCanvas.getContext('2d');
var vigEl = document.getElementById('vignette');
var scanEl = document.getElementById('scanlines');
var clockEl = document.getElementById('clockOverlay');

// Real-Time GPU Upscaler (Multi-Scale WebGL CAS + Zero-Taint GPU SVG Convolve Fallback)
var upGl = null, upProg = null, upTex = null, upLoc = {}, upActive = false, upRaf = 0, upMode = 0, upStr = 0.65, upFitMode = 0, upUseSvgFallback = false;
function updateSvgUpscaleKernel(mode, str) {
  var conv = document.getElementById('__awUpConv');
  var rEl = document.getElementById('__awUpR');
  var gEl = document.getElementById('__awUpG');
  var bEl = document.getElementById('__awUpB');
  if (!conv) return;
  if (mode === 2) {
    // Ultra (Anime / Details): 8-neighbor crisp detail kernel + micro-contrast pop
    var k1 = +(0.52 * str).toFixed(3);
    var k2 = +(0.18 * str).toFixed(3);
    var c = +(1 + 4 * k1 + 4 * k2).toFixed(3);
    conv.setAttribute('kernelMatrix', (-k2) + ' ' + (-k1) + ' ' + (-k2) + ' ' + (-k1) + ' ' + c + ' ' + (-k1) + ' ' + (-k2) + ' ' + (-k1) + ' ' + (-k2));
    var sl = +(1 + 0.08 * str).toFixed(3);
    var ic = +(-0.04 * str).toFixed(3);
    if (rEl) { rEl.setAttribute('slope', sl); rEl.setAttribute('intercept', ic); }
    if (gEl) { gEl.setAttribute('slope', sl); gEl.setAttribute('intercept', ic); }
    if (bEl) { bEl.setAttribute('slope', sl); bEl.setAttribute('intercept', ic); }
  } else {
    // Crisp (AMD CAS style): clean 4-neighbor detail kernel with gentle micro-contrast
    var k = +(0.46 * str).toFixed(3);
    var c0 = +(1 + 4 * k).toFixed(3);
    conv.setAttribute('kernelMatrix', '0 ' + (-k) + ' 0 ' + (-k) + ' ' + c0 + ' ' + (-k) + ' 0 ' + (-k) + ' 0');
    var sl0 = +(1 + 0.03 * str).toFixed(3);
    var ic0 = +(-0.015 * str).toFixed(3);
    if (rEl) { rEl.setAttribute('slope', sl0); rEl.setAttribute('intercept', ic0); }
    if (gEl) { gEl.setAttribute('slope', sl0); gEl.setAttribute('intercept', ic0); }
    if (bEl) { bEl.setAttribute('slope', sl0); bEl.setAttribute('intercept', ic0); }
  }
}

function initUpscalerGl() {
  if (upUseSvgFallback) return false;
  if (upGl) return true;
  try {
    upGl = upCanvas.getContext('webgl', { alpha: false, antialias: false, depth: false, stencil: false, powerPreference: 'high-performance' });
    if (!upGl) { upUseSvgFallback = true; return false; }
    var vsSrc = 'attribute vec2 a;varying vec2 v;void main(){v=a*0.5+0.5;v.y=1.0-v.y;gl_Position=vec4(a,0.0,1.0);}';
    var fsSrc =
      'precision highp float;' +
      'uniform sampler2D uTex;' +
      'uniform vec2 uTexSize;' +
      'uniform vec2 uOutSize;' +
      'uniform float uStrength;' +
      'uniform int uMode;' +
      'uniform int uFit;' +
      'varying vec2 v;' +
      'float luma(vec3 c){return dot(c,vec3(0.299,0.587,0.114));}' +
      'void main(){' +
      '  vec2 uv=v;' +
      '  if(uFit!=2 && uTexSize.x>1.0 && uTexSize.y>1.0 && uOutSize.x>1.0 && uOutSize.y>1.0){' +
      '    float ta=uTexSize.x/uTexSize.y, oa=uOutSize.x/uOutSize.y;' +
      '    if(uFit==0){' +
      '      if(oa>ta){float s=ta/oa; uv.y=(uv.y-0.5)*s+0.5;} else {float s=oa/ta; uv.x=(uv.x-0.5)*s+0.5;}' +
      '    } else {' +
      '      if(oa>ta){float s=oa/ta; uv.x=(uv.x-0.5)*s+0.5;} else {float s=ta/oa; uv.y=(uv.y-0.5)*s+0.5;}' +
      '      if(uv.x<0.0||uv.x>1.0||uv.y<0.0||uv.y>1.0){gl_FragColor=vec4(0.0,0.0,0.0,1.0);return;}' +
      '    }' +
      '  }' +
      '  vec2 px=1.0/max(uTexSize,vec2(1.0));' +
      '  vec3 c=texture2D(uTex,uv).rgb;' +
      '  vec3 n=texture2D(uTex,uv+vec2(0.0,-px.y)).rgb;' +
      '  vec3 s=texture2D(uTex,uv+vec2(0.0, px.y)).rgb;' +
      '  vec3 e=texture2D(uTex,uv+vec2( px.x,0.0)).rgb;' +
      '  vec3 w=texture2D(uTex,uv+vec2(-px.x,0.0)).rgb;' +
      '  vec3 blur1=(n+s+e+w)*0.25;' +
      '  vec3 fine=c-blur1;' +
      '  if(uMode==2){' +
      '    vec3 nw=texture2D(uTex,uv+vec2(-px.x,-px.y)).rgb;' +
      '    vec3 ne=texture2D(uTex,uv+vec2( px.x,-px.y)).rgb;' +
      '    vec3 sw=texture2D(uTex,uv+vec2(-px.x, px.y)).rgb;' +
      '    vec3 se=texture2D(uTex,uv+vec2( px.x, px.y)).rgb;' +
      '    vec3 n2=texture2D(uTex,uv+vec2(0.0,-px.y*2.2)).rgb;' +
      '    vec3 s2=texture2D(uTex,uv+vec2(0.0, px.y*2.2)).rgb;' +
      '    vec3 e2=texture2D(uTex,uv+vec2( px.x*2.2,0.0)).rgb;' +
      '    vec3 w2=texture2D(uTex,uv+vec2(-px.x*2.2,0.0)).rgb;' +
      '    vec3 blur2=(n2+s2+e2+w2+nw+ne+sw+se)*0.125;' +
      '    vec3 med=c-blur2;' +
      '    float gx=luma(ne+2.0*e+se-nw-2.0*w-sw);' +
      '    float gy=luma(sw+2.0*s+se-nw-2.0*n-ne);' +
      '    float edge=clamp(sqrt(gx*gx+gy*gy),0.0,1.0);' +
      '    vec3 outCol=c+fine*(1.45*uStrength)+med*(0.45*uStrength);' +
      '    float darkLine=smoothstep(0.10,0.42,edge)*(1.0-smoothstep(0.32,0.72,luma(c)));' +
      '    outCol*=1.0-darkLine*(0.24*uStrength);' +
      '    outCol=(outCol-0.5)*(1.0+0.08*uStrength)+0.5;' +
      '    gl_FragColor=vec4(clamp(outCol,0.0,1.0),1.0);' +
      '  } else {' +
      '    vec3 mn=min(c,min(min(n,s),min(e,w)));' +
      '    vec3 mx=max(c,max(max(n,s),max(e,w)));' +
      '    vec3 outCol=c+fine*(1.15*uStrength);' +
      '    vec3 pad=(mx-mn)*0.22+0.03;' +
      '    outCol=clamp(outCol,mn-pad,mx+pad);' +
      '    gl_FragColor=vec4(clamp(outCol,0.0,1.0),1.0);' +
      '  }' +
      '}';
    function sh(type, src){ var o=upGl.createShader(type); upGl.shaderSource(o,src); upGl.compileShader(o); return o; }
    upProg = upGl.createProgram();
    upGl.attachShader(upProg, sh(upGl.VERTEX_SHADER, vsSrc));
    upGl.attachShader(upProg, sh(upGl.FRAGMENT_SHADER, fsSrc));
    upGl.linkProgram(upProg);
    if (!upGl.getProgramParameter(upProg, upGl.LINK_STATUS)) { upGl = null; upUseSvgFallback = true; return false; }
    upGl.useProgram(upProg);
    var buf = upGl.createBuffer();
    upGl.bindBuffer(upGl.ARRAY_BUFFER, buf);
    upGl.bufferData(upGl.ARRAY_BUFFER, new Float32Array([-1,-1,1,-1,-1,1,1,1]), upGl.STATIC_DRAW);
    var aLoc = upGl.getAttribLocation(upProg, 'a');
    upGl.enableVertexAttribArray(aLoc);
    upGl.vertexAttribPointer(aLoc, 2, upGl.FLOAT, false, 0, 0);
    upTex = upGl.createTexture();
    upGl.bindTexture(upGl.TEXTURE_2D, upTex);
    upGl.texParameteri(upGl.TEXTURE_2D, upGl.TEXTURE_WRAP_S, upGl.CLAMP_TO_EDGE);
    upGl.texParameteri(upGl.TEXTURE_2D, upGl.TEXTURE_WRAP_T, upGl.CLAMP_TO_EDGE);
    upGl.texParameteri(upGl.TEXTURE_2D, upGl.TEXTURE_MIN_FILTER, upGl.LINEAR);
    upGl.texParameteri(upGl.TEXTURE_2D, upGl.TEXTURE_MAG_FILTER, upGl.LINEAR);
    upLoc = {
      texSize: upGl.getUniformLocation(upProg, 'uTexSize'),
      outSize: upGl.getUniformLocation(upProg, 'uOutSize'),
      str: upGl.getUniformLocation(upProg, 'uStrength'),
      mode: upGl.getUniformLocation(upProg, 'uMode'),
      fit: upGl.getUniformLocation(upProg, 'uFit')
    };
    return true;
  } catch(e) { upGl = null; upUseSvgFallback = true; return false; }
}

function resizeUpscaler() {
  if (!upCanvas || !upActive) return;
  var dpr = Math.min(window.devicePixelRatio || 1, 1.5);
  var w = Math.max(1, Math.round(window.innerWidth * dpr));
  var h = Math.max(1, Math.round(window.innerHeight * dpr));
  if (upCanvas.width !== w || upCanvas.height !== h) {
    upCanvas.width = w; upCanvas.height = h;
  }
}

function renderUpscaleFrame() {
  if (!upActive || !upGl) return;
  var isVid = (media.tagName === 'VIDEO');
  var tw = isVid ? (media.videoWidth || 0) : (media.naturalWidth || 0);
  var th = isVid ? (media.videoHeight || 0) : (media.naturalHeight || 0);
  if (tw < 2 || th < 2) return;
  if (isVid && media.readyState < 2) return;
  resizeUpscaler();
  try {
    upGl.viewport(0, 0, upCanvas.width, upCanvas.height);
    upGl.bindTexture(upGl.TEXTURE_2D, upTex);
    upGl.texImage2D(upGl.TEXTURE_2D, 0, upGl.RGBA, upGl.RGBA, upGl.UNSIGNED_BYTE, media);
    upGl.uniform2f(upLoc.texSize, tw, th);
    upGl.uniform2f(upLoc.outSize, upCanvas.width, upCanvas.height);
    upGl.uniform1f(upLoc.str, upStr);
    upGl.uniform1i(upLoc.mode, upMode);
    upGl.uniform1i(upLoc.fit, upFitMode);
    upGl.drawArrays(upGl.TRIANGLE_STRIP, 0, 4);
  } catch(e) {
    // Seamless zero-taint GPU SVG convolve fallback (works on all file:/// videos without CORS restrictions!)
    upUseSvgFallback = true;
    upActive = false;
    if (upRaf) { cancelAnimationFrame(upRaf); upRaf = 0; }
    upCanvas.style.display = 'none';
    media.style.visibility = 'visible';
    applyAll();
  }
}

function upscaleLoop(now) {
  if (!upActive) { upRaf = 0; return; }
  upRaf = requestAnimationFrame(upscaleLoop);
  if (!window.__auraShouldRender(now)) return;
  renderUpscaleFrame();
}

window.addEventListener('resize', function(){ if (upActive) { resizeUpscaler(); renderUpscaleFrame(); } });
if (media.tagName === 'IMG') { media.addEventListener('load', function(){ if (upActive) renderUpscaleFrame(); }); }
else { media.addEventListener('loadeddata', function(){ if (upActive) renderUpscaleFrame(); }); }

var fxLoopActive = false;
var particles = [];
var lastEffect = 'Нет';
var curMouse = { x: 0.5, y: 0.5 };
var curBass = 0;

function resizeFx() {
  fxCanvas.width = window.innerWidth;
  fxCanvas.height = window.innerHeight;
}
window.addEventListener('resize', resizeFx);
resizeFx();

function initParticles(type) {
  particles = [];
  if (!type || type === 'Нет') return;
  var count = type === 'Дождь' ? 110 : (type === 'Снег' ? 85 : 55);
  for (var i = 0; i < count; i++) {
    particles.push({
      x: Math.random() * fxCanvas.width,
      y: Math.random() * fxCanvas.height,
      r: type === 'Светлячки' ? (2 + Math.random() * 4.5) : (1.2 + Math.random() * 3.2),
      vx: (Math.random() - 0.5) * 0.8,
      vy: type === 'Искры' ? -(0.8 + Math.random() * 2.2) : (type === 'Дождь' ? (10 + Math.random() * 8) : (0.6 + Math.random() * 1.6)),
      a: 0.35 + Math.random() * 0.65,
      ph: Math.random() * 6.28
    });
  }
}

var trRaf = 0;
var smoothMx = 0.5, smoothMy = 0.5;
function scheduleTransform() {
  if (trRaf) return;
  trRaf = requestAnimationFrame(tickTransform);
}

function tickTransform() {
  trRaf = 0;
  var p = window.__aura.params || {};
  var hasParallax = !!p.parallax;
  if (hasParallax) {
    smoothMx += (curMouse.x - smoothMx) * 0.16;
    smoothMy += (curMouse.y - smoothMy) * 0.16;
  } else {
    smoothMx = 0.5; smoothMy = 0.5;
  }
  updateTransform();
  if (hasParallax && (Math.abs(curMouse.x - smoothMx) > 0.0008 || Math.abs(curMouse.y - smoothMy) > 0.0008)) {
    trRaf = requestAnimationFrame(tickTransform);
  }
}

function updateTransform() {
  var p = window.__aura.params || {};
  var baseZoom = (p.zoom !== undefined ? p.zoom : 100) / 100;
  var hasParallax = !!p.parallax;
  var hasPulse = !!(p.audioPulse && curBass > 0.01);
  var hasGlitch = !!(p.audioGlitch && curBass > 0.42);
  if (!hasParallax && Math.abs(baseZoom - 1.0) < 0.001 && !p.flipX && !hasPulse && !hasGlitch) {
    if (wrap.style.transform !== 'none') wrap.style.transform = 'none';
    return;
  }
  var scale = baseZoom;
  var tx = 0, ty = 0, rx = 0, ry = 0;
  if (hasParallax) {
    var str = p.parallaxStrength !== undefined ? p.parallaxStrength : 22;
    scale = baseZoom * (1.06 + (str / 340));
    tx = (smoothMx - 0.5) * -(str * 1.4);
    ty = (smoothMy - 0.5) * -(str * 1.4);
    ry = (smoothMx - 0.5) * (str * 0.24);
    rx = (smoothMy - 0.5) * -(str * 0.24);
  }
  if (hasPulse) {
    scale += curBass * 0.055;
  }
  var sx = p.flipX ? -scale : scale;
  var glitchX = hasGlitch ? ((Math.random() - 0.5) * curBass * 18) : 0;
  if (hasParallax) {
    wrap.style.transform = 'perspective(1100px) translate3d(' + (tx + glitchX).toFixed(1) + 'px,' + ty.toFixed(1) + 'px,0) rotateX(' + rx.toFixed(2) + 'deg) rotateY(' + ry.toFixed(2) + 'deg) scale(' + sx.toFixed(4) + ',' + scale.toFixed(4) + ')';
  } else {
    wrap.style.transform = 'translate3d(' + glitchX.toFixed(1) + 'px,0,0) scale(' + sx.toFixed(4) + ',' + scale.toFixed(4) + ')';
  }
  if (p.audioGlitch && curBass > 0.45) {
    media.style.filter = 'brightness(' + (p.brightness || 100) + '%) contrast(' + ((p.contrast || 100) + 25) + '%) saturate(' + ((p.saturation || 100) + 35) + '%) hue-rotate(' + (((p.hue || 0) + Math.round(curBass * 28)) % 360) + 'deg) blur(' + (p.blur || 0) + 'px)';
  }
}

var lastCt = '', lastCd = '', lastCdDay = -1;
function pad2(n){ return n < 10 ? '0' + n : '' + n; }
function updateClock() {
  if (window.__aura.paused || clockEl.style.display === 'none') return;
  var now = new Date();
  var tStr = pad2(now.getHours()) + ':' + pad2(now.getMinutes());
  if (tStr !== lastCt) { lastCt = tStr; document.getElementById('ct').textContent = tStr; }
  var dKey = now.getDate();
  if (dKey !== lastCdDay || !lastCd) {
    lastCdDay = dKey;
    var dStr;
    try {
      dStr = now.toLocaleDateString('ru-RU', {weekday:'long', day:'numeric', month:'long'});
    } catch(e) {
      dStr = pad2(now.getDate()) + '.' + pad2(now.getMonth()+1) + '.' + now.getFullYear();
    }
    if (dStr !== lastCd) { lastCd = dStr; document.getElementById('cd').textContent = dStr; }
  }
}

// Pre-allocated particle alpha color palettes (zero per-frame rgba string allocations)
var FX_SNOW_PAL = [], FX_RAIN_PAL = [], FX_SPARK_PAL = [], FX_FIRE_PAL = [], FX_SAK_PAL = [];
for (var pi = 0; pi < 16; pi++) {
  var pa = ((pi + 1) / 16).toFixed(2);
  FX_SNOW_PAL.push('rgba(255,255,255,' + pa + ')');
  FX_RAIN_PAL.push('rgba(0,240,255,' + ((pi + 1) / 16 * 0.55).toFixed(2) + ')');
  FX_SPARK_PAL.push('rgba(255,' + Math.floor(110 + (pi / 15) * 110) + ',40,' + pa + ')');
  FX_FIRE_PAL.push('rgba(130,245,255,' + ((pi + 1) / 16 * 0.75).toFixed(2) + ')');
  FX_SAK_PAL.push('rgba(255,175,205,' + pa + ')');
}

function fxLoop(now) {
  if (!fxLoopActive) return;
  window.__aura.rafId = requestAnimationFrame(fxLoop);
  if (!window.__auraShouldRender(now)) return;

  var p = window.__aura.params || {};
  var w = fxCanvas.width, h = fxCanvas.height;
  fxCtx.clearRect(0, 0, w, h);

  var eff = p.particleEffect || 'Нет';
  var wind = (curMouse.x - 0.5) * 2.2;
  if (eff !== 'Нет') {
    for (var i = 0; i < particles.length; i++) {
      var pt = particles[i];
      pt.ph += 0.03;
      var aIdx = Math.max(0, Math.min(15, (pt.a * 15) | 0));
      if (eff === 'Снег') {
        pt.x += pt.vx + Math.sin(pt.ph) * 0.6 + wind * 0.5;
        pt.y += pt.vy;
        if (pt.y > h) { pt.y = -6; pt.x = Math.random() * w; }
        fxCtx.fillStyle = FX_SNOW_PAL[aIdx];
        fxCtx.beginPath(); fxCtx.arc(pt.x, pt.y, pt.r, 0, 6.283); fxCtx.fill();
      } else if (eff === 'Дождь') {
        pt.x += -2.5 + wind * 1.2;
        pt.y += pt.vy;
        if (pt.y > h) { pt.y = -20; pt.x = Math.random() * (w + 100); }
        fxCtx.strokeStyle = FX_RAIN_PAL[aIdx];
        fxCtx.lineWidth = 1.2;
        fxCtx.beginPath(); fxCtx.moveTo(pt.x, pt.y); fxCtx.lineTo(pt.x - 4, pt.y + 18); fxCtx.stroke();
      } else if (eff === 'Искры') {
        pt.x += Math.sin(pt.ph) * 1.1 + wind * 0.4;
        pt.y += pt.vy * (1 + curBass);
        if (pt.y < -10) { pt.y = h + 10; pt.x = Math.random() * w; }
        fxCtx.fillStyle = FX_SPARK_PAL[aIdx];
        fxCtx.beginPath(); fxCtx.arc(pt.x, pt.y, pt.r, 0, 6.283); fxCtx.fill();
      } else if (eff === 'Светлячки') {
        pt.x += Math.cos(pt.ph * 0.7) * 0.8 + wind * 0.25;
        pt.y += Math.sin(pt.ph * 0.9) * 0.6;
        if (pt.x < 0) pt.x = w; if (pt.x > w) pt.x = 0;
        if (pt.y < 0) pt.y = h; if (pt.y > h) pt.y = 0;
        var glowA = 0.25 + 0.75 * Math.abs(Math.sin(pt.ph));
        fxCtx.fillStyle = FX_FIRE_PAL[Math.max(0, Math.min(15, (glowA * 15) | 0))];
        fxCtx.beginPath(); fxCtx.arc(pt.x, pt.y, pt.r + curBass * 3, 0, 6.283); fxCtx.fill();
      } else if (eff === 'Сакура') {
        pt.x += 0.9 + Math.sin(pt.ph) * 0.9 + wind * 0.6;
        pt.y += pt.vy * 0.9;
        if (pt.y > h || pt.x > w + 20) { pt.y = -10; pt.x = Math.random() * w; }
        fxCtx.save();
        fxCtx.translate(pt.x, pt.y);
        fxCtx.rotate(pt.ph);
        fxCtx.fillStyle = FX_SAK_PAL[aIdx];
        fxCtx.beginPath(); fxCtx.ellipse(0, 0, pt.r * 1.8, pt.r * 0.9, 0, 0, 6.283); fxCtx.fill();
        fxCtx.restore();
      }
      if (pt.x < -30) pt.x = w + 20;
      if (pt.x > w + 30) pt.x = -20;
    }
  }

  if (p.audioBars) {
    var bands = (window.__aura.audio && window.__aura.audio.bands) || [];
    var bars = 48;
    var bw = w / bars;
    for (var b = 0; b < bars; b++) {
      var v = bands[b % 32] || 0;
      var bh = Math.max(3, v * h * 0.22);
      fxCtx.fillStyle = b % 2 === 0 ? 'rgba(0,240,255,0.72)' : 'rgba(139,92,246,0.72)';
      fxCtx.fillRect(b * bw + 3, h - bh, Math.max(2, bw - 6), bh);
    }
  }
}

function applyAll() {
  var p = window.__aura.params || {};
  media.style.objectFit = p.fit || 'cover';
  if (mediaBlur) mediaBlur.style.objectFit = p.fit || 'cover';
  var br = p.brightness !== undefined ? p.brightness : 100;
  var ct = p.contrast !== undefined ? p.contrast : 100;
  var sat = p.saturation !== undefined ? p.saturation : 100;
  var blur = p.blur !== undefined ? p.blur : 0;
  var hue = p.hue !== undefined ? p.hue : 0;
  var filtCss = (br === 100 && ct === 100 && sat === 100 && hue === 0 && blur === 0)
    ? 'none'
    : ('brightness(' + br + '%) contrast(' + ct + '%) saturate(' + sat + '%) hue-rotate(' + hue + 'deg)' + (blur > 0 ? (' blur(' + blur + 'px)') : ''));
  media.style.filter = filtCss;
  if (upCanvas) upCanvas.style.filter = filtCss;

  var upOpt = p.upscale || 'Выкл';
  upMode = (upOpt === 'Ультра (Аниме / Детали)') ? 2 : ((upOpt !== 'Выкл') ? 1 : 0);
  upStr = Math.max(0.15, Math.min(1.0, (p.upscaleStrength !== undefined ? p.upscaleStrength : 65) / 100));
  var fitStr = p.fit || 'cover';
  upFitMode = fitStr === 'contain' ? 1 : (fitStr === 'fill' ? 2 : 0);
  if (upMode > 0 && initUpscalerGl()) {
    upActive = true;
    upCanvas.style.display = 'block';
    media.style.visibility = 'hidden';
    media.style.filter = filtCss;
    upCanvas.style.filter = filtCss;
    resizeUpscaler();
    renderUpscaleFrame();
    if (media.tagName === 'VIDEO' && !upRaf) {
      upRaf = requestAnimationFrame(upscaleLoop);
    }
  } else if (upMode > 0) {
    // Zero-taint GPU SVG Convolution Upscaler fallback (works on every file:/// video & image!)
    upActive = false;
    if (upRaf) { cancelAnimationFrame(upRaf); upRaf = 0; }
    if (upCanvas) upCanvas.style.display = 'none';
    media.style.visibility = 'visible';
    updateSvgUpscaleKernel(upMode, upStr);
    media.style.filter = (filtCss === 'none' ? '' : (filtCss + ' ')) + 'url(#__awSvgUp)';
  } else {
    upActive = false;
    if (upRaf) { cancelAnimationFrame(upRaf); upRaf = 0; }
    if (upCanvas) upCanvas.style.display = 'none';
    media.style.visibility = 'visible';
    media.style.filter = filtCss;
  }

  // Selective Focus & Blur (Radial Tilt-Shift, Linear Gradient, Smart Center, Custom Brush Mask + Bokeh)
  if (mediaBlur) {
    var fMode = p.focusMode || 'Нет';
    var fRad = p.focusBlurRadius !== undefined ? p.focusBlurRadius : 18;
    var fSmart = !!p.focusSmartTrigger;
    var activeBlurPx = fRad;
    if (fMode === 'Нет' || activeBlurPx <= 0) {
      mediaBlur.style.display = 'none';
    } else {
      mediaBlur.style.display = 'block';
      var isBokeh = (p.focusBlurType === 'Bokeh (Блики)');
      var blurStr = 'blur(' + activeBlurPx + 'px)' + (isBokeh ? ' brightness(112%) contrast(108%) saturate(118%)' : '');
      mediaBlur.style.filter = (filtCss === 'none' ? '' : (filtCss + ' ')) + blurStr;
      var cx = (p.focusCenterX !== undefined ? p.focusCenterX : 50) + '%';
      var cy = (p.focusCenterY !== undefined ? p.focusCenterY : 50) + '%';
      var rZone = p.focusRadius !== undefined ? p.focusRadius : 36;
      var fZone = p.focusFeather !== undefined ? p.focusFeather : 22;
      var rEnd = Math.min(100, rZone + fZone);
      var maskCss = 'none';
      if (fMode === 'Радиальный (Tilt-Shift)' || fMode === 'Умный фокус (Центр)') {
        var c1 = fMode === 'Умный фокус (Центр)' ? '50%' : cx;
        var c2 = fMode === 'Умный фокус (Центр)' ? '44%' : cy;
        var s1 = fMode === 'Умный фокус (Центр)' ? Math.max(14, rZone * 0.72) : rZone;
        var s2 = fMode === 'Умный фокус (Центр)' ? Math.min(95, s1 + fZone * 1.15) : rEnd;
        maskCss = 'radial-gradient(ellipse at ' + c1 + ' ' + c2 + ', transparent ' + s1 + '%, rgba(0,0,0,0.92) ' + s2 + '%, black 100%)';
      } else if (fMode === 'Линейный градиент') {
        var topStop = Math.max(0, 50 - rZone * 0.5);
        var botStop = Math.min(100, 50 + rZone * 0.5);
        maskCss = 'linear-gradient(to bottom, black 0%, transparent ' + Math.max(5, topStop) + '%, transparent ' + Math.min(95, botStop) + '%, black 100%)';
      } else if (fMode === 'Своя кисть (Маска)' && p.focusMaskData) {
        maskCss = 'url(' + p.focusMaskData + ')';
        mediaBlur.style.webkitMaskSize = '100% 100%';
        mediaBlur.style.maskSize = '100% 100%';
      }
      mediaBlur.style.webkitMaskImage = maskCss;
      mediaBlur.style.maskImage = maskCss;
      if (mediaBlur.tagName === 'VIDEO' && Math.abs((media.currentTime || 0) - (mediaBlur.currentTime || 0)) > 0.25) {
        try { mediaBlur.currentTime = media.currentTime; } catch(e) {}
      }
    }
  }

  if (media.tagName === 'VIDEO') {
    media.playbackRate = p.speed !== undefined ? p.speed : 1.0;
    media.muted = window.__aura.muted || (p.volume !== undefined && p.volume <= 0);
    media.volume = Math.max(0, Math.min(1, (p.volume !== undefined ? p.volume : 50) / 100));
  }

  var vig = p.vignette !== undefined ? p.vignette : 0;
  vigEl.style.opacity = vig > 0 ? (vig / 100) : 0;
  vigEl.style.background = 'radial-gradient(circle at center, transparent 42%, rgba(0,0,0,0.92) 100%)';
  scanEl.style.display = p.scanlines ? 'block' : 'none';
  clockEl.style.display = p.showClock ? 'block' : 'none';
  updateClock();
  updateTransform();

  var eff = p.particleEffect || 'Нет';
  if (eff !== lastEffect) {
    lastEffect = eff;
    initParticles(eff);
  }
  var needFx = (eff !== 'Нет') || !!p.audioBars;
  fxCanvas.style.display = needFx ? 'block' : 'none';
  if (needFx && !fxLoopActive) {
    fxLoopActive = true;
    requestAnimationFrame(fxLoop);
  } else if (!needFx) {
    fxLoopActive = false;
  }
}

window.onAuraParams = applyAll;
window.onAuraState = function(s) {
  if (media.tagName === 'VIDEO') {
    if (s.paused) { media.pause(); if (mediaBlur) mediaBlur.pause(); }
    else { media.play().catch(function(){}); if (mediaBlur && mediaBlur.style.display !== 'none') mediaBlur.play().catch(function(){}); }
    media.muted = !!s.muted || (window.__aura.params.volume !== undefined && window.__aura.params.volume <= 0);
    if (mediaBlur) mediaBlur.muted = true;
  }
};
window.onAuraMouse = function(m) {
  var src = (window.__aura && window.__aura.mouseTarget) || m;
  if (src) { curMouse.x = src.x; curMouse.y = src.y; }
  if (window.__aura.params && window.__aura.params.parallax) scheduleTransform();
};
window.onAuraAudio = function(a) {
  curBass = (a && a.bass) || 0;
  if (window.__aura.params && (window.__aura.params.audioPulse || window.__aura.params.audioGlitch)) scheduleTransform();
};
setInterval(updateClock, 1000);
applyAll();
</script>
</body>
</html>";
        }

        private static string GetAuroraShaderHtml()
        {
            return @"<!DOCTYPE html>
<html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#020617;display:block;}</style>
" + CommonBridgeScript + @"
</head><body>
<canvas id='gl'></canvas>
<script>
var canvas = document.getElementById('gl');
var gl = canvas.getContext('webgl', { alpha: false, depth: false, stencil: false, antialias: false, preserveDrawingBuffer: false });
if (!gl) { window.__auraFallback('WebGL недоступен'); throw new Error('No WebGL'); }
canvas.addEventListener('webglcontextlost', function(e){ e.preventDefault(); window.__auraFallback('WebGL context lost'); });
function resize(){ var dpr = Math.min(window.devicePixelRatio || 1, (innerWidth > 1920 ? 1.0 : 1.5)); canvas.width = Math.floor(innerWidth * dpr); canvas.height = Math.floor(innerHeight * dpr); gl.viewport(0,0,canvas.width,canvas.height); }
window.addEventListener('resize', resize); resize();

var vs = 'attribute vec2 p; void main(){ gl_Position = vec4(p,0.0,1.0); }';
var fs = `
precision highp float;
uniform vec2 res;
uniform float time;
uniform vec2 mouse;
uniform vec3 c1;
uniform vec3 c2;
uniform float stars;
uniform float audio;

float hash(vec2 p){ return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453123); }
float noise(vec2 p){
  vec2 i = floor(p); vec2 f = fract(p);
  f = f*f*(3.0-2.0*f);
  return mix(mix(hash(i),hash(i+vec2(1.0,0.0)),f.x), mix(hash(i+vec2(0.0,1.0)),hash(i+vec2(1.0,1.0)),f.x), f.y);
}
float fbm(vec2 p){
  float v=0.0, a=0.5;
  for(int i=0;i<5;i++){ v+=a*noise(p); p*=2.02; a*=0.5; }
  return v;
}
void main(){
  vec2 uv = gl_FragCoord.xy / res;
  vec2 m = (mouse - 0.5) * 0.25;
  vec3 sky = mix(vec3(0.01,0.02,0.07), vec3(0.03,0.07,0.16), uv.y);

  // Stars
  vec2 sg = uv * vec2(res.x/res.y, 1.0) * 90.0;
  float st = hash(floor(sg));
  if(st > 0.992) {
    float tw = 0.5 + 0.5*sin(time*3.0 + st*100.0);
    sky += vec3(0.8,0.9,1.0) * tw * stars * (uv.y * 0.9 + 0.1);
  }

  // Aurora ribbons
  float t = time * 0.22;
  vec2 p = vec2(uv.x * 2.5 + m.x, uv.y * 1.4 - 0.35 + m.y);
  float n1 = fbm(vec2(p.x * 1.4 + t, p.y * 2.0 - t*0.5));
  float n2 = fbm(vec2(p.x * 2.1 - t*0.7, p.y * 3.0 + n1));
  float band = exp(-pow((uv.y - 0.55 - 0.18*sin(uv.x*3.14 + n1*3.0)) * 5.2, 2.0));
  float rays = smoothstep(0.32, 0.78, n2) * band;
  vec3 aur = mix(c1, c2, n1) * rays * (1.2 + audio * 1.6);

  // Horizon glow
  float hor = exp(-uv.y * 5.0) * 0.25;
  vec3 col = sky + aur + mix(c1,c2,0.5) * hor;
  gl_FragColor = vec4(col, 1.0);
}`;

function compile(type, src){ var s = gl.createShader(type); gl.shaderSource(s,src); gl.compileShader(s); return s; }
var prog = gl.createProgram();
gl.attachShader(prog, compile(gl.VERTEX_SHADER, vs));
gl.attachShader(prog, compile(gl.FRAGMENT_SHADER, fs));
gl.linkProgram(prog); gl.useProgram(prog);

var buf = gl.createBuffer();
gl.bindBuffer(gl.ARRAY_BUFFER, buf);
gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1,-1,1,-1,-1,1,1,1]), gl.STATIC_DRAW);
var loc = gl.getAttribLocation(prog, 'p');
gl.enableVertexAttribArray(loc);
gl.vertexAttribPointer(loc, 2, gl.FLOAT, false, 0, 0);

var uRes = gl.getUniformLocation(prog,'res');
var uTime = gl.getUniformLocation(prog,'time');
var uMouse = gl.getUniformLocation(prog,'mouse');
var uC1 = gl.getUniformLocation(prog,'c1');
var uC2 = gl.getUniformLocation(prog,'c2');
var uStars = gl.getUniformLocation(prog,'stars');
var uAudio = gl.getUniformLocation(prog,'audio');
var c1Hex = '', c2Hex = '', c1Rgb = new Float32Array(3), c2Rgb = new Float32Array(3);
function parseHex(hex, out){
  var n = parseInt((hex||'#00f5a0').replace('#',''), 16);
  out[0] = ((n>>16)&255)/255; out[1] = ((n>>8)&255)/255; out[2] = (n&255)/255;
}

var simT = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params;
  var spd = p.speed !== undefined ? p.speed : 1.0;
  simT += (window.__aura.dt || 0.016) * spd;
  gl.uniform2f(uRes, canvas.width, canvas.height);
  gl.uniform1f(uTime, simT);
  gl.uniform2f(uMouse, window.__aura.mouse.x, 1.0 - window.__aura.mouse.y);
  var h1 = p.color1 || '#00f5a0', h2 = p.color2 || '#00d9f5';
  if (h1 !== c1Hex) { c1Hex = h1; parseHex(h1, c1Rgb); }
  if (h2 !== c2Hex) { c2Hex = h2; parseHex(h2, c2Rgb); }
  gl.uniform3f(uC1, c1Rgb[0], c1Rgb[1], c1Rgb[2]);
  gl.uniform3f(uC2, c2Rgb[0], c2Rgb[1], c2Rgb[2]);
  gl.uniform1f(uStars, p.stars !== undefined ? p.stars : 1.0);
  var boost = p.audioBoost !== undefined ? p.audioBoost : 1.0;
  gl.uniform1f(uAudio, (window.__aura.audio.bass || 0) * boost);
  gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetNeonSpectrumHtml()
        {
            return @"<!DOCTYPE html>
<html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#050814;display:block;}</style>
" + CommonBridgeScript + @"
</head><body>
<canvas id='c'></canvas>
<script>
var c = document.getElementById('c'), ctx = c.getContext('2d', { alpha: false });
var W = 0, H = 0, dpr = 1, lastClockStr = '', lastClockMin = -1;
function resize(){
  dpr = Math.min(window.devicePixelRatio || 1, 1.5);
  W = window.innerWidth; H = window.innerHeight;
  c.width = Math.floor(W * dpr); c.height = Math.floor(H * dpr);
  ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
}
window.addEventListener('resize', resize); resize();

var rot = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params;
  var a = window.__aura.audio;
  var sens = p.sensitivity !== undefined ? p.sensitivity : 1.2;
  var col1 = p.primaryColor || '#f43f5e';
  var col2 = p.secondaryColor || '#38bdf8';
  var mode = p.mode || 'Кольцо + Волны';
  var w = W, h = H, cx = w * 0.5, cy = h * 0.5;

  ctx.fillStyle = 'rgba(5, 8, 20, 0.28)';
  ctx.fillRect(0, 0, w, h);

  var bass = Math.min(1.5, (a.bass || 0) * sens);
  var bands = a.bands || null;
  if (mode === 'Горизонтальные бары') {
    var count = 64, bw = w / count, barW = Math.max(2, bw - 4);
    ctx.fillStyle = col1;
    for(var i=0;i<count;i+=2){
      var bVal = (bands ? (bands[i & 31] || 0) : 0) * sens;
      var bh = Math.max(4, bVal * h * 0.55);
      ctx.fillRect(i*bw + 2, h - bh, barW, bh);
    }
    ctx.fillStyle = col2;
    for(var i=1;i<count;i+=2){
      var bVal2 = (bands ? (bands[i & 31] || 0) : 0) * sens;
      var bh2 = Math.max(4, bVal2 * h * 0.55);
      ctx.fillRect(i*bw + 2, h - bh2, barW, bh2);
    }
  } else {
    rot += (0.003 + bass * 0.015) * ((window.__aura.dt || 0.016) * 60);
    var baseR = Math.min(w, h) * 0.22 + bass * 28;
    var bars = 64;
    ctx.lineCap = 'round';
    ctx.lineWidth = 4;
    // Batched 2-pass stroke (eliminates 64x shadowBlur + 64x stroke calls!)
    for (var pass = 0; pass < 2; pass++) {
      ctx.strokeStyle = pass === 0 ? col1 : col2;
      ctx.beginPath();
      for(var i=pass;i<bars;i+=2){
        var ang = rot + (i / bars) * 6.2831853;
        var ca = Math.cos(ang), sa = Math.sin(ang);
        var val = (bands ? (bands[i & 31] || 0) : 0) * sens;
        var len = 12 + val * Math.min(w,h) * 0.22;
        ctx.moveTo(cx + ca * baseR, cy + sa * baseR);
        ctx.lineTo(cx + ca * (baseR + len), cy + sa * (baseR + len));
      }
      ctx.stroke();
    }

    if (mode === 'Кольцо + Волны') {
      ctx.beginPath();
      for(var x=0;x<=w;x+=12){
        var idx = ((x/w)*31) | 0;
        var amp = (bands ? (bands[idx] || 0) : 0) * sens * 90;
        var y = h - 70 - Math.sin(x*0.02 + rot*6) * (10 + amp);
        if(x===0) ctx.moveTo(x,y); else ctx.lineTo(x,y);
      }
      ctx.strokeStyle = col2; ctx.lineWidth = 2.5; ctx.stroke();
    }
  }

  if (p.showClock !== false) {
    var d = new Date();
    var m = d.getMinutes();
    if (m !== lastClockMin || !lastClockStr) {
      lastClockMin = m;
      var hh = d.getHours();
      lastClockStr = (hh < 10 ? '0' : '') + hh + ':' + (m < 10 ? '0' : '') + m;
    }
    ctx.fillStyle = 'rgba(255,255,255,0.92)';
    ctx.font = '300 ' + Math.round(Math.min(w,h)*0.075) + 'px Segoe UI';
    ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
    ctx.fillText(lastClockStr, cx, cy);
  }
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetMatrixHtml()
        {
            return @"<!DOCTYPE html>
<html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#030712;display:block;}</style>
" + CommonBridgeScript + @"
</head><body>
<canvas id='c'></canvas>
<script>
var c = document.getElementById('c'), ctx = c.getContext('2d');
var chars = 'アイウエオカキクケコサシスセソタチツテト0123456789ABCDEFZ';
var cols = 0, drops = [], fontSize = 18;
function init(){
  c.width = window.innerWidth; c.height = window.innerHeight;
  fontSize = window.__aura.params.density || 18;
  cols = Math.ceil(c.width / fontSize);
  drops = [];
  for(var i=0;i<cols;i++) drops[i] = Math.random() * -50;
}
window.addEventListener('resize', init);
window.onAuraParams = function(p){
  if ((p.density || 18) !== fontSize) init();
};
init();

function loop(now){
  requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params;
  var bg = p.bgColor || '#030712';
  var fg = p.glyphColor || '#10b981';
  var spd = (p.speed !== undefined ? p.speed : 1.0) * (1 + (window.__aura.audio.bass || 0) * 1.4);
  var mx = window.__aura.mouse.x * c.width;
  var my = window.__aura.mouse.y * c.height;

  ctx.fillStyle = bg + '18';
  ctx.fillRect(0,0,c.width,c.height);
  ctx.font = fontSize + 'px Consolas, monospace';

  for(var i=0;i<drops.length;i++){
    var x = i * fontSize;
    var y = drops[i] * fontSize;
    if (p.mouseRepel !== false) {
      var dx = x - mx, dy = y - my;
      if (dx*dx + dy*dy < 14000) x += (dx > 0 ? 18 : -18);
    }
    var ch = chars[Math.floor(Math.random()*chars.length)];
    ctx.fillStyle = Math.random() > 0.94 ? '#ffffff' : fg;
    ctx.fillText(ch, x, y);
    if (y > c.height && Math.random() > 0.975) drops[i] = 0;
    drops[i] += 0.55 * spd;
  }
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetConstellationHtml()
        {
            return @"<!DOCTYPE html>
<html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;display:block;}</style>
" + CommonBridgeScript + @"
</head><body>
<canvas id='c'></canvas>
<script>
var c = document.getElementById('c'), ctx = c.getContext('2d', { alpha: false });
var W = 0, H = 0, MAXP = 180;
var px = new Float32Array(MAXP), py = new Float32Array(MAXP), pvx = new Float32Array(MAXP), pvy = new Float32Array(MAXP), pr = new Float32Array(MAXP);
var bgGrad = null, bgKey = '';
function resize(){
  var dpr = Math.min(window.devicePixelRatio || 1, 1.5);
  W = window.innerWidth; H = window.innerHeight;
  c.width = Math.floor(W * dpr); c.height = Math.floor(H * dpr);
  ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
  bgKey = '';
}
window.addEventListener('resize', resize); resize();
for (var i = 0; i < MAXP; i++) {
  px[i] = Math.random() * W; py[i] = Math.random() * H;
  pvx[i] = (Math.random() - 0.5) * 1.2; pvy[i] = (Math.random() - 0.5) * 1.2;
  pr[i] = 1.5 + Math.random() * 2;
}

function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params;
  var n = Math.max(10, Math.min(MAXP, Math.floor(p.count || 90)));
  var spd = (p.speed !== undefined ? p.speed : 1.0) * ((window.__aura.dt || 0.016) * 60);
  var pCol = p.particleColor || '#a78bfa';
  var bass = window.__aura.audio.bass || 0;
  var topC = p.bgTop || '#0f172a', botC = p.bgBottom || '#1e1b4b';
  var gk = topC + '|' + botC + '|' + H;
  if (gk !== bgKey) {
    bgKey = gk;
    bgGrad = ctx.createLinearGradient(0, 0, 0, H);
    bgGrad.addColorStop(0, topC);
    bgGrad.addColorStop(1, botC);
  }
  ctx.fillStyle = bgGrad;
  ctx.fillRect(0, 0, W, H);

  var mx = window.__aura.mouse.x * W;
  var my = window.__aura.mouse.y * H;
  var stepMul = spd * (1 + bass * 1.5);
  var rBoost = bass * 2.5;

  for (var i = 0; i < n; i++) {
    var x = px[i] + pvx[i] * stepMul;
    var y = py[i] + pvy[i] * stepMul;
    if (x < 0 || x > W) { pvx[i] *= -1; x = x < 0 ? 0 : W; }
    if (y < 0 || y > H) { pvy[i] *= -1; y = y < 0 ? 0 : H; }
    var dxm = mx - x, dym = my - y;
    if (dxm * dxm + dym * dym < 40000) { x += dxm * 0.01; y += dym * 0.01; }
    px[i] = x; py[i] = y;
  }

  ctx.strokeStyle = pCol;
  ctx.lineWidth = 1;
  var alphaMul = 0.35 + bass * 0.4;
  for (var i = 0; i < n; i++) {
    var ax = px[i], ay = py[i];
    for (var j = i + 1; j < n; j++) {
      var dx = ax - px[j], dy = ay - py[j];
      var d2 = dx * dx + dy * dy;
      if (d2 < 18225) {
        ctx.globalAlpha = (1 - Math.sqrt(d2) / 135) * alphaMul;
        ctx.beginPath(); ctx.moveTo(ax, ay); ctx.lineTo(px[j], py[j]); ctx.stroke();
      }
    }
  }
  ctx.globalAlpha = 1;
  ctx.fillStyle = pCol;
  ctx.beginPath();
  for (var i = 0; i < n; i++) {
    var rad = pr[i] + rBoost;
    ctx.moveTo(px[i] + rad, py[i]);
    ctx.arc(px[i], py[i], rad, 0, 6.2831853);
  }
  ctx.fill();
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetPlasmaShaderHtml()
        {
            return @"<!DOCTYPE html>
<html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#09090b;display:block;}</style>
" + CommonBridgeScript + @"
</head><body>
<canvas id='gl'></canvas>
<script>
var canvas = document.getElementById('gl'), gl = canvas.getContext('webgl', { alpha: false, depth: false, stencil: false, antialias: false, preserveDrawingBuffer: false });
if (!gl) { window.__auraFallback('WebGL недоступен'); throw new Error('No WebGL'); }
canvas.addEventListener('webglcontextlost', function(e){ e.preventDefault(); window.__auraFallback('WebGL context lost'); });
function resize(){ var dpr = Math.min(window.devicePixelRatio || 1, (innerWidth > 1920 ? 1.0 : 1.5)); canvas.width = Math.floor(innerWidth * dpr); canvas.height = Math.floor(innerHeight * dpr); gl.viewport(0,0,canvas.width,canvas.height); }
window.addEventListener('resize', resize); resize();

var vs = 'attribute vec2 p; void main(){ gl_Position = vec4(p,0.0,1.0); }';
var fs = `
precision highp float;
uniform vec2 res;
uniform float time;
uniform vec2 mouse;
uniform vec3 cA;
uniform vec3 cB;
uniform float scale;
uniform float audio;

void main(){
  vec2 uv = (gl_FragCoord.xy / res - 0.5) * scale;
  uv.x *= res.x / res.y;
  uv += (mouse - 0.5) * 0.8;
  float t = time;
  for(int i=1;i<5;i++){
    float fi = float(i);
    uv.x += 0.35 / fi * sin(fi * uv.y + t + 0.3 * fi) + audio * 0.08;
    uv.y += 0.35 / fi * cos(fi * uv.x + t + 0.3 * (fi + 10.0));
  }
  float v = 0.5 + 0.5 * sin(uv.x + uv.y);
  vec3 col = mix(cA * 0.25, cB, pow(v, 1.4));
  col += vec3(0.08, 0.05, 0.14) * (0.5 + 0.5*cos(uv.x - uv.y));
  gl_FragColor = vec4(col, 1.0);
}`;
function compile(type, src){ var s = gl.createShader(type); gl.shaderSource(s,src); gl.compileShader(s); return s; }
var prog = gl.createProgram();
gl.attachShader(prog, compile(gl.VERTEX_SHADER, vs));
gl.attachShader(prog, compile(gl.FRAGMENT_SHADER, fs));
gl.linkProgram(prog); gl.useProgram(prog);
var buf = gl.createBuffer();
gl.bindBuffer(gl.ARRAY_BUFFER, buf);
gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1,-1,1,-1,-1,1,1,1]), gl.STATIC_DRAW);
var loc = gl.getAttribLocation(prog, 'p');
gl.enableVertexAttribArray(loc);
gl.vertexAttribPointer(loc, 2, gl.FLOAT, false, 0, 0);

var uRes = gl.getUniformLocation(prog,'res'), uTime = gl.getUniformLocation(prog,'time'), uMouse = gl.getUniformLocation(prog,'mouse'), uCA = gl.getUniformLocation(prog,'cA'), uCB = gl.getUniformLocation(prog,'cB'), uScale = gl.getUniformLocation(prog,'scale'), uAudio = gl.getUniformLocation(prog,'audio');
var aHex = '', bHex = '', aRgb = new Float32Array(3), bRgb = new Float32Array(3);
function parseHex(hex, out){ var n = parseInt((hex||'#6366f1').replace('#',''),16); out[0]=((n>>16)&255)/255; out[1]=((n>>8)&255)/255; out[2]=(n&255)/255; }
var simT = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params;
  simT += (window.__aura.dt || 0.016) * (p.speed !== undefined ? p.speed : 0.9);
  gl.uniform2f(uRes, canvas.width, canvas.height);
  gl.uniform1f(uTime, simT);
  gl.uniform2f(uMouse, window.__aura.mouse.x, 1.0 - window.__aura.mouse.y);
  var ha = p.tintA || '#6366f1', hb = p.tintB || '#ec4899';
  if (ha !== aHex) { aHex = ha; parseHex(ha, aRgb); }
  if (hb !== bHex) { bHex = hb; parseHex(hb, bRgb); }
  gl.uniform3f(uCA, aRgb[0], aRgb[1], aRgb[2]);
  gl.uniform3f(uCB, bRgb[0], bRgb[1], bRgb[2]);
  gl.uniform1f(uScale, p.scale !== undefined ? p.scale : 3.0);
  gl.uniform1f(uAudio, window.__aura.audio.bass || 0);
  gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetGlassHudHtml()
        {
            return @"<!DOCTYPE html>
<html><head><meta charset='utf-8'>
<style>
  html,body{margin:0;padding:0;width:100%;height:100%;overflow:hidden;font-family:'Segoe UI',sans-serif;color:#fff;}
  #bg{position:fixed;inset:0;transition:background 0.5s;}
  .center{position:fixed;inset:0;display:flex;flex-direction:column;align-items:center;justify-content:center;}
  .card{
    padding:44px 72px; border-radius:28px;
    background:rgba(255,255,255,0.05); border:1px solid rgba(255,255,255,0.12);
    backdrop-filter:blur(24px); text-align:center; box-shadow:0 24px 80px rgba(0,0,0,0.45);
    transition:transform 0.15s ease-out;
  }
  .time{font-size:92px;font-weight:200;letter-spacing:4px;line-height:1;}
  .date{font-size:20px;opacity:0.75;margin-top:12px;text-transform:capitalize;letter-spacing:1px;}
  .bars{display:flex;gap:4px;justify-content:center;align-items:flex-end;height:36px;margin-top:24px;}
  .bar{width:4px;border-radius:2px;background:#38bdf8;transition:height 0.06s;}
</style>
" + CommonBridgeScript + @"
</head><body>
<div id='bg'></div>
<div class='center'>
  <div class='card' id='card'>
    <div class='time' id='time'>00:00</div>
    <div class='date' id='date'></div>
    <div class='bars' id='bars'></div>
  </div>
</div>
<script>
var barsEl = document.getElementById('bars');
var barEls = [];
for(var i=0;i<24;i++){ var b=document.createElement('div'); b.className='bar'; b.style.height='4px'; barsEl.appendChild(b); barEls.push(b); }

var daysRu = ['воскресенье','понедельник','вторник','среда','четверг','пятница','суббота'];
var monthsRu = ['января','февраля','марта','апреля','мая','июня','июля','августа','сентября','октября','ноября','декабря'];
function pad2(n){ return n < 10 ? '0' + n : '' + n; }

function update(){
  var p = window.__aura.params || {};
  var bg1 = p.bg1 || '#050811', bg2 = p.bg2 || '#111827', acc = p.accent || '#00f0ff';
  document.getElementById('bg').style.background = 'radial-gradient(circle at 30% 25%, ' + acc + '26, transparent 52%), linear-gradient(135deg,' + bg1 + ',' + bg2 + ')';
  var now = new Date();
  var h = now.getHours();
  var suffix = '';
  if (p.use24h === false) {
    suffix = h >= 12 ? ' PM' : ' AM';
    h = h % 12;
    if (h === 0) h = 12;
  }
  var timeStr = pad2(h) + ':' + pad2(now.getMinutes()) + (p.showSeconds !== false ? ':' + pad2(now.getSeconds()) : '') + suffix;
  document.getElementById('time').textContent = timeStr;
  document.getElementById('date').textContent = daysRu[now.getDay()] + ', ' + now.getDate() + ' ' + monthsRu[now.getMonth()] + ' ' + now.getFullYear();
  var bands = (window.__aura.audio && window.__aura.audio.bands) || [];
  for(var i=0;i<barEls.length;i++){
    barEls[i].style.background = acc;
    barEls[i].style.height = Math.max(4, (bands[i]||0)*36) + 'px';
  }
}
window.onAuraParams = update;
window.onAuraMouse = function(m){
  var dx = (m.x - 0.5) * 18, dy = (m.y - 0.5) * 18;
  document.getElementById('card').style.transform = 'translate3d(' + dx + 'px,' + dy + 'px,0)';
};
setInterval(update, 100);
update();
</script></body></html>";
        }

        private static string GetSynthwaveHtml()
        {
            return @"<!DOCTYPE html>
<html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#070312;display:block;}</style>
" + CommonBridgeScript + @"
</head><body>
<canvas id='c'></canvas>
<script>
var c = document.getElementById('c'), ctx = c.getContext('2d');
var stars = [];
function resize(){
  c.width = window.innerWidth; c.height = window.innerHeight;
  stars = [];
  for(var i=0;i<110;i++) stars.push({x:Math.random()*c.width, y:Math.random()*c.height*0.52, r:0.6+Math.random()*1.6, p:Math.random()*6.28});
}
window.addEventListener('resize', resize); resize();

var zOff = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  var bass = (window.__aura.audio && window.__aura.audio.bass) || 0;
  var spd = p.speed !== undefined ? p.speed : 1.0;
  var gridCol = p.gridColor || '#00f0ff';
  var sunT = p.sunTop || '#fde047';
  var sunB = p.sunBottom || '#f43f5e';
  var w = c.width, h = c.height;
  var hor = h * 0.56 + (window.__aura.mouse.y - 0.5) * 28;
  var vx = w * 0.5 + (window.__aura.mouse.x - 0.5) * 90;

  // Sky
  var sky = ctx.createLinearGradient(0, 0, 0, hor);
  sky.addColorStop(0, '#050214');
  sky.addColorStop(0.55, '#190a36');
  sky.addColorStop(1, '#3b0c4f');
  ctx.fillStyle = sky;
  ctx.fillRect(0, 0, w, hor);

  // Stars
  for(var i=0;i<stars.length;i++){
    var s = stars[i];
    var tw = 0.4 + 0.6 * Math.sin(now * 0.003 + s.p);
    ctx.fillStyle = 'rgba(255,255,255,' + tw + ')';
    ctx.fillRect(s.x, s.y, s.r, s.r);
  }

  // Sun
  if (p.showSun !== false) {
    var sr = Math.min(w, h) * 0.16 + bass * 22;
    var sy = hor - sr * 0.42;
    ctx.save();
    ctx.beginPath(); ctx.arc(vx, sy, sr, 0, Math.PI*2); ctx.clip();
    var sg = ctx.createLinearGradient(vx, sy - sr, vx, sy + sr);
    sg.addColorStop(0, sunT); sg.addColorStop(1, sunB);
    ctx.fillStyle = sg; ctx.fillRect(vx - sr, sy - sr, sr*2, sr*2);
    ctx.fillStyle = '#1b0830';
    for(var k=0;k<7;k++){
      var ly = sy + sr * 0.1 + k * (sr * 0.13);
      ctx.fillRect(vx - sr, ly, sr*2, 2 + k*1.5);
    }
    ctx.restore();
  }

  // Ground
  var grd = ctx.createLinearGradient(0, hor, 0, h);
  grd.addColorStop(0, '#120526');
  grd.addColorStop(1, '#05020d');
  ctx.fillStyle = grd;
  ctx.fillRect(0, hor, w, h - hor);

  // Horizon glow
  ctx.strokeStyle = sunB; ctx.lineWidth = 2.5;
  ctx.shadowColor = sunB; ctx.shadowBlur = 18 + bass * 20;
  ctx.beginPath(); ctx.moveTo(0, hor); ctx.lineTo(w, hor); ctx.stroke();

  // Perspective Grid
  ctx.strokeStyle = gridCol;
  ctx.shadowColor = gridCol; ctx.shadowBlur = 10;
  ctx.lineWidth = 1.2;
  for(var i=-14;i<=14;i++){
    ctx.beginPath();
    ctx.moveTo(vx + i * 28, hor);
    ctx.lineTo(vx + i * 210, h);
    ctx.stroke();
  }

  zOff = (zOff + 0.018 * spd * (1 + bass * 0.9)) % 1;
  for(var j=0;j<16;j++){
    var t = (j + zOff) / 16;
    var y = hor + Math.pow(t, 2.35) * (h - hor);
    ctx.globalAlpha = 0.2 + t * 0.8;
    ctx.beginPath(); ctx.moveTo(0, y); ctx.lineTo(w, y); ctx.stroke();
  }
  ctx.globalAlpha = 1; ctx.shadowBlur = 0;
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetBlackHoleShaderHtml()
        {
            return @"<!DOCTYPE html>
<html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#020308;display:block;}</style>
" + CommonBridgeScript + @"
</head><body>
<canvas id='gl'></canvas>
<script>
var canvas = document.getElementById('gl');
var gl = canvas.getContext('webgl', { alpha: false, depth: false, stencil: false, antialias: false, preserveDrawingBuffer: false });
if (!gl) { window.__auraFallback('WebGL недоступен'); throw new Error('No WebGL'); }
canvas.addEventListener('webglcontextlost', function(e){ e.preventDefault(); window.__auraFallback('WebGL context lost'); });
function resize(){ var dpr = Math.min(window.devicePixelRatio || 1, (innerWidth > 1920 ? 1.0 : 1.5)); canvas.width = Math.floor(innerWidth * dpr); canvas.height = Math.floor(innerHeight * dpr); gl.viewport(0,0,canvas.width,canvas.height); }
window.addEventListener('resize', resize); resize();

var vs = 'attribute vec2 p; void main(){ gl_Position = vec4(p,0.0,1.0); }';
var fs = `
precision highp float;
uniform vec2 res;
uniform float time;
uniform vec2 mouse;
uniform vec3 cRing;
uniform vec3 cGlow;
uniform float radius;
uniform float audio;

float hash(vec2 p){ return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453); }
float noise(vec2 p){
  vec2 i=floor(p), f=fract(p); f=f*f*(3.0-2.0*f);
  return mix(mix(hash(i),hash(i+vec2(1.0,0.0)),f.x), mix(hash(i+vec2(0.0,1.0)),hash(i+vec2(1.0,1.0)),f.x), f.y);
}
void main(){
  vec2 uv = (gl_FragCoord.xy - 0.5*res) / min(res.x, res.y);
  uv -= (mouse - 0.5) * 0.14;
  float r = length(uv);
  float a = atan(uv.y, uv.x);

  // Swirling accretion disk
  float swirl = noise(vec2(a * 3.0 + time * 1.4, r * 12.0 - time * 1.2));
  float swirl2 = noise(vec2(a * 6.0 - time * 2.1, r * 22.0));
  float disk = exp(-pow((r - (radius + 0.055)) * 12.0, 2.0)) * (0.75 + 0.55 * swirl + 0.3 * swirl2);
  float halo = exp(-abs(r - radius) * 5.2) * (0.55 + audio * 0.85);
  float photon = exp(-pow((r - (radius + 0.008)) * 68.0, 2.0)) * (1.4 + audio * 1.2);

  // Horizontal relativistic jet / disk plane
  float plane = exp(-abs(uv.y) * 16.0) * exp(-r * 2.2) * (0.65 + 0.4 * swirl);

  vec3 col = vec3(0.01, 0.015, 0.035);
  col += cGlow * halo * 0.9;
  col += cRing * (disk + plane * 0.9) * (1.1 + audio * 0.8);
  col += vec3(1.0, 0.95, 0.88) * photon;

  // Event horizon black core
  float core = smoothstep(radius - 0.008, radius + 0.008, r);
  col *= core;
  gl_FragColor = vec4(col, 1.0);
}`;
function compile(type, src){ var s = gl.createShader(type); gl.shaderSource(s,src); gl.compileShader(s); return s; }
var prog = gl.createProgram();
gl.attachShader(prog, compile(gl.VERTEX_SHADER, vs));
gl.attachShader(prog, compile(gl.FRAGMENT_SHADER, fs));
gl.linkProgram(prog); gl.useProgram(prog);
var buf = gl.createBuffer();
gl.bindBuffer(gl.ARRAY_BUFFER, buf);
gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1,-1,1,-1,-1,1,1,1]), gl.STATIC_DRAW);
var loc = gl.getAttribLocation(prog, 'p');
gl.enableVertexAttribArray(loc);
gl.vertexAttribPointer(loc, 2, gl.FLOAT, false, 0, 0);

var uRes = gl.getUniformLocation(prog,'res'), uTime = gl.getUniformLocation(prog,'time'), uMouse = gl.getUniformLocation(prog,'mouse'), uRing = gl.getUniformLocation(prog,'cRing'), uGlow = gl.getUniformLocation(prog,'cGlow'), uRad = gl.getUniformLocation(prog,'radius'), uAud = gl.getUniformLocation(prog,'audio');
var rHex = '', gHex = '', rRgb = new Float32Array(3), gRgb = new Float32Array(3);
function parseHex(hex, out){ var n = parseInt((hex||'#fb923c').replace('#',''),16); out[0]=((n>>16)&255)/255; out[1]=((n>>8)&255)/255; out[2]=(n&255)/255; }
var simT = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  simT += (window.__aura.dt || 0.016) * (p.spin !== undefined ? p.spin : 1.0);
  gl.uniform2f(uRes, canvas.width, canvas.height);
  gl.uniform1f(uTime, simT);
  gl.uniform2f(uMouse, window.__aura.mouse.x, 1.0 - window.__aura.mouse.y);
  var hr = p.ringColor || '#fb923c', hg = p.glowColor || '#8b5cf6';
  if (hr !== rHex) { rHex = hr; parseHex(hr, rRgb); }
  if (hg !== gHex) { gHex = hg; parseHex(hg, gRgb); }
  gl.uniform3f(uRing, rRgb[0], rRgb[1], rRgb[2]);
  gl.uniform3f(uGlow, gRgb[0], gRgb[1], gRgb[2]);
  gl.uniform1f(uRad, p.radius !== undefined ? p.radius : 0.22);
  gl.uniform1f(uAud, (window.__aura.audio && window.__aura.audio.bass) || 0);
  gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetStarfieldWarpHtml()
        {
            return @"<!DOCTYPE html>
<html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#03050c;display:block;}</style>
" + CommonBridgeScript + @"
</head><body>
<canvas id='c'></canvas>
<script>
var c = document.getElementById('c'), ctx = c.getContext('2d', { alpha: false });
var W = 0, H = 0, MAXS = 700;
var stX = new Float32Array(MAXS), stY = new Float32Array(MAXS), stZ = new Float32Array(MAXS);
function resize(){
  var dpr = Math.min(window.devicePixelRatio || 1, 1.5);
  W = window.innerWidth; H = window.innerHeight;
  c.width = Math.floor(W * dpr); c.height = Math.floor(H * dpr);
  ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
}
window.addEventListener('resize', resize); resize();
for (var i = 0; i < MAXS; i++) {
  stX[i] = (Math.random() - 0.5) * 2; stY[i] = (Math.random() - 0.5) * 2; stZ[i] = Math.random() * 0.98 + 0.02;
}

function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  var n = Math.max(50, Math.min(MAXS, Math.floor(p.count || 350)));
  var bass = (window.__aura.audio && window.__aura.audio.bass) || 0;
  var spd = (p.speed !== undefined ? p.speed : 1.2) * (0.008 + bass * 0.025) * ((window.__aura.dt || 0.016) * 60);
  var w = W, h = H, hw = w * 0.55, hh = h * 0.55;
  var cx = w * 0.5 + (window.__aura.mouse.x - 0.5) * 160;
  var cy = h * 0.5 + (window.__aura.mouse.y - 0.5) * 120;

  ctx.fillStyle = 'rgba(3, 5, 12, 0.34)';
  ctx.fillRect(0, 0, w, h);

  var sCol = p.starColor || '#e0f2fe';
  var tCol = p.trailColor || '#38bdf8';

  ctx.strokeStyle = tCol;
  ctx.fillStyle = sCol;
  for(var i=0;i<n;i++){
    var pz = stZ[i];
    var z = pz - spd;
    if(z <= 0.01){
      stX[i] = (Math.random()-0.5)*2;
      stY[i] = (Math.random()-0.5)*2;
      z = 1.0; pz = 1.0;
    }
    stZ[i] = z;
    var invP = 1.0 / pz, invZ = 1.0 / z;
    var x1 = cx + stX[i] * invP * hw, y1 = cy + stY[i] * invP * hh;
    var x2 = cx + stX[i] * invZ * hw, y2 = cy + stY[i] * invZ * hh;
    var alpha = Math.min(1, (1 - z) * 1.4);
    ctx.globalAlpha = alpha * 0.75;
    ctx.lineWidth = Math.max(0.8, (1 - z) * 2.6);
    ctx.beginPath(); ctx.moveTo(x1, y1); ctx.lineTo(x2, y2); ctx.stroke();
    ctx.globalAlpha = alpha;
    ctx.fillRect(x2 - 1, y2 - 1, 2.2, 2.2);
  }
  ctx.globalAlpha = 1;
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetOceanShaderHtml()
        {
            return @"<!DOCTYPE html>
<html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#03060f;display:block;}</style>
" + CommonBridgeScript + @"
</head><body>
<canvas id='gl'></canvas>
<script>
var canvas = document.getElementById('gl');
var gl = canvas.getContext('webgl', { alpha: false, depth: false, stencil: false, antialias: false, preserveDrawingBuffer: false });
if (!gl) { window.__auraFallback('WebGL недоступен'); throw new Error('No WebGL'); }
canvas.addEventListener('webglcontextlost', function(e){ e.preventDefault(); window.__auraFallback('WebGL context lost'); });
function resize(){ var dpr = Math.min(window.devicePixelRatio || 1, (innerWidth > 1920 ? 1.0 : 1.5)); canvas.width = Math.floor(innerWidth * dpr); canvas.height = Math.floor(innerHeight * dpr); gl.viewport(0,0,canvas.width,canvas.height); }
window.addEventListener('resize', resize); resize();

var vs = 'attribute vec2 p; void main(){ gl_Position = vec4(p,0.0,1.0); }';
var fs = `
precision highp float;
uniform vec2 res;
uniform float time;
uniform vec2 mouse;
uniform vec3 cWater;
uniform vec3 cGlint;
uniform float chop;
uniform float audio;

void main(){
  vec2 uv = gl_FragCoord.xy / res;
  float hor = 0.54 + (mouse.y - 0.5) * 0.08;
  vec3 sky = mix(vec3(0.015, 0.03, 0.07), vec3(0.03, 0.09, 0.17), smoothstep(hor, 1.0, uv.y));
  float moonX = 0.5 + (mouse.x - 0.5) * 0.18;
  float moonD = length(vec2((uv.x - moonX) * (res.x/res.y), uv.y - (hor + 0.2)));
  sky += cGlint * exp(-moonD * 8.0) * (0.45 + audio * 0.4);
  sky += vec3(0.9, 0.96, 1.0) * smoothstep(0.055, 0.048, moonD);

  if (uv.y >= hor) {
    gl_FragColor = vec4(sky, 1.0);
    return;
  }
  float depth = (hor - uv.y) / hor;
  float z = 1.0 / (depth + 0.04);
  float x = (uv.x - 0.5) * z * 1.4;
  float w1 = sin(x * 1.6 + time * 1.4 + z * 0.45) * 0.5;
  float w2 = cos(x * 2.7 - time * 1.9 + z * 0.7) * 0.35;
  float wave = (w1 + w2) * chop;
  float refl = exp(-abs((uv.x - moonX) + wave * 0.035) * (9.0 + depth * 12.0));
  float shimmer = pow(max(0.0, 0.5 + 0.5 * sin(z * 2.2 - time * 2.5 + wave * 3.0)), 4.0);
  vec3 col = mix(cWater * 0.25, cWater, 1.0 - depth * 0.7);
  col += cGlint * refl * (0.55 + shimmer * 0.75 + audio * 0.65) * (1.0 - depth * 0.45);
  col = mix(col, sky * 0.85, exp(-depth * 14.0));
  gl_FragColor = vec4(col, 1.0);
}`;
function compile(type, src){ var s = gl.createShader(type); gl.shaderSource(s,src); gl.compileShader(s); return s; }
var prog = gl.createProgram();
gl.attachShader(prog, compile(gl.VERTEX_SHADER, vs));
gl.attachShader(prog, compile(gl.FRAGMENT_SHADER, fs));
gl.linkProgram(prog); gl.useProgram(prog);
var buf = gl.createBuffer();
gl.bindBuffer(gl.ARRAY_BUFFER, buf);
gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1,-1,1,-1,-1,1,1,1]), gl.STATIC_DRAW);
var loc = gl.getAttribLocation(prog, 'p');
gl.enableVertexAttribArray(loc);
gl.vertexAttribPointer(loc, 2, gl.FLOAT, false, 0, 0);

var uRes = gl.getUniformLocation(prog,'res'), uTime = gl.getUniformLocation(prog,'time'), uMouse = gl.getUniformLocation(prog,'mouse'), uWater = gl.getUniformLocation(prog,'cWater'), uGlint = gl.getUniformLocation(prog,'cGlint'), uChop = gl.getUniformLocation(prog,'chop'), uAud = gl.getUniformLocation(prog,'audio');
var wHex = '', gHex = '', wRgb = new Float32Array(3), gRgb = new Float32Array(3);
function parseHex(hex, out){ var n = parseInt((hex||'#38bdf8').replace('#',''),16); out[0]=((n>>16)&255)/255; out[1]=((n>>8)&255)/255; out[2]=(n&255)/255; }
var simT = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  simT += (window.__aura.dt || 0.016) * (p.speed !== undefined ? p.speed : 0.8);
  gl.uniform2f(uRes, canvas.width, canvas.height);
  gl.uniform1f(uTime, simT);
  gl.uniform2f(uMouse, window.__aura.mouse.x, 1.0 - window.__aura.mouse.y);
  var hw = p.waterColor || '#0c4a6e', hg = p.glintColor || '#38bdf8';
  if (hw !== wHex) { wHex = hw; parseHex(hw, wRgb); }
  if (hg !== gHex) { gHex = hg; parseHex(hg, gRgb); }
  gl.uniform3f(uWater, wRgb[0], wRgb[1], wRgb[2]);
  gl.uniform3f(uGlint, gRgb[0], gRgb[1], gRgb[2]);
  gl.uniform1f(uChop, p.chop !== undefined ? p.chop : 1.2);
  gl.uniform1f(uAud, (window.__aura.audio && window.__aura.audio.bass) || 0);
  gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetTopographyHtml()
        {
            return @"<!DOCTYPE html>
<html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#040710;display:block;}</style>
" + CommonBridgeScript + @"
</head><body>
<canvas id='gl'></canvas>
<script>
var canvas = document.getElementById('gl');
var gl = canvas.getContext('webgl', { alpha: false, depth: false, stencil: false, antialias: false, preserveDrawingBuffer: false });
if (!gl) { window.__auraFallback('WebGL недоступен'); throw new Error('No WebGL'); }
canvas.addEventListener('webglcontextlost', function(e){ e.preventDefault(); window.__auraFallback('WebGL context lost'); });
function resize(){ var dpr = Math.min(window.devicePixelRatio || 1, (innerWidth > 1920 ? 1.0 : 1.5)); canvas.width = Math.floor(innerWidth * dpr); canvas.height = Math.floor(innerHeight * dpr); gl.viewport(0,0,canvas.width,canvas.height); }
window.addEventListener('resize', resize); resize();

var vs = 'attribute vec2 p; void main(){ gl_Position = vec4(p,0.0,1.0); }';
var fs = `
precision highp float;
uniform vec2 res;
uniform float time;
uniform vec2 mouse;
uniform vec3 cLine;
uniform vec3 cBg;
uniform float levels;
uniform float audio;

float hash(vec2 p){ return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453123); }
float noise(vec2 p){
  vec2 i=floor(p), f=fract(p); f=f*f*(3.0-2.0*f);
  return mix(mix(hash(i),hash(i+vec2(1.0,0.0)),f.x), mix(hash(i+vec2(0.0,1.0)),hash(i+vec2(1.0,1.0)),f.x), f.y);
}
float fbm(vec2 p){
  float v=0.0, a=0.5;
  for(int i=0;i<4;i++){ v+=a*noise(p); p*=2.03; a*=0.5; }
  return v;
}
void main(){
  vec2 uv = gl_FragCoord.xy / res;
  vec2 p = uv * vec2(res.x/res.y, 1.0) * 2.4;
  float md = length(uv - mouse);
  float elev = fbm(p + vec2(time * 0.08, -time * 0.06)) + exp(-md * 5.0) * 0.22 + audio * 0.14;
  float bands = elev * levels;
  float line = smoothstep(0.06, 0.0, abs(fract(bands) - 0.5));
  float major = smoothstep(0.08, 0.0, abs(fract(bands * 0.25) - 0.5));
  vec3 col = mix(cBg, cLine, line * 0.42 + major * 0.45);
  gl_FragColor = vec4(col, 1.0);
}`;
function compile(type, src){ var s = gl.createShader(type); gl.shaderSource(s,src); gl.compileShader(s); return s; }
var prog = gl.createProgram();
gl.attachShader(prog, compile(gl.VERTEX_SHADER, vs));
gl.attachShader(prog, compile(gl.FRAGMENT_SHADER, fs));
gl.linkProgram(prog); gl.useProgram(prog);
var buf = gl.createBuffer();
gl.bindBuffer(gl.ARRAY_BUFFER, buf);
gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1,-1,1,-1,-1,1,1,1]), gl.STATIC_DRAW);
var loc = gl.getAttribLocation(prog, 'p');
gl.enableVertexAttribArray(loc);
gl.vertexAttribPointer(loc, 2, gl.FLOAT, false, 0, 0);

var uRes = gl.getUniformLocation(prog,'res'), uTime = gl.getUniformLocation(prog,'time'), uMouse = gl.getUniformLocation(prog,'mouse'), uLine = gl.getUniformLocation(prog,'cLine'), uBg = gl.getUniformLocation(prog,'cBg'), uLvl = gl.getUniformLocation(prog,'levels'), uAud = gl.getUniformLocation(prog,'audio');
var lHex = '', bHex = '', lRgb = new Float32Array(3), bRgb = new Float32Array(3);
function parseHex(hex, out){ var n = parseInt((hex||'#38bdf8').replace('#',''),16); out[0]=((n>>16)&255)/255; out[1]=((n>>8)&255)/255; out[2]=(n&255)/255; }
var simT = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  simT += (window.__aura.dt || 0.016) * (p.speed !== undefined ? p.speed : 0.7);
  gl.uniform2f(uRes, canvas.width, canvas.height);
  gl.uniform1f(uTime, simT);
  gl.uniform2f(uMouse, window.__aura.mouse.x, 1.0 - window.__aura.mouse.y);
  var hl = p.lineColor || '#38bdf8', hb = p.bgColor || '#040710';
  if (hl !== lHex) { lHex = hl; parseHex(hl, lRgb); }
  if (hb !== bHex) { bHex = hb; parseHex(hb, bRgb); }
  gl.uniform3f(uLine, lRgb[0], lRgb[1], lRgb[2]);
  gl.uniform3f(uBg, bRgb[0], bRgb[1], bRgb[2]);
  gl.uniform1f(uLvl, p.levels !== undefined ? p.levels : 11);
  gl.uniform1f(uAud, (window.__aura.audio && window.__aura.audio.bass) || 0);
  gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetIsometricWaveHtml()
        {
            return @"<!DOCTYPE html>
<html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#040710;display:block;}</style>
" + CommonBridgeScript + @"
</head><body>
<canvas id='c'></canvas>
<script>
var c = document.getElementById('c'), ctx = c.getContext('2d');
function resize(){ c.width = window.innerWidth; c.height = window.innerHeight; }
window.addEventListener('resize', resize); resize();

var simT = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  var spd = p.speed !== undefined ? p.speed : 1.0;
  var amp = p.height !== undefined ? p.height : 42;
  var accent = p.topColor || '#38bdf8';
  var bass = (window.__aura.audio && window.__aura.audio.bass) || 0;
  simT += 0.03 * spd;

  var w = c.width, h = c.height;
  ctx.fillStyle = p.bgColor || '#040710';
  ctx.fillRect(0, 0, w, h);

  var cols = 12, rows = 12;
  var tileW = Math.min(w, h) * 0.068;
  var tileH = tileW * 0.52;
  var ox = w * 0.5;
  var oy = h * 0.5 - (rows * tileH * 0.45);
  var mx = window.__aura.mouse.x * cols;
  var my = window.__aura.mouse.y * rows;

  for(var y=0;y<rows;y++){
    for(var x=0;x<cols;x++){
      var dx = x - mx, dy = y - my;
      var md = Math.sqrt(dx*dx + dy*dy);
      var wave = Math.sin(x * 0.55 + simT) * Math.cos(y * 0.55 + simT * 0.8);
      var ripple = Math.exp(-md * 0.45) * 1.4;
      var elev = (wave * 0.5 + 0.5 + ripple + bass * 0.8) * amp;

      var sx = ox + (x - y) * (tileW * 0.52);
      var sy = oy + (x + y) * (tileH * 0.52) - elev;

      // Top face
      ctx.beginPath();
      ctx.moveTo(sx, sy);
      ctx.lineTo(sx + tileW*0.5, sy + tileH*0.5);
      ctx.lineTo(sx, sy + tileH);
      ctx.lineTo(sx - tileW*0.5, sy + tileH*0.5);
      ctx.closePath();
      ctx.fillStyle = accent;
      ctx.globalAlpha = 0.14 + Math.min(0.65, elev / (amp * 2.2));
      ctx.fill();
      ctx.strokeStyle = accent;
      ctx.globalAlpha = 0.45;
      ctx.lineWidth = 1;
      ctx.stroke();

      // Left face
      ctx.beginPath();
      ctx.moveTo(sx - tileW*0.5, sy + tileH*0.5);
      ctx.lineTo(sx, sy + tileH);
      ctx.lineTo(sx, sy + tileH + elev + 30);
      ctx.lineTo(sx - tileW*0.5, sy + tileH*0.5 + elev + 30);
      ctx.closePath();
      ctx.fillStyle = '#0a1224';
      ctx.globalAlpha = 0.92;
      ctx.fill();

      // Right face
      ctx.beginPath();
      ctx.moveTo(sx + tileW*0.5, sy + tileH*0.5);
      ctx.lineTo(sx, sy + tileH);
      ctx.lineTo(sx, sy + tileH + elev + 30);
      ctx.lineTo(sx + tileW*0.5, sy + tileH*0.5 + elev + 30);
      ctx.closePath();
      ctx.fillStyle = '#060b16';
      ctx.globalAlpha = 0.96;
      ctx.fill();
    }
  }
  ctx.globalAlpha = 1;
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetFluidInkShaderHtml()
        {
            return @"<!DOCTYPE html>
<html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#040710;display:block;}</style>
" + CommonBridgeScript + @"
</head><body>
<canvas id='gl'></canvas>
<script>
var canvas = document.getElementById('gl');
var gl = canvas.getContext('webgl', { alpha: false, depth: false, stencil: false, antialias: false, preserveDrawingBuffer: false });
if (!gl) { window.__auraFallback('WebGL недоступен'); throw new Error('No WebGL'); }
canvas.addEventListener('webglcontextlost', function(e){ e.preventDefault(); window.__auraFallback('WebGL context lost'); });
function resize(){ var dpr = Math.min(window.devicePixelRatio || 1, (innerWidth > 1920 ? 1.0 : 1.5)); canvas.width = Math.floor(innerWidth * dpr); canvas.height = Math.floor(innerHeight * dpr); gl.viewport(0,0,canvas.width,canvas.height); }
window.addEventListener('resize', resize); resize();

var vs = 'attribute vec2 p; void main(){ gl_Position = vec4(p,0.0,1.0); }';
var fs = `
precision highp float;
uniform vec2 res;
uniform float time;
uniform vec2 mouse;
uniform vec3 cInk;
uniform vec3 cBase;
uniform float contrast;
uniform float audio;

float hash(vec2 p){ return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453123); }
float noise(vec2 p){
  vec2 i=floor(p), f=fract(p); f=f*f*(3.0-2.0*f);
  return mix(mix(hash(i),hash(i+vec2(1.0,0.0)),f.x), mix(hash(i+vec2(0.0,1.0)),hash(i+vec2(1.0,1.0)),f.x), f.y);
}
float fbm(vec2 p){
  float v=0.0, a=0.5;
  for(int i=0;i<5;i++){ v+=a*noise(p); p*=2.02; a*=0.5; }
  return v;
}
void main(){
  vec2 uv = gl_FragCoord.xy / res;
  vec2 p = uv * vec2(res.x/res.y, 1.0) * 2.2;
  vec2 q = vec2(fbm(p + vec2(0.0, time * 0.14)), fbm(p + vec2(5.2, -time * 0.12)));
  vec2 m = (mouse - 0.5) * 0.6;
  vec2 r = vec2(fbm(p + 3.2 * q + m + vec2(1.7, 9.2) + time * 0.08),
                fbm(p + 3.2 * q - m + vec2(8.3, 2.8) - time * 0.09));
  float f = fbm(p + 2.8 * r);
  float silk = pow(clamp(f * contrast, 0.0, 1.0), 2.2);
  float ridge = smoothstep(0.45, 0.72, length(r)) * (0.45 + audio * 0.9);
  vec3 col = mix(cBase, cInk * 0.55, silk);
  col += cInk * ridge * 0.65;
  gl_FragColor = vec4(col, 1.0);
}`;
function compile(type, src){ var s = gl.createShader(type); gl.shaderSource(s,src); gl.compileShader(s); return s; }
var prog = gl.createProgram();
gl.attachShader(prog, compile(gl.VERTEX_SHADER, vs));
gl.attachShader(prog, compile(gl.FRAGMENT_SHADER, fs));
gl.linkProgram(prog); gl.useProgram(prog);
var buf = gl.createBuffer();
gl.bindBuffer(gl.ARRAY_BUFFER, buf);
gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1,-1,1,-1,-1,1,1,1]), gl.STATIC_DRAW);
var loc = gl.getAttribLocation(prog, 'p');
gl.enableVertexAttribArray(loc);
gl.vertexAttribPointer(loc, 2, gl.FLOAT, false, 0, 0);

var uRes = gl.getUniformLocation(prog,'res'), uTime = gl.getUniformLocation(prog,'time'), uMouse = gl.getUniformLocation(prog,'mouse'), uInk = gl.getUniformLocation(prog,'cInk'), uBase = gl.getUniformLocation(prog,'cBase'), uCon = gl.getUniformLocation(prog,'contrast'), uAud = gl.getUniformLocation(prog,'audio');
var iHex = '', bHex = '', iRgb = new Float32Array(3), bRgb = new Float32Array(3);
function parseHex(hex, out){ var n = parseInt((hex||'#38bdf8').replace('#',''),16); out[0]=((n>>16)&255)/255; out[1]=((n>>8)&255)/255; out[2]=(n&255)/255; }
var simT = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  simT += (window.__aura.dt || 0.016) * (p.speed !== undefined ? p.speed : 0.75);
  gl.uniform2f(uRes, canvas.width, canvas.height);
  gl.uniform1f(uTime, simT);
  gl.uniform2f(uMouse, window.__aura.mouse.x, 1.0 - window.__aura.mouse.y);
  var hi = p.inkColor || '#38bdf8', hb = p.baseColor || '#040710';
  if (hi !== iHex) { iHex = hi; parseHex(hi, iRgb); }
  if (hb !== bHex) { bHex = hb; parseHex(hb, bRgb); }
  gl.uniform3f(uInk, iRgb[0], iRgb[1], iRgb[2]);
  gl.uniform3f(uBase, bRgb[0], bRgb[1], bRgb[2]);
  gl.uniform1f(uCon, p.contrast !== undefined ? p.contrast : 1.3);
  gl.uniform1f(uAud, (window.__aura.audio && window.__aura.audio.bass) || 0);
  gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetLiquidMercuryShaderHtml()
        {
            return @"<!DOCTYPE html><html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#03050c;display:block;}</style>" + CommonBridgeScript + @"
</head><body><canvas id='c'></canvas><script>
var canvas = document.getElementById('c');
var gl = canvas.getContext('webgl', { alpha: false, depth: false, stencil: false, antialias: false, preserveDrawingBuffer: false });
if(!gl){ window.__auraFallback('WebGL unavailable'); }
function resize(){ var dpr = Math.min(window.devicePixelRatio||1, (innerWidth > 1920 ? 1.0 : 1.25)); canvas.width = Math.floor(innerWidth*dpr); canvas.height = Math.floor(innerHeight*dpr); gl.viewport(0,0,canvas.width,canvas.height); }
addEventListener('resize', resize); resize();
var vs = 'attribute vec2 p; void main(){ gl_Position = vec4(p,0.0,1.0); }';
var fs = `precision highp float;
uniform vec2 res; uniform float time; uniform vec2 mouse; uniform vec3 cSpec; uniform vec3 cRim; uniform float gloss; uniform float audio;
float hash(vec2 p){ return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453); }
float noise(vec2 p){ vec2 i=floor(p), f=fract(p); f=f*f*(3.0-2.0*f); return mix(mix(hash(i),hash(i+vec2(1.0,0.0)),f.x), mix(hash(i+vec2(0.0,1.0)),hash(i+vec2(1.0,1.0)),f.x), f.y); }
float hfield(vec2 p){
  float t = time * 0.42;
  float v = sin(p.x*1.8 + t) * cos(p.y*1.6 - t*0.8) * 0.45;
  v += noise(p*1.9 + vec2(t*0.5, -t*0.35)) * 0.55;
  v += noise(p*3.8 - vec2(t*0.4, t*0.6)) * 0.22;
  vec2 m = (mouse - 0.5) * vec2(res.x/res.y, 1.0) * 3.0;
  float md = length(p - m);
  v += sin(md * 7.0 - time * 4.5) * exp(-md * 1.4) * (0.28 + audio * 0.45);
  return v;
}
void main(){
  vec2 uv = (gl_FragCoord.xy - 0.5*res) / res.y;
  vec2 p = uv * 3.0;
  float e = 0.018;
  float h = hfield(p);
  float hx = hfield(p + vec2(e,0.0)) - h;
  float hy = hfield(p + vec2(0.0,e)) - h;
  vec3 n = normalize(vec3(-hx*4.2, -hy*4.2, 1.0));
  vec3 l1 = normalize(vec3(0.55, 0.72, 0.85));
  vec3 l2 = normalize(vec3(-0.7, -0.4, 0.6));
  vec3 vdir = vec3(0.0, 0.0, 1.0);
  float spec1 = pow(max(dot(reflect(-l1, n), vdir), 0.0), 22.0) * gloss;
  float spec2 = pow(max(dot(reflect(-l2, n), vdir), 0.0), 10.0) * (0.5 + audio * 0.9);
  float fresnel = pow(1.0 - max(dot(n, vdir), 0.0), 3.0);
  vec3 col = vec3(0.02, 0.035, 0.065) + cRim * (fresnel * 0.55 + spec2 * 0.42) + cSpec * spec1 * 0.85;
  gl_FragColor = vec4(col, 1.0);
}`;
function comp(t,s){ var sh=gl.createShader(t); gl.shaderSource(sh,s); gl.compileShader(sh); return sh; }
var pr = gl.createProgram(); gl.attachShader(pr,comp(gl.VERTEX_SHADER,vs)); gl.attachShader(pr,comp(gl.FRAGMENT_SHADER,fs)); gl.linkProgram(pr); gl.useProgram(pr);
var b = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER,b); gl.bufferData(gl.ARRAY_BUFFER,new Float32Array([-1,-1,1,-1,-1,1,1,1]),gl.STATIC_DRAW);
var l = gl.getAttribLocation(pr,'p'); gl.enableVertexAttribArray(l); gl.vertexAttribPointer(l,2,gl.FLOAT,false,0,0);
var uRes=gl.getUniformLocation(pr,'res'),uTime=gl.getUniformLocation(pr,'time'),uMouse=gl.getUniformLocation(pr,'mouse'),uSpec=gl.getUniformLocation(pr,'cSpec'),uRim=gl.getUniformLocation(pr,'cRim'),uGloss=gl.getUniformLocation(pr,'gloss'),uAud=gl.getUniformLocation(pr,'audio');
var sH='',rH='',sR=new Float32Array(3),rR=new Float32Array(3);
function h2r(h,o){ var n=parseInt((h||'#38bdf8').replace('#',''),16); o[0]=((n>>16)&255)/255; o[1]=((n>>8)&255)/255; o[2]=(n&255)/255; }
var simT = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  simT += (window.__aura.dt || 0.016) * (p.speed !== undefined ? p.speed : 0.85);
  gl.uniform2f(uRes, canvas.width, canvas.height);
  gl.uniform1f(uTime, simT);
  gl.uniform2f(uMouse, window.__aura.mouse.x, 1.0 - window.__aura.mouse.y);
  var hs = p.specColor||'#e0f2fe', hr = p.rimColor||'#38bdf8';
  if(hs!==sH){ sH=hs; h2r(hs,sR); } if(hr!==rH){ rH=hr; h2r(hr,rR); }
  gl.uniform3f(uSpec, sR[0],sR[1],sR[2]);
  gl.uniform3f(uRim, rR[0],rR[1],rR[2]);
  gl.uniform1f(uGloss, p.gloss !== undefined ? p.gloss : 1.4);
  gl.uniform1f(uAud, (window.__aura.audio && window.__aura.audio.bass) || 0);
  gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetCyberRainWindowHtml()
        {
            return @"<!DOCTYPE html><html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#03060f;display:block;}</style>" + CommonBridgeScript + @"
</head><body><canvas id='c'></canvas><script>
var c = document.getElementById('c'), ctx = c.getContext('2d');
var W = 0, H = 0, drops = [], lights = [];
function init(){
  W = c.width = innerWidth; H = c.height = innerHeight;
  lights = [];
  for(var i=0;i<36;i++){
    lights.push({ x: Math.random()*W, y: H*0.25 + Math.random()*H*0.68, r: 24 + Math.random()*72, a: 0.06 + Math.random()*0.18, ph: Math.random()*6.28, warm: i%4===0 });
  }
  drops = [];
  for(var j=0;j<130;j++){
    drops.push({ x: Math.random()*W, y: Math.random()*H, r: 1.8 + Math.random()*3.8, vy: 0.7 + Math.random()*2.6, trail: 18 + Math.random()*44, wobble: Math.random()*6.28 });
  }
}
addEventListener('resize', init); init();
var t = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  var spd = p.speed !== undefined ? p.speed : 1.0;
  var dens = Math.min(drops.length, Math.max(20, Math.floor(p.density !== undefined ? p.density : 85)));
  var bCount = Math.min(lights.length, Math.floor(p.bokeh !== undefined ? p.bokeh : 26));
  var acc = p.accentColor || '#38bdf8';
  var bass = (window.__aura.audio && window.__aura.audio.bass) || 0;
  var mx = (window.__aura.mouse.x - 0.5) * 28, my = (window.__aura.mouse.y - 0.5) * 18;
  t += 0.016 * spd;

  var bg = ctx.createLinearGradient(0, 0, 0, H);
  bg.addColorStop(0, '#02040a'); bg.addColorStop(0.55, '#071124'); bg.addColorStop(1, '#040814');
  ctx.fillStyle = bg; ctx.fillRect(0, 0, W, H);

  for(var i=0;i<bCount;i++){
    var l = lights[i];
    var pulse = 0.82 + Math.sin(t*1.2 + l.ph)*0.18 + bass*0.35;
    var gx = l.x - mx*0.6, gy = l.y - my*0.6;
    var g = ctx.createRadialGradient(gx, gy, 2, gx, gy, l.r * pulse);
    g.addColorStop(0, l.warm ? 'rgba(224,242,254,'+(l.a*1.1)+')' : acc + '38');
    g.addColorStop(1, 'transparent');
    ctx.fillStyle = g;
    ctx.beginPath(); ctx.arc(gx, gy, l.r * pulse, 0, Math.PI*2); ctx.fill();
  }

  for(var j=0;j<dens;j++){
    var d = drops[j];
    d.y += d.vy * spd * (1 + bass*0.6);
    d.x += Math.sin(t*2.1 + d.wobble) * 0.25;
    if(d.y - d.trail > H){ d.y = -20; d.x = Math.random()*W; }
    var dx = d.x + mx*0.35, dy = d.y + my*0.35;
    var tg = ctx.createLinearGradient(dx, dy - d.trail, dx, dy);
    tg.addColorStop(0, 'rgba(224,242,254,0)');
    tg.addColorStop(1, 'rgba(224,242,254,0.22)');
    ctx.strokeStyle = tg; ctx.lineWidth = d.r * 0.55;
    ctx.beginPath(); ctx.moveTo(dx, dy - d.trail); ctx.lineTo(dx, dy); ctx.stroke();

    ctx.fillStyle = 'rgba(224,242,254,0.42)';
    ctx.beginPath(); ctx.ellipse(dx, dy, d.r*0.72, d.r*1.15, 0, 0, Math.PI*2); ctx.fill();
    ctx.fillStyle = 'rgba(255,255,255,0.75)';
    ctx.beginPath(); ctx.arc(dx - d.r*0.2, dy - d.r*0.3, d.r*0.24, 0, Math.PI*2); ctx.fill();
  }
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetSolarEclipseShaderHtml()
        {
            return @"<!DOCTYPE html><html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#02040a;display:block;}</style>" + CommonBridgeScript + @"
</head><body><canvas id='c'></canvas><script>
var canvas = document.getElementById('c');
var gl = canvas.getContext('webgl', { alpha: false, depth: false, stencil: false, antialias: false, preserveDrawingBuffer: false });
if(!gl){ window.__auraFallback('WebGL unavailable'); }
function resize(){ var dpr = Math.min(window.devicePixelRatio||1, (innerWidth > 1920 ? 1.0 : 1.25)); canvas.width = Math.floor(innerWidth*dpr); canvas.height = Math.floor(innerHeight*dpr); gl.viewport(0,0,canvas.width,canvas.height); }
addEventListener('resize', resize); resize();
var vs = 'attribute vec2 p; void main(){ gl_Position = vec4(p,0.0,1.0); }';
var fs = `precision highp float;
uniform vec2 res; uniform float time; uniform vec2 mouse; uniform vec3 cCor; uniform vec3 cRim; uniform float audio;
float hash(vec2 p){ return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453); }
float noise(vec2 p){ vec2 i=floor(p), f=fract(p); f=f*f*(3.0-2.0*f); return mix(mix(hash(i),hash(i+vec2(1.0,0.0)),f.x), mix(hash(i+vec2(0.0,1.0)),hash(i+vec2(1.0,1.0)),f.x), f.y); }
float fbm(vec2 p){ float v=0.0, a=0.5; for(int i=0;i<5;i++){ v+=a*noise(p); p*=2.05; a*=0.5; } return v; }
void main(){
  vec2 uv = (gl_FragCoord.xy - 0.5*res) / res.y;
  uv -= (mouse - 0.5) * 0.08;
  float r = length(uv);
  float ang = atan(uv.y, uv.x);
  float radius = 0.24 + audio * 0.025;
  float rays = fbm(vec2(ang * 3.5 + time * 0.25, r * 5.0 - time * 0.7));
  float corona = exp(-abs(r - radius) * (6.5 - audio * 2.2)) * (0.65 + rays * 1.15);
  float rim = smoothstep(radius + 0.022, radius, r) * smoothstep(radius - 0.008, radius, r) * (1.8 + audio * 1.4);
  float outerGlow = exp(-max(r - radius, 0.0) * 2.8) * (0.35 + rays * 0.45);
  float mask = smoothstep(radius - 0.004, radius + 0.008, r);
  vec3 col = (cCor * (corona + outerGlow) + cRim * rim) * mask;
  float star = pow(hash(floor(gl_FragCoord.xy * 0.5)), 24.0) * smoothstep(radius + 0.08, radius + 0.35, r) * 0.85;
  col += vec3(star);
  gl_FragColor = vec4(col, 1.0);
}`;
function comp(t,s){ var sh=gl.createShader(t); gl.shaderSource(sh,s); gl.compileShader(sh); return sh; }
var pr = gl.createProgram(); gl.attachShader(pr,comp(gl.VERTEX_SHADER,vs)); gl.attachShader(pr,comp(gl.FRAGMENT_SHADER,fs)); gl.linkProgram(pr); gl.useProgram(pr);
var b = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER,b); gl.bufferData(gl.ARRAY_BUFFER,new Float32Array([-1,-1,1,-1,-1,1,1,1]),gl.STATIC_DRAW);
var l = gl.getAttribLocation(pr,'p'); gl.enableVertexAttribArray(l); gl.vertexAttribPointer(l,2,gl.FLOAT,false,0,0);
var uRes=gl.getUniformLocation(pr,'res'),uTime=gl.getUniformLocation(pr,'time'),uMouse=gl.getUniformLocation(pr,'mouse'),uCor=gl.getUniformLocation(pr,'cCor'),uRim=gl.getUniformLocation(pr,'cRim'),uAud=gl.getUniformLocation(pr,'audio');
var h1C='',h2C='',r1=new Float32Array(3),r2=new Float32Array(3);
function h2r(h,o){ var n=parseInt((h||'#38bdf8').replace('#',''),16); o[0]=((n>>16)&255)/255; o[1]=((n>>8)&255)/255; o[2]=(n&255)/255; }
var simT = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  simT += (window.__aura.dt || 0.016) * (p.speed !== undefined ? p.speed : 1.0);
  var boost = p.audioBoost !== undefined ? p.audioBoost : 1.3;
  gl.uniform2f(uRes, canvas.width, canvas.height);
  gl.uniform1f(uTime, simT);
  gl.uniform2f(uMouse, window.__aura.mouse.x, 1.0 - window.__aura.mouse.y);
  var s1 = p.coronaColor||'#38bdf8', s2 = p.coreRim||'#e0f2fe';
  if(s1!==h1C){ h1C=s1; h2r(s1,r1); } if(s2!==h2C){ h2C=s2; h2r(s2,r2); }
  gl.uniform3f(uCor, r1[0],r1[1],r1[2]);
  gl.uniform3f(uRim, r2[0],r2[1],r2[2]);
  gl.uniform1f(uAud, ((window.__aura.audio && window.__aura.audio.bass) || 0) * boost);
  gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetDeepNebulaShaderHtml()
        {
            return @"<!DOCTYPE html><html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#02040a;display:block;}</style>" + CommonBridgeScript + @"
</head><body><canvas id='c'></canvas><script>
var canvas = document.getElementById('c');
var gl = canvas.getContext('webgl', { alpha: false, depth: false, stencil: false, antialias: false, preserveDrawingBuffer: false });
if(!gl){ window.__auraFallback('WebGL unavailable'); }
function resize(){ var dpr = Math.min(window.devicePixelRatio||1, (innerWidth > 1920 ? 1.0 : 1.25)); canvas.width = Math.floor(innerWidth*dpr); canvas.height = Math.floor(innerHeight*dpr); gl.viewport(0,0,canvas.width,canvas.height); }
addEventListener('resize', resize); resize();
var vs = 'attribute vec2 p; void main(){ gl_Position = vec4(p,0.0,1.0); }';
var fs = `precision highp float;
uniform vec2 res; uniform float time; uniform vec2 mouse; uniform vec3 c1; uniform vec3 c2; uniform float stars; uniform float audio;
float hash(vec2 p){ return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453123); }
float noise(vec2 p){ vec2 i=floor(p), f=fract(p); f=f*f*(3.0-2.0*f); return mix(mix(hash(i),hash(i+vec2(1.0,0.0)),f.x), mix(hash(i+vec2(0.0,1.0)),hash(i+vec2(1.0,1.0)),f.x), f.y); }
float fbm(vec2 p){ float v=0.0, a=0.5; for(int i=0;i<5;i++){ v+=a*noise(p); p*=2.04; a*=0.5; } return v; }
void main(){
  vec2 uv = (gl_FragCoord.xy - 0.5*res) / res.y;
  vec2 m = (mouse - 0.5) * 0.25;
  vec2 p = uv * 2.1 + m;
  float n1 = fbm(p + vec2(time*0.07, -time*0.05));
  float n2 = fbm(p*1.6 + vec2(n1*2.4, -time*0.09));
  float cloud = smoothstep(0.28, 0.86, n2);
  float core = pow(max(0.0, 1.0 - length(uv + m*0.4)*1.35), 2.4) * (0.55 + audio*0.8);
  vec3 col = vec3(0.01, 0.02, 0.05) + c1 * cloud * (0.65 + audio*0.55) + c2 * (pow(cloud, 3.0)*0.55 + core*0.45);
  vec2 sg = floor((uv + m*0.6) * 260.0);
  float st = pow(hash(sg), 28.0) * (0.6 + 0.4*sin(time*2.5 + hash(sg)*20.0)) * stars;
  col += vec3(st);
  gl_FragColor = vec4(col, 1.0);
}`;
function comp(t,s){ var sh=gl.createShader(t); gl.shaderSource(sh,s); gl.compileShader(sh); return sh; }
var pr = gl.createProgram(); gl.attachShader(pr,comp(gl.VERTEX_SHADER,vs)); gl.attachShader(pr,comp(gl.FRAGMENT_SHADER,fs)); gl.linkProgram(pr); gl.useProgram(pr);
var b = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER,b); gl.bufferData(gl.ARRAY_BUFFER,new Float32Array([-1,-1,1,-1,-1,1,1,1]),gl.STATIC_DRAW);
var l = gl.getAttribLocation(pr,'p'); gl.enableVertexAttribArray(l); gl.vertexAttribPointer(l,2,gl.FLOAT,false,0,0);
var uRes=gl.getUniformLocation(pr,'res'),uTime=gl.getUniformLocation(pr,'time'),uMouse=gl.getUniformLocation(pr,'mouse'),uC1=gl.getUniformLocation(pr,'c1'),uC2=gl.getUniformLocation(pr,'c2'),uStars=gl.getUniformLocation(pr,'stars'),uAud=gl.getUniformLocation(pr,'audio');
var h1C='',h2C='',r1=new Float32Array(3),r2=new Float32Array(3);
function h2r(h,o){ var n=parseInt((h||'#38bdf8').replace('#',''),16); o[0]=((n>>16)&255)/255; o[1]=((n>>8)&255)/255; o[2]=(n&255)/255; }
var simT = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  simT += (window.__aura.dt || 0.016) * (p.speed !== undefined ? p.speed : 0.7);
  gl.uniform2f(uRes, canvas.width, canvas.height);
  gl.uniform1f(uTime, simT);
  gl.uniform2f(uMouse, window.__aura.mouse.x, 1.0 - window.__aura.mouse.y);
  var s1 = p.nebColor1||'#0ea5e9', s2 = p.nebColor2||'#e0f2fe';
  if(s1!==h1C){ h1C=s1; h2r(s1,r1); } if(s2!==h2C){ h2C=s2; h2r(s2,r2); }
  gl.uniform3f(uC1, r1[0],r1[1],r1[2]);
  gl.uniform3f(uC2, r2[0],r2[1],r2[2]);
  gl.uniform1f(uStars, p.stars !== undefined ? p.stars : 1.2);
  gl.uniform1f(uAud, (window.__aura.audio && window.__aura.audio.bass) || 0);
  gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetCyberHorizonShaderHtml()
        {
            return @"<!DOCTYPE html><html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#02040a;display:block;}</style>" + CommonBridgeScript + @"
</head><body><canvas id='c'></canvas><script>
var canvas = document.getElementById('c');
var gl = canvas.getContext('webgl', { alpha: false, depth: false, stencil: false, antialias: false, preserveDrawingBuffer: false });
if(!gl){ window.__auraFallback('WebGL unavailable'); }
function resize(){ var dpr = Math.min(window.devicePixelRatio||1, (innerWidth > 1920 ? 1.0 : 1.25)); canvas.width = Math.floor(innerWidth*dpr); canvas.height = Math.floor(innerHeight*dpr); gl.viewport(0,0,canvas.width,canvas.height); }
addEventListener('resize', resize); resize();
var vs = 'attribute vec2 p; void main(){ gl_Position = vec4(p,0.0,1.0); }';
var fs = `precision highp float;
uniform vec2 res; uniform float time; uniform vec2 mouse; uniform vec3 cGrid; uniform vec3 cGlow; uniform float density; uniform float audio;
void main(){
  vec2 uv = (gl_FragCoord.xy - 0.5*res) / res.y;
  float hor = -0.02 + (mouse.y - 0.5) * 0.14;
  vec3 col = vec3(0.012, 0.02, 0.048);
  float horizonGlow = exp(-abs(uv.y - hor) * 14.0) * (0.75 + audio * 0.9);
  col += cGlow * horizonGlow * 0.65 + cGrid * exp(-abs(uv.y - hor) * 4.5) * 0.32;
  if(uv.y < hor){
    float d = max(0.015, hor - uv.y);
    float z = 0.45 / d + time * 1.4;
    float x = (uv.x + (mouse.x - 0.5) * 0.35) / d;
    vec2 g = abs(fract(vec2(x, z) * (density * 0.18) - 0.5) - 0.5);
    float line = max(smoothstep(0.06, 0.0, g.x), smoothstep(0.06, 0.0, g.y));
    float fade = smoothstep(0.015, 0.36, d);
    col += cGrid * line * fade * (0.85 + audio * 0.8);
  }
  gl_FragColor = vec4(col, 1.0);
}`;
function comp(t,s){ var sh=gl.createShader(t); gl.shaderSource(sh,s); gl.compileShader(sh); return sh; }
var pr = gl.createProgram(); gl.attachShader(pr,comp(gl.VERTEX_SHADER,vs)); gl.attachShader(pr,comp(gl.FRAGMENT_SHADER,fs)); gl.linkProgram(pr); gl.useProgram(pr);
var b = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER,b); gl.bufferData(gl.ARRAY_BUFFER,new Float32Array([-1,-1,1,-1,-1,1,1,1]),gl.STATIC_DRAW);
var l = gl.getAttribLocation(pr,'p'); gl.enableVertexAttribArray(l); gl.vertexAttribPointer(l,2,gl.FLOAT,false,0,0);
var uRes=gl.getUniformLocation(pr,'res'),uTime=gl.getUniformLocation(pr,'time'),uMouse=gl.getUniformLocation(pr,'mouse'),uGrid=gl.getUniformLocation(pr,'cGrid'),uGlow=gl.getUniformLocation(pr,'cGlow'),uDens=gl.getUniformLocation(pr,'density'),uAud=gl.getUniformLocation(pr,'audio');
var h1C='',h2C='',r1=new Float32Array(3),r2=new Float32Array(3);
function h2r(h,o){ var n=parseInt((h||'#38bdf8').replace('#',''),16); o[0]=((n>>16)&255)/255; o[1]=((n>>8)&255)/255; o[2]=(n&255)/255; }
var simT = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  simT += (window.__aura.dt || 0.016) * (p.speed !== undefined ? p.speed : 1.2);
  gl.uniform2f(uRes, canvas.width, canvas.height);
  gl.uniform1f(uTime, simT);
  gl.uniform2f(uMouse, window.__aura.mouse.x, 1.0 - window.__aura.mouse.y);
  var s1 = p.gridColor||'#38bdf8', s2 = p.glowColor||'#e0f2fe';
  if(s1!==h1C){ h1C=s1; h2r(s1,r1); } if(s2!==h2C){ h2C=s2; h2r(s2,r2); }
  gl.uniform3f(uGrid, r1[0],r1[1],r1[2]);
  gl.uniform3f(uGlow, r2[0],r2[1],r2[2]);
  gl.uniform1f(uDens, p.density !== undefined ? p.density : 9.0);
  gl.uniform1f(uAud, (window.__aura.audio && window.__aura.audio.bass) || 0);
  gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetDnaHelixHtml()
        {
            return @"<!DOCTYPE html><html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#02040a;display:block;}</style>" + CommonBridgeScript + @"
</head><body><canvas id='c'></canvas><script>
var c = document.getElementById('c'), ctx = c.getContext('2d', { alpha: false });
var W = 0, H = 0, MAXN = 72;
var dX = new Float32Array(MAXN), dY1 = new Float32Array(MAXN), dZ1 = new Float32Array(MAXN), dY2 = new Float32Array(MAXN), dZ2 = new Float32Array(MAXN);
var bgGrad = null;
function resize(){
  var dpr = Math.min(window.devicePixelRatio || 1, 1.5);
  W = innerWidth; H = innerHeight;
  c.width = Math.floor(W * dpr); c.height = Math.floor(H * dpr);
  ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
  bgGrad = ctx.createRadialGradient(W*0.5, H*0.5, 40, W*0.5, H*0.5, Math.max(W,H)*0.7);
  bgGrad.addColorStop(0, '#09162e'); bgGrad.addColorStop(1, '#02040a');
}
addEventListener('resize', resize); resize();
var simT = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  var dt = window.__aura.dt || 0.016;
  simT += dt * (p.speed !== undefined ? p.speed : 1.0) * 1.4;
  var n = Math.max(18, Math.min(MAXN, Math.floor(p.nodes !== undefined ? p.nodes : 42)));
  var c1 = p.strand1 || '#38bdf8', c2 = p.strand2 || '#e0f2fe';
  var bass = (window.__aura.audio && window.__aura.audio.bass) || 0;
  var tilt = (window.__aura.mouse.y - 0.5) * 0.45;
  var shiftX = (window.__aura.mouse.x - 0.5) * 90;

  ctx.fillStyle = bgGrad; ctx.fillRect(0, 0, W, H);

  var amp = Math.min(W, H) * (0.14 + bass * 0.05);
  var invNm1 = 1 / (n - 1);
  for(var i=0;i<n;i++){
    var f = i * invNm1;
    var ang = f * 14.137167 + simT;
    var sA = Math.sin(ang), cA = Math.cos(ang);
    var y0 = H * 0.5 + (f - 0.5) * H * tilt;
    dX[i] = W * (0.06 + f * 0.88) + shiftX * (f - 0.5);
    dY1[i] = y0 + sA * amp; dZ1[i] = cA;
    dY2[i] = y0 - sA * amp; dZ2[i] = -cA;
  }
  ctx.lineWidth = 1.4;
  ctx.strokeStyle = '#94d2ff';
  for(var j=0;j<n;j++){
    ctx.globalAlpha = 0.14 + (1 - Math.abs(dZ1[j])) * 0.22;
    ctx.beginPath(); ctx.moveTo(dX[j], dY1[j]); ctx.lineTo(dX[j], dY2[j]); ctx.stroke();
  }
  var rScale = 1 + bass * 0.35;
  ctx.fillStyle = c1;
  for(var k=0;k<n;k++){
    var r1 = Math.max(2, (4.8 + dZ1[k] * 3.0) * rScale);
    ctx.globalAlpha = 0.35 + (dZ1[k] + 1) * 0.32;
    ctx.beginPath(); ctx.arc(dX[k], dY1[k], r1, 0, 6.2831853); ctx.fill();
  }
  ctx.fillStyle = c2;
  for(var k=0;k<n;k++){
    var r2 = Math.max(2, (4.8 + dZ2[k] * 3.0) * rScale);
    ctx.globalAlpha = 0.35 + (dZ2[k] + 1) * 0.32;
    ctx.beginPath(); ctx.arc(dX[k], dY2[k], r2, 0, 6.2831853); ctx.fill();
  }
  ctx.globalAlpha = 1;
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetQuantumWavesShaderHtml()
        {
            return @"<!DOCTYPE html><html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#02040a;display:block;}</style>" + CommonBridgeScript + @"
</head><body><canvas id='c'></canvas><script>
var canvas = document.getElementById('c');
var gl = canvas.getContext('webgl', { alpha: false, depth: false, stencil: false, antialias: false, preserveDrawingBuffer: false });
if(!gl){ window.__auraFallback('WebGL unavailable'); }
function resize(){ var dpr = Math.min(window.devicePixelRatio||1, (innerWidth > 1920 ? 1.0 : 1.25)); canvas.width = Math.floor(innerWidth*dpr); canvas.height = Math.floor(innerHeight*dpr); gl.viewport(0,0,canvas.width,canvas.height); }
addEventListener('resize', resize); resize();
var vs = 'attribute vec2 p; void main(){ gl_Position = vec4(p,0.0,1.0); }';
var fs = `precision highp float;
uniform vec2 res; uniform float time; uniform vec2 mouse; uniform vec3 cWave; uniform vec3 cPeak; uniform float freq; uniform float audio;
void main(){
  vec2 uv = (gl_FragCoord.xy - 0.5*res) / res.y;
  vec2 s1 = vec2(cos(time*0.45)*0.36, sin(time*0.35)*0.22);
  vec2 s2 = vec2(-cos(time*0.38)*0.36, -sin(time*0.48)*0.22);
  vec2 s3 = (mouse - 0.5) * vec2(res.x/res.y, 1.0);
  float d1 = length(uv - s1), d2 = length(uv - s2), d3 = length(uv - s3);
  float w = sin(d1*freq - time*3.2)*exp(-d1*1.3) + sin(d2*freq - time*2.9)*exp(-d2*1.3) + sin(d3*(freq*1.15) - time*4.0)*exp(-d3*1.9)*(0.9 + audio*0.8);
  float intensity = smoothstep(-0.2, 1.55, w);
  float ridge = pow(max(0.0, w * 0.55), 3.0);
  vec3 col = vec3(0.012, 0.022, 0.052) + cWave * intensity * (0.55 + audio*0.4) + cPeak * ridge * 0.72;
  gl_FragColor = vec4(col, 1.0);
}`;
function comp(t,s){ var sh=gl.createShader(t); gl.shaderSource(sh,s); gl.compileShader(sh); return sh; }
var pr = gl.createProgram(); gl.attachShader(pr,comp(gl.VERTEX_SHADER,vs)); gl.attachShader(pr,comp(gl.FRAGMENT_SHADER,fs)); gl.linkProgram(pr); gl.useProgram(pr);
var b = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER,b); gl.bufferData(gl.ARRAY_BUFFER,new Float32Array([-1,-1,1,-1,-1,1,1,1]),gl.STATIC_DRAW);
var l = gl.getAttribLocation(pr,'p'); gl.enableVertexAttribArray(l); gl.vertexAttribPointer(l,2,gl.FLOAT,false,0,0);
var uRes=gl.getUniformLocation(pr,'res'),uTime=gl.getUniformLocation(pr,'time'),uMouse=gl.getUniformLocation(pr,'mouse'),uWave=gl.getUniformLocation(pr,'cWave'),uPeak=gl.getUniformLocation(pr,'cPeak'),uFreq=gl.getUniformLocation(pr,'freq'),uAud=gl.getUniformLocation(pr,'audio');
var h1C='',h2C='',r1=new Float32Array(3),r2=new Float32Array(3);
function h2r(h,o){ var n=parseInt((h||'#38bdf8').replace('#',''),16); o[0]=((n>>16)&255)/255; o[1]=((n>>8)&255)/255; o[2]=(n&255)/255; }
var simT = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  simT += (window.__aura.dt || 0.016) * (p.speed !== undefined ? p.speed : 1.1);
  gl.uniform2f(uRes, canvas.width, canvas.height);
  gl.uniform1f(uTime, simT);
  gl.uniform2f(uMouse, window.__aura.mouse.x, 1.0 - window.__aura.mouse.y);
  var s1 = p.waveColor||'#38bdf8', s2 = p.peakColor||'#e0f2fe';
  if(s1!==h1C){ h1C=s1; h2r(s1,r1); } if(s2!==h2C){ h2C=s2; h2r(s2,r2); }
  gl.uniform3f(uWave, r1[0],r1[1],r1[2]);
  gl.uniform3f(uPeak, r2[0],r2[1],r2[2]);
  gl.uniform1f(uFreq, p.freq !== undefined ? p.freq : 26.0);
  gl.uniform1f(uAud, (window.__aura.audio && window.__aura.audio.bass) || 0);
  gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetCyberCityHtml()
        {
            return @"<!DOCTYPE html><html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#02050d;display:block;}</style>" + CommonBridgeScript + @"
</head><body><canvas id='c'></canvas><script>
var c = document.getElementById('c'), ctx = c.getContext('2d');
var W = 0, H = 0, layers = [], drones = [];
function build(){
  W = c.width = innerWidth; H = c.height = innerHeight;
  layers = [];
  for(var L=0;L<3;L++){
    var blds = [], x = -120;
    while(x < W + 160){
      var bw = 44 + Math.random()*(70 + L*24);
      var bh = H*(0.16 + L*0.09 + Math.random()*(0.24 - L*0.04));
      var wins = [];
      for(var wy=14;wy<bh-20;wy+=16){
        for(var wx=8;wx<bw-12;wx+=14){
          if(Math.random()>0.58) wins.push({x:wx,y:wy,a:0.15+Math.random()*0.6});
        }
      }
      blds.push({x:x,w:bw,h:bh,wins:wins,spire:Math.random()>0.7});
      x += bw - 6 + Math.random()*14;
    }
    layers.push(blds);
  }
  drones = [];
  for(var d=0;d<24;d++){
    drones.push({x:Math.random()*W, y:H*(0.18+Math.random()*0.52), vx:(Math.random()>0.5?1:-1)*(1.4+Math.random()*3.2), len:28+Math.random()*58, a:0.25+Math.random()*0.55});
  }
}
addEventListener('resize', build); build();
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  var dt = (window.__aura.dt || 0.016) * 60;
  var spd = p.speed !== undefined ? p.speed : 1.0;
  var px = p.parallax !== undefined ? p.parallax : 32;
  var neon = p.neonColor || '#38bdf8';
  var bass = (window.__aura.audio && window.__aura.audio.bass) || 0;
  var mx = (window.__aura.mouse.x - 0.5) * px;
  var my = (window.__aura.mouse.y - 0.5) * (px * 0.45);

  var sky = ctx.createLinearGradient(0, 0, 0, H);
  sky.addColorStop(0, '#02040b'); sky.addColorStop(0.65, '#07142b'); sky.addColorStop(1, '#0b2242');
  ctx.fillStyle = sky; ctx.fillRect(0, 0, W, H);

  var moon = ctx.createRadialGradient(W*0.72 - mx*0.2, H*0.24 - my*0.2, 8, W*0.72 - mx*0.2, H*0.24 - my*0.2, 160 + bass*45);
  moon.addColorStop(0, neon + '55'); moon.addColorStop(1, 'transparent');
  ctx.fillStyle = moon; ctx.fillRect(0, 0, W, H);

  for(var L=0;L<3;L++){
    var depth = (L + 1) * 0.45;
    var fill = L===0 ? '#050b18' : (L===1 ? '#030812' : '#02050c');
    var blds = layers[L];
    for(var i=0;i<blds.length;i++){
      var b = blds[i];
      var bx = b.x - mx * depth, by = H - b.h - my * depth * 0.5;
      ctx.fillStyle = fill;
      ctx.fillRect(bx, by, b.w, b.h + 80);
      if(b.spire){ ctx.fillRect(bx + b.w*0.48, by - 26, 2, 26); }
      for(var w=0;w<b.wins.length;w++){
        var wn = b.wins[w];
        ctx.fillStyle = neon;
        ctx.globalAlpha = wn.a * (0.45 + L*0.25 + bass*0.3);
        ctx.fillRect(bx + wn.x, by + wn.y, 6, 8);
      }
      ctx.globalAlpha = 1;
    }
  }
  for(var d=0;d<drones.length;d++){
    var dr = drones[d];
    dr.x += dr.vx * spd * dt;
    if(dr.x > W + 100) dr.x = -100;
    if(dr.x < -100) dr.x = W + 100;
    var g = ctx.createLinearGradient(dr.x, dr.y, dr.x - Math.sign(dr.vx)*dr.len, dr.y);
    g.addColorStop(0, '#e0f2fe'); g.addColorStop(0.3, neon); g.addColorStop(1, 'transparent');
    ctx.strokeStyle = g; ctx.lineWidth = 2; ctx.globalAlpha = dr.a;
    ctx.beginPath(); ctx.moveTo(dr.x, dr.y); ctx.lineTo(dr.x - Math.sign(dr.vx)*dr.len, dr.y); ctx.stroke();
  }
  ctx.globalAlpha = 1;
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetNeuralConstellationHtml()
        {
            return @"<!DOCTYPE html><html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#02040a;display:block;}</style>" + CommonBridgeScript + @"
</head><body><canvas id='c'></canvas><script>
var c = document.getElementById('c'), ctx = c.getContext('2d', { alpha: false });
var W = 0, H = 0, MAXN = 150;
var nx = new Float32Array(MAXN), ny = new Float32Array(MAXN), nvx = new Float32Array(MAXN), nvy = new Float32Array(MAXN), nr = new Float32Array(MAXN);
var bgGrad = null;
function init(){
  var dpr = Math.min(window.devicePixelRatio || 1, 1.5);
  W = innerWidth; H = innerHeight;
  c.width = Math.floor(W * dpr); c.height = Math.floor(H * dpr);
  ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
  bgGrad = ctx.createRadialGradient(W*0.5, H*0.5, 20, W*0.5, H*0.5, Math.max(W,H)*0.75);
  bgGrad.addColorStop(0, '#0a1932'); bgGrad.addColorStop(1, '#02040a');
  for(var i=0;i<MAXN;i++){
    nx[i]=Math.random()*W; ny[i]=Math.random()*H;
    nvx[i]=(Math.random()-0.5)*1.1; nvy[i]=(Math.random()-0.5)*1.1;
    nr[i]=1.6+Math.random()*2.2;
  }
}
addEventListener('resize', init); init();
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  var dt = (window.__aura.dt || 0.016) * 60;
  var cnt = Math.min(MAXN, Math.max(30, Math.floor(p.count !== undefined ? p.count : 85)));
  var spd = p.speed !== undefined ? p.speed : 0.9;
  var nCol = p.nodeColor || '#e0f2fe', lCol = p.linkColor || '#38bdf8';
  var bass = (window.__aura.audio && window.__aura.audio.bass) || 0;
  var mx = window.__aura.mouse.x * W, my = window.__aura.mouse.y * H;

  ctx.fillStyle = bgGrad; ctx.fillRect(0, 0, W, H);

  var maxDist = 155 + bass * 45, maxDist2 = maxDist * maxDist, invMax = 1 / maxDist;
  var step = spd * dt;
  for(var i=0;i<cnt;i++){
    var x = nx[i] + nvx[i] * step, y = ny[i] + nvy[i] * step;
    if(x < 0 || x > W) { nvx[i] *= -1; x = x < 0 ? 0 : W; }
    if(y < 0 || y > H) { nvy[i] *= -1; y = y < 0 ? 0 : H; }
    var dxm = mx - x, dym = my - y, md2 = dxm * dxm + dym * dym;
    if(md2 < 48400 && md2 > 100){
      x += dxm * 0.004 * dt; y += dym * 0.004 * dt;
    }
    nx[i] = x; ny[i] = y;
  }
  ctx.lineWidth = 1.1;
  var linkMul = 0.38 + bass * 0.45;
  ctx.strokeStyle = lCol;
  for(var i=0;i<cnt;i++){
    var ax = nx[i], ay = ny[i];
    for(var j=i+1;j<cnt;j++){
      var dx = ax - nx[j], dy = ay - ny[j], d2 = dx * dx + dy * dy;
      if(d2 < maxDist2){
        ctx.globalAlpha = (1 - Math.sqrt(d2) * invMax) * linkMul;
        ctx.beginPath(); ctx.moveTo(ax, ay); ctx.lineTo(nx[j], ny[j]); ctx.stroke();
      }
    }
  }
  ctx.strokeStyle = nCol;
  for(var i=0;i<cnt;i++){
    var dx2 = nx[i] - mx, dy2 = ny[i] - my, dm2 = dx2 * dx2 + dy2 * dy2;
    if(dm2 < 44100){
      ctx.globalAlpha = (1 - Math.sqrt(dm2) / 210) * 0.65;
      ctx.beginPath(); ctx.moveTo(nx[i], ny[i]); ctx.lineTo(mx, my); ctx.stroke();
    }
  }
  ctx.globalAlpha = 1;
  ctx.fillStyle = nCol;
  var rMul = 1 + bass * 0.4;
  ctx.beginPath();
  for(var k=0;k<cnt;k++){
    var rad = nr[k] * rMul;
    ctx.moveTo(nx[k] + rad, ny[k]);
    ctx.arc(nx[k], ny[k], rad, 0, 6.2831853);
  }
  ctx.fill();
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetGlacialCrystalShaderHtml()
        {
            return @"<!DOCTYPE html><html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#02040a;display:block;}</style>" + CommonBridgeScript + @"
</head><body><canvas id='c'></canvas><script>
var canvas = document.getElementById('c');
var gl = canvas.getContext('webgl', { alpha: false, depth: false, stencil: false, antialias: false, preserveDrawingBuffer: false });
if(!gl){ window.__auraFallback('WebGL unavailable'); }
function resize(){ var dpr = Math.min(window.devicePixelRatio||1, (innerWidth > 1920 ? 1.0 : 1.25)); canvas.width = Math.floor(innerWidth*dpr); canvas.height = Math.floor(innerHeight*dpr); gl.viewport(0,0,canvas.width,canvas.height); }
addEventListener('resize', resize); resize();
var vs = 'attribute vec2 p; void main(){ gl_Position = vec4(p,0.0,1.0); }';
var fs = `precision highp float;
uniform vec2 res; uniform float time; uniform vec2 mouse; uniform vec3 cPrism; uniform vec3 cEdge; uniform float scale; uniform float audio;
vec2 hash2(vec2 p){ p = vec2(dot(p,vec2(127.1,311.7)), dot(p,vec2(269.5,183.3))); return fract(sin(p)*43758.5453); }
void main(){
  vec2 uv = (gl_FragCoord.xy - 0.5*res) / res.y;
  vec2 m = (mouse - 0.5) * 0.5;
  vec2 p = (uv + m*0.35) * scale;
  vec2 n = floor(p), f = fract(p);
  float md = 8.0, md2 = 8.0;
  for(int j=-1;j<=1;j++){
    for(int i=-1;i<=1;i++){
      vec2 g = vec2(float(i), float(j));
      vec2 o = hash2(n + g);
      o = 0.5 + 0.42 * sin(time * 0.75 + 6.2831 * o);
      vec2 r = g + o - f;
      float d = dot(r, r);
      if(d < md){ md2 = md; md = d; }
      else if(d < md2){ md2 = d; }
    }
  }
  float edge = smoothstep(0.08, 0.0, sqrt(md2) - sqrt(md));
  float facet = smoothstep(0.0, 1.1, sqrt(md));
  float spec = pow(max(0.0, 1.0 - length(uv - m)), 2.6) * (0.6 + audio * 0.9);
  vec3 col = vec3(0.015, 0.028, 0.062) + cPrism * (facet * 0.45 + spec * 0.55) + cEdge * edge * (0.72 + audio * 0.6);
  gl_FragColor = vec4(col, 1.0);
}`;
function comp(t,s){ var sh=gl.createShader(t); gl.shaderSource(sh,s); gl.compileShader(sh); return sh; }
var pr = gl.createProgram(); gl.attachShader(pr,comp(gl.VERTEX_SHADER,vs)); gl.attachShader(pr,comp(gl.FRAGMENT_SHADER,fs)); gl.linkProgram(pr); gl.useProgram(pr);
var b = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER,b); gl.bufferData(gl.ARRAY_BUFFER,new Float32Array([-1,-1,1,-1,-1,1,1,1]),gl.STATIC_DRAW);
var l = gl.getAttribLocation(pr,'p'); gl.enableVertexAttribArray(l); gl.vertexAttribPointer(l,2,gl.FLOAT,false,0,0);
var uRes=gl.getUniformLocation(pr,'res'),uTime=gl.getUniformLocation(pr,'time'),uMouse=gl.getUniformLocation(pr,'mouse'),uPrism=gl.getUniformLocation(pr,'cPrism'),uEdge=gl.getUniformLocation(pr,'cEdge'),uScale=gl.getUniformLocation(pr,'scale'),uAud=gl.getUniformLocation(pr,'audio');
var h1C='',h2C='',r1=new Float32Array(3),r2=new Float32Array(3);
function h2r(h,o){ var n=parseInt((h||'#38bdf8').replace('#',''),16); o[0]=((n>>16)&255)/255; o[1]=((n>>8)&255)/255; o[2]=(n&255)/255; }
var simT = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  simT += (window.__aura.dt || 0.016) * (p.speed !== undefined ? p.speed : 0.8);
  gl.uniform2f(uRes, canvas.width, canvas.height);
  gl.uniform1f(uTime, simT);
  gl.uniform2f(uMouse, window.__aura.mouse.x, 1.0 - window.__aura.mouse.y);
  var s1 = p.prismColor||'#38bdf8', s2 = p.edgeColor||'#e0f2fe';
  if(s1!==h1C){ h1C=s1; h2r(s1,r1); } if(s2!==h2C){ h2C=s2; h2r(s2,r2); }
  gl.uniform3f(uPrism, r1[0],r1[1],r1[2]);
  gl.uniform3f(uEdge, r2[0],r2[1],r2[2]);
  gl.uniform1f(uScale, p.scale !== undefined ? p.scale : 4.5);
  gl.uniform1f(uAud, (window.__aura.audio && window.__aura.audio.bass) || 0);
  gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetSnowfallSerenityHtml()
        {
            return @"<!DOCTYPE html><html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#02050d;display:block;}</style>" + CommonBridgeScript + @"
</head><body><canvas id='c'></canvas><script>
var c = document.getElementById('c'), ctx = c.getContext('2d', { alpha: false });
var W = 0, H = 0, MAXF = 340;
var fx = new Float32Array(MAXF), fy = new Float32Array(MAXF), fz = new Float32Array(MAXF), fr = new Float32Array(MAXF), fph = new Float32Array(MAXF), fpal = new Uint8Array(MAXF);
var SNOW_PAL = [];
for (var pIdx = 0; pIdx < 16; pIdx++) SNOW_PAL.push('rgba(224,242,254,' + (0.2 + (pIdx / 15) * 0.65).toFixed(2) + ')');
var bgGrad = null, auraGrad = null, auraKey = '';
function init(){
  var dpr = Math.min(window.devicePixelRatio || 1, 1.5);
  W = innerWidth; H = innerHeight;
  c.width = Math.floor(W * dpr); c.height = Math.floor(H * dpr);
  ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
  bgGrad = ctx.createLinearGradient(0, 0, 0, H);
  bgGrad.addColorStop(0, '#02040a'); bgGrad.addColorStop(0.6, '#071326'); bgGrad.addColorStop(1, '#0b1e38');
  auraKey = '';
  for(var i=0;i<MAXF;i++){
    var z = 0.25 + Math.random()*0.95;
    fx[i]=Math.random()*W; fy[i]=Math.random()*H; fz[i]=z; fr[i]=z*3.1; fph[i]=Math.random()*6.2831853;
    fpal[i] = Math.min(15, Math.max(0, Math.floor(((z - 0.25) / 0.95) * 15)));
  }
}
addEventListener('resize', init); init();
var t = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  var dt = (window.__aura.dt || 0.016) * 60;
  var spd = p.speed !== undefined ? p.speed : 0.9;
  var cnt = Math.min(MAXF, Math.max(60, Math.floor(p.count !== undefined ? p.count : 180)));
  var gCol = p.glowColor || '#38bdf8';
  var bass = (window.__aura.audio && window.__aura.audio.bass) || 0;
  var wind = (window.__aura.mouse.x - 0.5) * 3.2;
  t += (window.__aura.dt || 0.016);

  ctx.fillStyle = bgGrad; ctx.fillRect(0, 0, W, H);
  var ak = gCol + '|' + W + '|' + H;
  if (ak !== auraKey) {
    auraKey = ak;
    auraGrad = ctx.createRadialGradient(W*0.5, H*0.28, 20, W*0.5, H*0.35, Math.max(W,H)*0.55);
    auraGrad.addColorStop(0, gCol + '36'); auraGrad.addColorStop(1, 'transparent');
  }
  ctx.fillStyle = auraGrad; ctx.fillRect(0, 0, W, H);

  var yMul = spd * dt * (1 + bass*0.35);
  var t12 = t * 1.2;
  for(var i=0;i<cnt;i++){
    var z = fz[i];
    var y = fy[i] + (0.55 + z * 1.45) * yMul;
    var x = fx[i] + (wind * z + Math.sin(t12 + fph[i])*0.45) * dt;
    if(y > H + 12){ y = -12; x = Math.random()*W; }
    if(x > W + 12) x = -12;
    else if(x < -12) x = W + 12;
    fx[i] = x; fy[i] = y;
    ctx.fillStyle = SNOW_PAL[fpal[i]];
    ctx.beginPath(); ctx.arc(x, y, fr[i], 0, 6.2831853); ctx.fill();
  }
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetOrbitalRingsHtml()
        {
            return @"<!DOCTYPE html><html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#02040a;display:block;}</style>" + CommonBridgeScript + @"
</head><body><canvas id='c'></canvas><script>
var c = document.getElementById('c'), ctx = c.getContext('2d');
var W = 0, H = 0;
function resize(){ W = c.width = innerWidth; H = c.height = innerHeight; }
addEventListener('resize', resize); resize();
var simT = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  simT += (window.__aura.dt || 0.016) * (p.speed !== undefined ? p.speed : 1.0);
  var rCol = p.ringColor || '#38bdf8', cCol = p.coreColor || '#e0f2fe';
  var num = Math.max(3, Math.min(12, Math.floor(p.rings !== undefined ? p.rings : 7)));
  var bass = (window.__aura.audio && window.__aura.audio.bass) || 0;
  var cx = W*0.5 + (window.__aura.mouse.x - 0.5)*70;
  var cy = H*0.5 + (window.__aura.mouse.y - 0.5)*50;

  ctx.fillStyle = '#02040a'; ctx.fillRect(0, 0, W, H);
  var coreG = ctx.createRadialGradient(cx, cy, 4, cx, cy, 120 + bass*95);
  coreG.addColorStop(0, cCol + 'cc'); coreG.addColorStop(0.35, rCol + '44'); coreG.addColorStop(1, 'transparent');
  ctx.fillStyle = coreG; ctx.beginPath(); ctx.arc(cx, cy, 120 + bass*95, 0, Math.PI*2); ctx.fill();

  var base = Math.min(W, H) * 0.14;
  ctx.save();
  ctx.translate(cx, cy);
  ctx.shadowColor = rCol; ctx.shadowBlur = 16;
  for(var i=0;i<num;i++){
    var r = base + i * (Math.min(W,H)*0.036) + bass * 22;
    var rot = simT * (i%2===0 ? 0.55 : -0.45) + i * 0.7;
    var tilt = 0.32 + Math.sin(simT*0.7 + i) * 0.35;
    ctx.save();
    ctx.rotate(rot);
    ctx.scale(1, Math.max(0.18, Math.abs(tilt)));
    ctx.strokeStyle = i%2===0 ? rCol : cCol;
    ctx.globalAlpha = 0.32 + (1 - i/num)*0.55;
    ctx.lineWidth = 2.2;
    ctx.beginPath(); ctx.arc(0, 0, r, 0, Math.PI*2); ctx.stroke();
    ctx.restore();
  }
  ctx.restore();
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetWormholeShaderHtml()
        {
            return @"<!DOCTYPE html><html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#02040a;display:block;}</style>" + CommonBridgeScript + @"
</head><body><canvas id='c'></canvas><script>
var canvas = document.getElementById('c');
var gl = canvas.getContext('webgl', { alpha: false, depth: false, stencil: false, antialias: false, preserveDrawingBuffer: false });
if(!gl){ window.__auraFallback('WebGL unavailable'); }
function resize(){ var dpr = Math.min(window.devicePixelRatio||1, (innerWidth > 1920 ? 1.0 : 1.25)); canvas.width = Math.floor(innerWidth*dpr); canvas.height = Math.floor(innerHeight*dpr); gl.viewport(0,0,canvas.width,canvas.height); }
addEventListener('resize', resize); resize();
var vs = 'attribute vec2 p; void main(){ gl_Position = vec4(p,0.0,1.0); }';
var fs = `precision highp float;
uniform vec2 res; uniform float time; uniform vec2 mouse; uniform vec3 cTun; uniform vec3 cCore; uniform float twist; uniform float audio;
float hash(vec2 p){ return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453); }
float noise(vec2 p){ vec2 i=floor(p), f=fract(p); f=f*f*(3.0-2.0*f); return mix(mix(hash(i),hash(i+vec2(1.0,0.0)),f.x), mix(hash(i+vec2(0.0,1.0)),hash(i+vec2(1.0,1.0)),f.x), f.y); }
void main(){
  vec2 uv = (gl_FragCoord.xy - 0.5*res) / res.y;
  uv -= (mouse - 0.5) * 0.28;
  float r = max(0.02, length(uv));
  float a = atan(uv.y, uv.x);
  float depth = 0.55 / r + time * (1.3 + audio * 1.1);
  float angle = a * 2.5 + depth * 0.35 * twist;
  float n1 = noise(vec2(angle * 2.2, depth * 1.4));
  float n2 = noise(vec2(angle * 4.5 - time * 0.4, depth * 2.8));
  float streaks = pow(n1 * 0.65 + n2 * 0.35, 2.2) * smoothstep(0.03, 0.25, r);
  float center = exp(-r * 6.5) * (0.9 + audio * 1.1);
  vec3 col = vec3(0.01, 0.018, 0.045) + cTun * streaks * (1.25 + audio * 0.7) + cCore * center;
  gl_FragColor = vec4(col, 1.0);
}`;
function comp(t,s){ var sh=gl.createShader(t); gl.shaderSource(sh,s); gl.compileShader(sh); return sh; }
var pr = gl.createProgram(); gl.attachShader(pr,comp(gl.VERTEX_SHADER,vs)); gl.attachShader(pr,comp(gl.FRAGMENT_SHADER,fs)); gl.linkProgram(pr); gl.useProgram(pr);
var b = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER,b); gl.bufferData(gl.ARRAY_BUFFER,new Float32Array([-1,-1,1,-1,-1,1,1,1]),gl.STATIC_DRAW);
var l = gl.getAttribLocation(pr,'p'); gl.enableVertexAttribArray(l); gl.vertexAttribPointer(l,2,gl.FLOAT,false,0,0);
var uRes=gl.getUniformLocation(pr,'res'),uTime=gl.getUniformLocation(pr,'time'),uMouse=gl.getUniformLocation(pr,'mouse'),uTun=gl.getUniformLocation(pr,'cTun'),uCore=gl.getUniformLocation(pr,'cCore'),uTwist=gl.getUniformLocation(pr,'twist'),uAud=gl.getUniformLocation(pr,'audio');
var h1C='',h2C='',r1=new Float32Array(3),r2=new Float32Array(3);
function h2r(h,o){ var n=parseInt((h||'#38bdf8').replace('#',''),16); o[0]=((n>>16)&255)/255; o[1]=((n>>8)&255)/255; o[2]=(n&255)/255; }
var simT = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  simT += (window.__aura.dt || 0.016) * (p.speed !== undefined ? p.speed : 1.1);
  gl.uniform2f(uRes, canvas.width, canvas.height);
  gl.uniform1f(uTime, simT);
  gl.uniform2f(uMouse, window.__aura.mouse.x, 1.0 - window.__aura.mouse.y);
  var s1 = p.tunnelColor||'#38bdf8', s2 = p.coreGlow||'#e0f2fe';
  if(s1!==h1C){ h1C=s1; h2r(s1,r1); } if(s2!==h2C){ h2C=s2; h2r(s2,r2); }
  gl.uniform3f(uTun, r1[0],r1[1],r1[2]);
  gl.uniform3f(uCore, r2[0],r2[1],r2[2]);
  gl.uniform1f(uTwist, p.twist !== undefined ? p.twist : 1.2);
  gl.uniform1f(uAud, (window.__aura.audio && window.__aura.audio.bass) || 0);
  gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetBiolumWavesShaderHtml()
        {
            return @"<!DOCTYPE html><html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#02050d;display:block;}</style>" + CommonBridgeScript + @"
</head><body><canvas id='c'></canvas><script>
var canvas = document.getElementById('c');
var gl = canvas.getContext('webgl', { alpha: false, depth: false, stencil: false, antialias: false, preserveDrawingBuffer: false });
if(!gl){ window.__auraFallback('WebGL unavailable'); }
function resize(){ var dpr = Math.min(window.devicePixelRatio||1, (innerWidth > 1920 ? 1.0 : 1.25)); canvas.width = Math.floor(innerWidth*dpr); canvas.height = Math.floor(innerHeight*dpr); gl.viewport(0,0,canvas.width,canvas.height); }
addEventListener('resize', resize); resize();
var vs = 'attribute vec2 p; void main(){ gl_Position = vec4(p,0.0,1.0); }';
var fs = `precision highp float;
uniform vec2 res; uniform float time; uniform vec2 mouse; uniform vec3 cGlow; uniform vec3 cFoam; uniform float audio;
void main(){
  vec2 uv = gl_FragCoord.xy / res;
  vec2 p = (gl_FragCoord.xy - 0.5*res) / res.y;
  vec2 m = (mouse - 0.5) * vec2(res.x/res.y, 1.0);
  float glow = 0.0;
  for(int ii=1;ii<=6;ii++){
    float i = float(ii);
    float w = sin(p.x * (2.5 + i*0.8) + time * (0.6 + i*0.18) + sin(p.y*2.0 + time*0.4)*0.6) * (0.08 + i*0.015);
    float d = abs(p.y + 0.25 - i*0.09 - w);
    glow += 0.008 / (d + 0.012) * (0.45 + 0.55*sin(p.x*3.0 + time + i));
  }
  float mGlow = exp(-length(p - m) * 4.5) * (0.55 + audio * 0.85);
  vec3 col = vec3(0.01, 0.022, 0.052) + cGlow * (glow * 0.28 + mGlow * 0.65) + cFoam * pow(clamp(glow*0.16, 0.0, 1.0), 2.5);
  gl_FragColor = vec4(col, 1.0);
}`;
function comp(t,s){ var sh=gl.createShader(t); gl.shaderSource(sh,s); gl.compileShader(sh); return sh; }
var pr = gl.createProgram(); gl.attachShader(pr,comp(gl.VERTEX_SHADER,vs)); gl.attachShader(pr,comp(gl.FRAGMENT_SHADER,fs)); gl.linkProgram(pr); gl.useProgram(pr);
var b = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER,b); gl.bufferData(gl.ARRAY_BUFFER,new Float32Array([-1,-1,1,-1,-1,1,1,1]),gl.STATIC_DRAW);
var l = gl.getAttribLocation(pr,'p'); gl.enableVertexAttribArray(l); gl.vertexAttribPointer(l,2,gl.FLOAT,false,0,0);
var uRes=gl.getUniformLocation(pr,'res'),uTime=gl.getUniformLocation(pr,'time'),uMouse=gl.getUniformLocation(pr,'mouse'),uGlow=gl.getUniformLocation(pr,'cGlow'),uFoam=gl.getUniformLocation(pr,'cFoam'),uAud=gl.getUniformLocation(pr,'audio');
var h1C='',h2C='',r1=new Float32Array(3),r2=new Float32Array(3);
function h2r(h,o){ var n=parseInt((h||'#38bdf8').replace('#',''),16); o[0]=((n>>16)&255)/255; o[1]=((n>>8)&255)/255; o[2]=(n&255)/255; }
var simT = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  simT += (window.__aura.dt || 0.016) * (p.speed !== undefined ? p.speed : 0.85);
  gl.uniform2f(uRes, canvas.width, canvas.height);
  gl.uniform1f(uTime, simT);
  gl.uniform2f(uMouse, window.__aura.mouse.x, 1.0 - window.__aura.mouse.y);
  var s1 = p.glowColor||'#38bdf8', s2 = p.foamColor||'#e0f2fe';
  if(s1!==h1C){ h1C=s1; h2r(s1,r1); } if(s2!==h2C){ h2C=s2; h2r(s2,r2); }
  gl.uniform3f(uGlow, r1[0],r1[1],r1[2]);
  gl.uniform3f(uFoam, r2[0],r2[1],r2[2]);
  gl.uniform1f(uAud, (window.__aura.audio && window.__aura.audio.bass) || 0);
  gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetAuraXSignatureShaderHtml()
        {
            return @"<!DOCTYPE html><html><head><meta charset='utf-8'>
<style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#02040a;display:block;}</style>" + CommonBridgeScript + @"
</head><body><canvas id='c'></canvas><script>
var canvas = document.getElementById('c');
var gl = canvas.getContext('webgl', { alpha: false, depth: false, stencil: false, antialias: false, preserveDrawingBuffer: false });
if(!gl){ window.__auraFallback('WebGL unavailable'); }
function resize(){ var dpr = Math.min(window.devicePixelRatio||1, (innerWidth > 1920 ? 1.0 : 1.25)); canvas.width = Math.floor(innerWidth*dpr); canvas.height = Math.floor(innerHeight*dpr); gl.viewport(0,0,canvas.width,canvas.height); }
addEventListener('resize', resize); resize();
var vs = 'attribute vec2 p; void main(){ gl_Position = vec4(p,0.0,1.0); }';
var fs = `precision highp float;
uniform vec2 res; uniform float time; uniform vec2 mouse; uniform vec3 c1; uniform vec3 c2; uniform float audio;
void main(){
  vec2 uv = (gl_FragCoord.xy - 0.5*res) / res.y;
  vec2 m = (mouse - 0.5) * 0.22;
  uv -= m;
  float r = length(uv);
  float ang = atan(uv.y, uv.x);
  float field = 0.0;
  for(int ii=1;ii<=5;ii++){
    float i = float(ii);
    float rad = 0.14 * i + 0.03 * sin(ang * (2.0 + i) + time * (0.9 + i*0.2)) + audio * 0.035;
    field += 0.0055 / (abs(r - rad) + 0.009);
  }
  float pulse = exp(-r * 4.2) * (0.75 + audio * 1.2);
  float sweep = pow(max(0.0, cos(ang * 2.0 - time * 0.7)), 6.0) * exp(-r * 2.2) * 0.55;
  vec3 col = vec3(0.012, 0.02, 0.048) + c1 * (field * 0.22 + sweep) + c2 * (pulse * 0.68 + pow(clamp(field*0.1,0.0,1.0), 2.4));
  gl_FragColor = vec4(col, 1.0);
}`;
function comp(t,s){ var sh=gl.createShader(t); gl.shaderSource(sh,s); gl.compileShader(sh); return sh; }
var pr = gl.createProgram(); gl.attachShader(pr,comp(gl.VERTEX_SHADER,vs)); gl.attachShader(pr,comp(gl.FRAGMENT_SHADER,fs)); gl.linkProgram(pr); gl.useProgram(pr);
var b = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER,b); gl.bufferData(gl.ARRAY_BUFFER,new Float32Array([-1,-1,1,-1,-1,1,1,1]),gl.STATIC_DRAW);
var l = gl.getAttribLocation(pr,'p'); gl.enableVertexAttribArray(l); gl.vertexAttribPointer(l,2,gl.FLOAT,false,0,0);
var uRes=gl.getUniformLocation(pr,'res'),uTime=gl.getUniformLocation(pr,'time'),uMouse=gl.getUniformLocation(pr,'mouse'),uC1=gl.getUniformLocation(pr,'c1'),uC2=gl.getUniformLocation(pr,'c2'),uAud=gl.getUniformLocation(pr,'audio');
var h1C='',h2C='',r1=new Float32Array(3),r2=new Float32Array(3);
function h2r(h,o){ var n=parseInt((h||'#38bdf8').replace('#',''),16); o[0]=((n>>16)&255)/255; o[1]=((n>>8)&255)/255; o[2]=(n&255)/255; }
var simT = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if(!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  simT += (window.__aura.dt || 0.016) * (p.speed !== undefined ? p.speed : 1.0);
  var boost = p.audioBoost !== undefined ? p.audioBoost : 1.4;
  gl.uniform2f(uRes, canvas.width, canvas.height);
  gl.uniform1f(uTime, simT);
  gl.uniform2f(uMouse, window.__aura.mouse.x, 1.0 - window.__aura.mouse.y);
  var s1 = p.primaryColor||'#38bdf8', s2 = p.highlightColor||'#e0f2fe';
  if(s1!==h1C){ h1C=s1; h2r(s1,r1); } if(s2!==h2C){ h2C=s2; h2r(s2,r2); }
  gl.uniform3f(uC1, r1[0],r1[1],r1[2]);
  gl.uniform3f(uC2, r2[0],r2[1],r2[2]);
  gl.uniform1f(uAud, ((window.__aura.audio && window.__aura.audio.bass) || 0) * boost);
  gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetFamiliarTorusHtml()
        {
            return @"<!DOCTYPE html><html><head><meta charset='utf-8'><style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#060510;}</style>" + CommonBridgeScript + @"</head><body><canvas id='c'></canvas><script>
var cv = document.getElementById('c'), ctx = cv.getContext('2d', { alpha: false });
var W = 0, H = 0;
function resize(){
  var dpr = Math.min(window.devicePixelRatio || 1, 1.5);
  W = window.innerWidth; H = window.innerHeight;
  cv.width = Math.floor(W * dpr); cv.height = Math.floor(H * dpr);
  ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
}
window.addEventListener('resize', resize); resize();

// Pre-allocated TypedArrays for all 1,188 3D Torus vertices (zero per-frame allocations)
var U = 54, V = 22, N = U * V;
var ptU = new Float32Array(N), ptV = new Float32Array(N), ptCosU = new Float32Array(N), ptSinU = new Float32Array(N), ptKind = new Uint8Array(N);
var idx = 0;
for (var i = 0; i < U; i++) {
  var uVal = (i / U) * 6.2831853;
  var cu = Math.cos(uVal), su = Math.sin(uVal);
  for (var j = 0; j < V; j++) {
    ptU[idx] = uVal; ptV[idx] = (j / V) * 6.2831853;
    ptCosU[idx] = cu; ptSinU[idx] = su;
    ptKind[idx] = (j === 0) ? 1 : ((j === 11) ? 2 : 0);
    idx++;
  }
}

// 12 silver-lavender depth buckets + 8 accent-violet buckets + 8 electric-cyan buckets (28 batched fills vs 1,188!)
var WB = 12, AB = 8, CB = 8, TB = WB + AB + CB;
var bX = new Float32Array(TB * N), bY = new Float32Array(TB * N), bR = new Float32Array(TB * N);
var bCnt = new Int32Array(TB);
var PAL_W = new Array(WB), PAL_A = new Array(AB), PAL_C = new Array(CB);
for (var bi = 0; bi < WB; bi++) {
  var d0 = 0.12 + (bi / (WB - 1)) * 0.88;
  var lum = Math.floor(146 + d0 * 104);
  PAL_W[bi] = 'rgba(' + lum + ',' + Math.min(255, lum + 4) + ',' + Math.min(255, lum + 20) + ',' + (d0 * 0.86).toFixed(2) + ')';
}
for (var ci = 0; ci < CB; ci++) {
  var dc = 0.18 + (ci / (CB - 1)) * 0.82;
  PAL_C[ci] = 'rgba(56,189,248,' + (dc * 0.94).toFixed(2) + ')';
}

// Pre-baked Electric Violet + Cyan glowing central orb sprite (rebuilt only when accentColor changes)
var orbCv = document.createElement('canvas'); orbCv.width = 128; orbCv.height = 128;
var orbCtx = orbCv.getContext('2d');
var lastAccHex = '';
function rebuildAccent(hex) {
  hex = (hex || '#8b5cf6').replace('#', '');
  if (hex.length !== 6) hex = '8b5cf6';
  var n = parseInt(hex, 16);
  var cr = (n >> 16) & 255, cg = (n >> 8) & 255, cb = n & 255;
  for (var ri = 0; ri < AB; ri++) {
    var d1 = 0.18 + (ri / (AB - 1)) * 0.82;
    PAL_A[ri] = 'rgba(' + Math.min(255, cr + 18) + ',' + Math.min(255, cg + 16) + ',' + Math.min(255, cb + 10) + ',' + (d1 * 0.94).toFixed(2) + ')';
  }
  orbCtx.clearRect(0, 0, 128, 128);
  var gr = orbCtx.createRadialGradient(64, 64, 0, 64, 64, 64);
  gr.addColorStop(0, 'rgba(224,242,254,0.96)');
  gr.addColorStop(0.18, 'rgba(56,189,248,0.72)');
  gr.addColorStop(0.45, 'rgba(' + cr + ',' + cg + ',' + cb + ',0.44)');
  gr.addColorStop(1, 'rgba(' + cr + ',' + cg + ',' + cb + ',0)');
  orbCtx.fillStyle = gr; orbCtx.fillRect(0, 0, 128, 128);
}
rebuildAccent('#8b5cf6'); lastAccHex = '#8b5cf6';

var t = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if (!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  var acc = p.accentColor || '#8b5cf6';
  if (acc !== lastAccHex) { lastAccHex = acc; rebuildAccent(acc); }
  var spd = p.speed !== undefined ? p.speed : 1.0;
  var boost = p.audioBoost !== undefined ? p.audioBoost : 1.3;
  var bass = ((window.__aura.audio && window.__aura.audio.bass) || 0) * boost;
  t += (window.__aura.dt || 0.016) * (0.55 + bass * 0.6) * spd;

  var w = W, h = H, cx = w * 0.5, cy = h * 0.5;
  var scale = Math.min(w, h) * 0.27;
  ctx.fillStyle = '#060510'; ctx.fillRect(0, 0, w, h);

  var orbRad = scale * (0.15 + bass * 0.085) * 3.2;
  ctx.drawImage(orbCv, cx - orbRad, cy - orbRad, orbRad * 2, orbRad * 2);

  var mx = (window.__aura.mouse.x - 0.5) * 0.7, my = (window.__aura.mouse.y - 0.5) * 0.7;
  var ax = t * 0.55 + my, ay = t * 0.8 + mx;
  var ca = Math.cos(ax), sa = Math.sin(ax), cb = Math.cos(ay), sb = Math.sin(ay);
  var R = 1.05, r0 = 0.42 + bass * 0.08, tv = t * 0.7, t11 = t * 1.1;

  bCnt.fill(0);
  for (var k = 0; k < N; k++) {
    var u = ptU[k], v = ptV[k] + tv;
    var warp = 1.0 + 0.16 * Math.sin(u * 3.0 + t11);
    var rr = r0 * (1.0 + 0.14 * Math.cos(u * 2.0 - t));
    var ring = R * warp + rr * Math.cos(v);
    var x = ring * ptCosU[k];
    var y = ring * ptSinU[k];
    var z = rr * Math.sin(v);
    var y1 = y * ca - z * sa, z1 = y * sa + z * ca;
    var x2 = x * cb + z1 * sb, z2 = -x * sb + z1 * cb;
    var persp = 3.1 / (3.1 - z2);
    var sx = cx + x2 * scale * persp, sy = cy + y1 * scale * persp;
    var depth = (z2 + 1.6) * 0.35714286;
    if (depth < 0.12) depth = 0.12; else if (depth > 1.0) depth = 1.0;
    var rad = (1.3 + depth * 2.4) * persp * 0.85;
    var kd = ptKind[k];
    var norm = (depth - 0.12) * 1.13636;
    var bIdx = kd === 0
      ? Math.min(WB - 1, (norm * WB) | 0)
      : (kd === 1 ? (WB + Math.min(AB - 1, (norm * AB) | 0)) : (WB + AB + Math.min(CB - 1, (norm * CB) | 0)));
    var pos = bIdx * N + bCnt[bIdx]++;
    bX[pos] = sx; bY[pos] = sy; bR[pos] = rad;
  }

  for (var bi = 0; bi < TB; bi++) {
    var cnt = bCnt[bi];
    if (cnt === 0) continue;
    ctx.fillStyle = bi < WB ? PAL_W[bi] : (bi < WB + AB ? PAL_A[bi - WB] : PAL_C[bi - WB - AB]);
    ctx.beginPath();
    var base = bi * N;
    for (var m = 0; m < cnt; m++) {
      var off = base + m, px = bX[off], py = bY[off], pr = bR[off];
      ctx.moveTo(px + pr, py);
      ctx.arc(px, py, pr, 0, 6.2831853);
    }
    ctx.fill();
  }
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetFamiliarSaturnHtml()
        {
            return @"<!DOCTYPE html><html><head><meta charset='utf-8'><style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#060510;}</style>" + CommonBridgeScript + @"</head><body><canvas id='c'></canvas><script>
var cv = document.getElementById('c'), ctx = cv.getContext('2d', { alpha: false });
var W = 0, H = 0;
function resize(){
  var dpr = Math.min(window.devicePixelRatio || 1, 1.5);
  W = window.innerWidth; H = window.innerHeight;
  cv.width = Math.floor(W * dpr); cv.height = Math.floor(H * dpr);
  ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
}
window.addEventListener('resize', resize); resize();

// Pre-allocated TypedArrays for stars & 900 ring particles (single-pass trig, zero GC)
var NS = 240, NR = 900;
var stX = new Float32Array(NS), stY = new Float32Array(NS), stS = new Float32Array(NS), stP = new Float32Array(NS);
for (var i = 0; i < NS; i++) { stX[i] = Math.random(); stY[i] = Math.random(); stS[i] = 0.6 + Math.random() * 1.4; stP[i] = Math.random() * 6.2831853; }
var rA = new Float32Array(NR), rR = new Float32Array(NR), rSz = new Float32Array(NR), rC = new Uint8Array(NR);
for (var j = 0; j < NR; j++) { rA[j] = Math.random() * 6.2831853; rR[j] = 1.45 + Math.random() * 1.05; rSz[j] = 0.8 + Math.random() * 1.5; rC[j] = Math.random() > 0.56 ? 1 : 0; }
var bX0 = new Float32Array(NR), bY0 = new Float32Array(NR), bS0 = new Float32Array(NR);
var bX1 = new Float32Array(NR), bY1 = new Float32Array(NR), bS1 = new Float32Array(NR);
var fX0 = new Float32Array(NR), fY0 = new Float32Array(NR), fS0 = new Float32Array(NR);
var fX1 = new Float32Array(NR), fY1 = new Float32Array(NR), fS1 = new Float32Array(NR);

// Pre-allocated star alpha LUT + pre-baked violet-cyan aura & planet sphere sprites
var STAR_PAL = new Array(16);
for (var si = 0; si < 16; si++) STAR_PAL[si] = 'rgba(218,234,255,' + (0.35 + (si / 15) * 0.55).toFixed(2) + ')';

var haloCv = document.createElement('canvas'); haloCv.width = 256; haloCv.height = 256;
var hCtx = haloCv.getContext('2d');
var hg = hCtx.createRadialGradient(128, 128, 28, 128, 128, 128);
hg.addColorStop(0, 'rgba(56,189,248,0.28)');
hg.addColorStop(0.45, 'rgba(139,92,246,0.18)');
hg.addColorStop(1, 'rgba(139,92,246,0)');
hCtx.fillStyle = hg; hCtx.fillRect(0, 0, 256, 256);

var planetCv = document.createElement('canvas'); planetCv.width = 256; planetCv.height = 256;
var pCtx = planetCv.getContext('2d');
var pg = pCtx.createRadialGradient(128 - 124 * 0.34, 128 - 124 * 0.30, 10, 128, 128, 124);
pg.addColorStop(0, '#e0f2fe');
pg.addColorStop(0.28, '#7dd3fc');
pg.addColorStop(0.58, '#6d28d9');
pg.addColorStop(0.86, '#1e1342');
pg.addColorStop(1, '#080614');
pCtx.fillStyle = pg; pCtx.beginPath(); pCtx.arc(128, 128, 124, 0, 6.2831853); pCtx.fill();

var t = 0;
function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if (!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  var spd = p.speed !== undefined ? p.speed : 1.0;
  var bass = ((window.__aura.audio && window.__aura.audio.bass) || 0) * (p.audioBoost !== undefined ? p.audioBoost : 1.2);
  t += (window.__aura.dt || 0.016) * spd;
  var w = W, h = H, cx = w * 0.5, cy = h * 0.5, R = Math.min(w, h) * (0.17 + bass * 0.015);
  ctx.fillStyle = '#060510'; ctx.fillRect(0, 0, w, h);

  var haloR = R * (2.6 + bass * 0.45);
  ctx.drawImage(haloCv, cx - haloR, cy - haloR, haloR * 2, haloR * 2);

  var t16 = t * 1.6;
  for (var i = 0; i < NS; i++) {
    var pIdx = ((0.5 + 0.5 * Math.sin(t16 + stP[i])) * 15) | 0;
    ctx.fillStyle = STAR_PAL[pIdx];
    ctx.fillRect(stX[i] * w, stY[i] * h, stS[i], stS[i]);
  }

  var tilt = 0.36 + (window.__aura.mouse.y - 0.5) * 0.16;
  var rot = -0.28 + (window.__aura.mouse.x - 0.5) * 0.14;
  var cr = Math.cos(rot), sr = Math.sin(rot), t018 = t * 0.18;

  // Single trig pass splitting into 4 pre-allocated color-batched buffers
  var bc0 = 0, bc1 = 0, fc0 = 0, fc1 = 0;
  for (var j = 0; j < NR; j++) {
    var ang = rA[j] + t018;
    var sy0 = Math.sin(ang);
    var radR = rR[j] * R;
    var rx = Math.cos(ang) * radR, ry = sy0 * radR * tilt;
    var px = cx + rx * cr - ry * sr, py = cy + rx * sr + ry * cr;
    if (sy0 < 0) {
      if (rC[j]) { bX1[bc1] = px; bY1[bc1] = py; bS1[bc1++] = rSz[j]; }
      else { bX0[bc0] = px; bY0[bc0] = py; bS0[bc0++] = rSz[j]; }
    } else {
      var fs = rSz[j] * 1.15;
      if (rC[j]) { fX1[fc1] = px; fY1[fc1] = py; fS1[fc1++] = fs; }
      else { fX0[fc0] = px; fY0[fc0] = py; fS0[fc0++] = fs; }
    }
  }

  // Back half of rings (Midnight Violet + Electric Cyan)
  ctx.fillStyle = 'rgba(167,139,250,0.36)';
  for (var k = 0; k < bc0; k++) ctx.fillRect(bX0[k], bY0[k], bS0[k], bS0[k]);
  ctx.fillStyle = 'rgba(56,189,248,0.52)';
  for (var k = 0; k < bc1; k++) ctx.fillRect(bX1[k], bY1[k], bS1[k], bS1[k]);

  // Planet sphere from cached GPU texture sprite
  var dR = R * (128 / 124);
  ctx.drawImage(planetCv, cx - dR, cy - dR, dR * 2, dR * 2);

  // Front half of rings (Luminous Violet-Silver + Electric Cyan)
  ctx.fillStyle = 'rgba(196,181,253,0.54)';
  for (var k = 0; k < fc0; k++) ctx.fillRect(fX0[k], fY0[k], fS0[k], fS0[k]);
  ctx.fillStyle = 'rgba(125,211,252,0.82)';
  for (var k = 0; k < fc1; k++) ctx.fillRect(fX1[k], fY1[k], fS1[k], fS1[k]);
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetFamiliarWarpHtml()
        {
            return @"<!DOCTYPE html><html><head><meta charset='utf-8'><style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#060510;}</style>" + CommonBridgeScript + @"</head><body><canvas id='c'></canvas><script>
var cv = document.getElementById('c'), ctx = cv.getContext('2d', { alpha: false });
var W = 0, H = 0;
function resize(){
  var dpr = Math.min(window.devicePixelRatio || 1, 1.5);
  W = window.innerWidth; H = window.innerHeight;
  cv.width = Math.floor(W * dpr); cv.height = Math.floor(H * dpr);
  ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
}
window.addEventListener('resize', resize); resize();

// Pre-allocated TypedArrays + 8-bucket depth/color batching (16 strokes vs 340, zero strings!)
var N = 340, B = 8, TB = B * 2;
var stX = new Float32Array(N), stY = new Float32Array(N), stZ = new Float32Array(N), stViolet = new Uint8Array(N);
for (var i = 0; i < N; i++) {
  stX[i] = (Math.random() - 0.5) * 2; stY[i] = (Math.random() - 0.5) * 2;
  stZ[i] = Math.random() * 0.98 + 0.02; stViolet[i] = Math.random() > 0.42 ? 1 : 0;
}
var segX1 = new Float32Array(TB * N), segY1 = new Float32Array(TB * N), segX2 = new Float32Array(TB * N), segY2 = new Float32Array(TB * N);
var bCnt = new Int32Array(TB);
var PAL_V = new Array(B), PAL_C = new Array(B), LW = new Float32Array(B);
for (var bi = 0; bi < B; bi++) {
  var prog = (bi + 0.5) / B;
  var al = Math.min(1, prog * 1.35).toFixed(2);
  PAL_V[bi] = 'rgba(167,139,250,' + al + ')';
  PAL_C[bi] = 'rgba(125,211,252,' + al + ')';
  LW[bi] = 0.8 + prog * 2.1;
}

// Pre-baked Electric Cyan + Midnight Violet hyperdrive core sprite
var coreCv = document.createElement('canvas'); coreCv.width = 128; coreCv.height = 128;
var cCtx = coreCv.getContext('2d');
var cg = cCtx.createRadialGradient(64, 64, 0, 64, 64, 64);
cg.addColorStop(0, 'rgba(224,242,254,0.95)');
cg.addColorStop(0.24, 'rgba(56,189,248,0.58)');
cg.addColorStop(0.55, 'rgba(139,92,246,0.34)');
cg.addColorStop(1, 'rgba(139,92,246,0)');
cCtx.fillStyle = cg; cCtx.fillRect(0, 0, 128, 128);

function loop(now){
  window.__aura.rafId = requestAnimationFrame(loop);
  if (!window.__auraShouldRender(now)) return;
  var p = window.__aura.params || {};
  var spd = p.speed !== undefined ? p.speed : 1.0;
  var bass = ((window.__aura.audio && window.__aura.audio.bass) || 0) * (p.audioBoost !== undefined ? p.audioBoost : 1.4);
  var dt = (window.__aura.dt || 0.016) * (0.45 + bass * 1.35) * spd;
  var w = W, h = H, hw = w * 0.52, hh = h * 0.52;
  var cx = w * (0.5 + (window.__aura.mouse.x - 0.5) * 0.14), cy = h * (0.5 + (window.__aura.mouse.y - 0.5) * 0.14);
  ctx.fillStyle = 'rgba(6,5,16,0.34)'; ctx.fillRect(0, 0, w, h);

  var coreRad = Math.min(w, h) * (0.10 + bass * 0.065) * 2.4;
  ctx.drawImage(coreCv, cx - coreRad, cy - coreRad, coreRad * 2, coreRad * 2);

  bCnt.fill(0);
  for (var i = 0; i < N; i++) {
    var pz = stZ[i], z = pz - dt;
    if (z <= 0.02) { stX[i] = (Math.random() - 0.5) * 2; stY[i] = (Math.random() - 0.5) * 2; z = 1.0; pz = 1.0; }
    stZ[i] = z;
    var invP = 1.0 / pz, invZ = 1.0 / z;
    var x1 = cx + stX[i] * invP * hw, y1 = cy + stY[i] * invP * hh;
    var x2 = cx + stX[i] * invZ * hw, y2 = cy + stY[i] * invZ * hh;
    var bi = Math.min(B - 1, Math.max(0, ((1 - z) * B) | 0));
    var bIdx = stViolet[i] ? bi : (B + bi);
    var off = bIdx * N + bCnt[bIdx]++;
    segX1[off] = x1; segY1[off] = y1; segX2[off] = x2; segY2[off] = y2;
  }

  for (var bi = 0; bi < TB; bi++) {
    var cnt = bCnt[bi];
    if (cnt === 0) continue;
    var isV = bi < B, lvl = isV ? bi : (bi - B);
    ctx.strokeStyle = isV ? PAL_V[lvl] : PAL_C[lvl];
    ctx.lineWidth = LW[lvl];
    ctx.beginPath();
    var base = bi * N;
    for (var m = 0; m < cnt; m++) {
      var o = base + m;
      ctx.moveTo(segX1[o], segY1[o]);
      ctx.lineTo(segX2[o], segY2[o]);
    }
    ctx.stroke();
  }
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetFamiliarRibbonsHtml()
        {
            return @"<!DOCTYPE html><html><head><meta charset='utf-8'><style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#060510;display:block;}</style>" + CommonBridgeScript + @"</head><body><canvas id='c'></canvas><script>
var cv = document.getElementById('c'), ctx = cv.getContext('2d', { alpha: false });
var W = 0, H = 0;
function resize(){
  var dpr = Math.min(window.devicePixelRatio || 1, 1.5);
  W = window.innerWidth; H = window.innerHeight;
  cv.width = Math.floor(W * dpr); cv.height = Math.floor(H * dpr);
  ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
  ctx.lineCap = 'round';
  ctx.lineJoin = 'round';
}
window.addEventListener('resize', resize); resize();

// Pre-allocated 3D Lissajous ribbon ring buffers (7 strands x 84 trail points, zero per-frame allocations)
var STRANDS = 7, TRAIL = 84, SEGS = 4, SEG_LEN = TRAIL / SEGS;
var TOTAL_PTS = STRANDS * TRAIL;
var bufX = new Float32Array(TOTAL_PTS), bufY = new Float32Array(TOTAL_PTS), bufZ = new Float32Array(TOTAL_PTS);
var pxBuf = new Float32Array(TRAIL), pyBuf = new Float32Array(TRAIL), pdBuf = new Float32Array(TRAIL);
var headIdx = 0;

// Harmonic parameters per strand: coprime frequencies weave hypnotic 3D energy ribbons
var stFx = new Float32Array([1.12, 1.48, 0.92, 1.66, 1.24, 0.78, 1.36]);
var stFy = new Float32Array([1.54, 1.04, 1.38, 0.88, 1.72, 1.28, 0.96]);
var stFz = new Float32Array([0.84, 1.26, 1.62, 1.18, 0.74, 1.44, 1.08]);
var stPx = new Float32Array([0.0, 1.15, 2.35, 3.65, 4.75, 5.45, 0.65]);
var stPy = new Float32Array([0.8, 2.10, 3.45, 0.45, 1.85, 4.15, 5.20]);
var stPz = new Float32Array([1.6, 0.55, 2.85, 4.25, 3.10, 1.05, 4.95]);
var stAmp = new Float32Array([1.08, 0.96, 1.16, 0.88, 1.02, 1.12, 0.92]);
// Color kinds: 0 = Accent (#c084fc), 1 = Electric Cyan (#38bdf8), 2 = Neon Magenta (#e879f9), 3 = Electric Violet (#8b5cf6)
var stKind = new Uint8Array([0, 1, 2, 3, 0, 1, 2]);

// Pre-allocated stroke LUTs (4 color kinds x 4 tail-to-head segments)
var glowLut = new Array(4 * SEGS), coreLut = new Array(4 * SEGS), hotLut = new Array(4 * SEGS);
var glowW = new Float32Array([4.5, 8.5, 13.0, 17.5]);
var coreW = new Float32Array([1.1, 2.2, 3.4, 4.6]);
var hotW = new Float32Array([0.4, 0.7, 1.2, 1.8]);

// Pre-allocated ambient energy motes
var NM = 68;
var mAng = new Float32Array(NM), mRad = new Float32Array(NM), mSpd = new Float32Array(NM), mZ = new Float32Array(NM), mSz = new Float32Array(NM);
for (var mi = 0; mi < NM; mi++) {
  mAng[mi] = Math.random() * 6.2831853;
  mRad[mi] = 0.25 + Math.random() * 1.15;
  mSpd[mi] = (0.14 + Math.random() * 0.34) * (mi % 2 === 0 ? 1 : -1);
  mZ[mi] = (Math.random() - 0.5) * 1.8;
  mSz[mi] = 1.0 + Math.random() * 2.0;
}

// Pre-baked offscreen glow sprites (ambient backdrop + ribbon tip flares, zero shadowBlur overhead!)
var bgGlowCv = document.createElement('canvas'); bgGlowCv.width = 256; bgGlowCv.height = 256;
var bgGlowCtx = bgGlowCv.getContext('2d');
var flareCv0 = document.createElement('canvas'); flareCv0.width = 64; flareCv0.height = 64;
var flareCtx0 = flareCv0.getContext('2d');
var flareCv1 = document.createElement('canvas'); flareCv1.width = 64; flareCv1.height = 64;
var flareCtx1 = flareCv1.getContext('2d');
var flareCv2 = document.createElement('canvas'); flareCv2.width = 64; flareCv2.height = 64;
var flareCtx2 = flareCv2.getContext('2d');

function bakeFlare(fCtx, r, g, b) {
  fCtx.clearRect(0, 0, 64, 64);
  var gr = fCtx.createRadialGradient(32, 32, 0, 32, 32, 32);
  gr.addColorStop(0, 'rgba(255,255,255,0.96)');
  gr.addColorStop(0.22, 'rgba(' + Math.min(255, r + 50) + ',' + Math.min(255, g + 50) + ',' + Math.min(255, b + 50) + ',0.78)');
  gr.addColorStop(0.55, 'rgba(' + r + ',' + g + ',' + b + ',0.30)');
  gr.addColorStop(1, 'rgba(' + r + ',' + g + ',' + b + ',0)');
  fCtx.fillStyle = gr; fCtx.fillRect(0, 0, 64, 64);
}
bakeFlare(flareCtx1, 56, 189, 248);
bakeFlare(flareCtx2, 232, 121, 249);

function fillKindLuts(kindIdx, r, g, b) {
  var base = kindIdx * SEGS;
  for (var sg = 0; sg < SEGS; sg++) {
    var f = (sg + 1) / SEGS;
    glowLut[base + sg] = 'rgba(' + r + ',' + g + ',' + b + ',' + (0.04 + f * f * 0.16).toFixed(3) + ')';
    coreLut[base + sg] = 'rgba(' + Math.min(255, r + 24) + ',' + Math.min(255, g + 22) + ',' + Math.min(255, b + 24) + ',' + (0.14 + f * f * 0.72).toFixed(3) + ')';
    hotLut[base + sg] = 'rgba(' + Math.min(255, r + 95) + ',' + Math.min(255, g + 95) + ',' + Math.min(255, b + 95) + ',' + (f * f * 0.85).toFixed(3) + ')';
  }
}
fillKindLuts(1, 56, 189, 248);
fillKindLuts(2, 232, 121, 249);
fillKindLuts(3, 139, 92, 246);

var lastAccHex = '', accMoteCol = 'rgba(192,132,252,0.68)';
function rebuildAccent(hex) {
  hex = (hex || '#c084fc').replace('#', '');
  var parsed = parseInt(hex, 16);
  if (hex.length !== 6 || isNaN(parsed)) { hex = 'c084fc'; parsed = 0xc084fc; }
  var cr = (parsed >> 16) & 255, cg = (parsed >> 8) & 255, cb = parsed & 255;
  fillKindLuts(0, cr, cg, cb);
  accMoteCol = 'rgba(' + cr + ',' + cg + ',' + cb + ',0.68)';
  bakeFlare(flareCtx0, cr, cg, cb);
  bgGlowCtx.clearRect(0, 0, 256, 256);
  var bg = bgGlowCtx.createRadialGradient(128, 128, 6, 128, 128, 128);
  bg.addColorStop(0, 'rgba(' + cr + ',' + cg + ',' + cb + ',0.24)');
  bg.addColorStop(0.35, 'rgba(139,92,246,0.16)');
  bg.addColorStop(0.68, 'rgba(56,189,248,0.08)');
  bg.addColorStop(1, 'rgba(6,5,16,0)');
  bgGlowCtx.fillStyle = bg; bgGlowCtx.fillRect(0, 0, 256, 256);
}
rebuildAccent('#c084fc'); lastAccHex = '#c084fc';

var simT = 0, stepAcc = 0, STEP = 1 / 90;
var sBass = 0, sMid = 0, sTreb = 0;

function pushStep(tNow, bassE, midE, trebE) {
  headIdx = (headIdx + 1) % TRAIL;
  var twist = tNow * 0.42;
  for (var s = 0; s < STRANDS; s++) {
    var a1 = tNow * stFx[s] + stPx[s];
    var a2 = tNow * stFy[s] + stPy[s];
    var a3 = tNow * stFz[s] + stPz[s];
    var pulse = 1.0 + bassE * 0.34 + 0.14 * Math.sin(tNow * 0.72 + s * 1.1);
    var amp = stAmp[s] * pulse;
    var shimmer = (midE * 0.18 + trebE * 0.12) * Math.sin(tNow * 5.2 + s * 2.1);
    var wx = (Math.sin(a1) + 0.36 * Math.cos(a2 * 1.65 + twist)) * amp * 1.18;
    var wy = (Math.sin(a2) + 0.32 * Math.sin(a3 * 1.45 - twist * 0.8) + shimmer) * amp * 0.76;
    var wz = (Math.cos(a3) + 0.38 * Math.sin(a1 * 1.25 + midE * 1.4)) * amp * 0.88;
    var off = s * TRAIL + headIdx;
    bufX[off] = wx; bufY[off] = wy; bufZ[off] = wz;
  }
}

// Pre-warm trail ring buffers so ribbons are fully formed on frame 1
for (var pw = 0; pw < TRAIL; pw++) {
  simT += STEP * 0.78;
  pushStep(simT, 0.08, 0.05, 0.04);
}

function loop(now) {
  window.__aura.rafId = requestAnimationFrame(loop);
  if (!window.__auraShouldRender(now)) return;
  if (W <= 0 || H <= 0) return;

  var p = window.__aura.params || {};
  var acc = p.accentColor || '#c084fc';
  if (acc !== lastAccHex) { lastAccHex = acc; rebuildAccent(acc); }
  var spd = p.speed !== undefined ? p.speed : 1.0;
  var boost = p.audioBoost !== undefined ? p.audioBoost : 1.4;
  var dt = window.__aura.dt || 0.016667;

  var aud = window.__aura.audio;
  var rawBass = ((aud && aud.bass) || 0) * boost;
  var rawMid = ((aud && aud.mid) || 0) * boost;
  var rawTreb = ((aud && aud.treble) || 0) * boost;
  if (rawBass > 2.2) rawBass = 2.2;
  if (rawMid > 2.0) rawMid = 2.0;
  if (rawTreb > 2.0) rawTreb = 2.0;

  var atk = 1 - Math.exp(-22 * dt), rel = 1 - Math.exp(-7 * dt);
  sBass += (rawBass - sBass) * (rawBass > sBass ? atk : rel);
  sMid += (rawMid - sMid) * (rawMid > sMid ? atk : rel);
  sTreb += (rawTreb - sTreb) * (rawTreb > sTreb ? atk : rel);

  // Frame-rate independent fixed stepping so 60Hz & 120Hz have identical trail geometry
  stepAcc += dt;
  var steps = 0;
  while (stepAcc >= STEP && steps < 3) {
    stepAcc -= STEP;
    simT += STEP * (0.72 + sBass * 0.92 + sMid * 0.25) * spd;
    pushStep(simT, sBass, sMid, sTreb);
    steps++;
  }
  if (stepAcc > STEP * 3) stepAcc = 0;

  var w = W, h = H;
  var mx = (window.__aura.mouse.x - 0.5), my = (window.__aura.mouse.y - 0.5);
  var cx = w * 0.5 + mx * w * 0.06, cy = h * 0.5 + my * h * 0.06;
  var scale = Math.min(w, h) * 0.34;

  // Deep Midnight Violet space backdrop
  ctx.globalCompositeOperation = 'source-over';
  ctx.fillStyle = '#060510';
  ctx.fillRect(0, 0, w, h);

  // Ambient central nebula halo reacting to bass & cursor parallax
  var bgR = Math.min(w, h) * (0.48 + sBass * 0.18);
  ctx.drawImage(bgGlowCv, cx - bgR, cy - bgR, bgR * 2, bgR * 2);

  // 3D camera rotation driven by gentle drift + interactive cursor parallax
  var rotY = simT * 0.22 + mx * 1.15;
  var rotX = Math.sin(simT * 0.17) * 0.28 + my * 0.95;
  var cyR = Math.cos(rotY), syR = Math.sin(rotY);
  var cxR = Math.cos(rotX), sxR = Math.sin(rotX);

  ctx.globalCompositeOperation = 'lighter';

  // Floating energy motes (batched by 3 palette colors, zero allocs)
  var moteRot = dt * (0.4 + sBass * 0.9) * spd;
  for (var mc = 0; mc < 3; mc++) {
    ctx.fillStyle = mc === 0 ? accMoteCol : (mc === 1 ? 'rgba(56,189,248,0.62)' : 'rgba(232,121,249,0.58)');
    ctx.beginPath();
    for (var mi = mc; mi < NM; mi += 3) {
      mAng[mi] += mSpd[mi] * moteRot;
      var mr = mRad[mi] * (1.0 + sBass * 0.16);
      var x0 = Math.cos(mAng[mi]) * mr * 1.25;
      var y0 = Math.sin(mAng[mi]) * mr * 0.82;
      var z0 = mZ[mi];
      var x1 = x0 * cyR + z0 * syR, z1 = -x0 * syR + z0 * cyR;
      var y2 = y0 * cxR - z1 * sxR, z2 = y0 * sxR + z1 * cxR;
      var persp = 3.2 / (3.4 - z2);
      if (persp <= 0.15) continue;
      var sx = cx + x1 * scale * persp, sy = cy + y2 * scale * persp;
      var rad = mSz[mi] * persp * (0.65 + sBass * 0.35);
      ctx.moveTo(sx + rad, sy);
      ctx.arc(sx, sy, rad, 0, 6.2831853);
    }
    ctx.fill();
  }

  // Render all 7 glowing 3D energy ribbons (path built once per segment, stroked 2-3x!)
  var bassWidth = 1.0 + sBass * 0.58;
  var oldest = (headIdx + 1) % TRAIL;
  for (var s = 0; s < STRANDS; s++) {
    var baseOff = s * TRAIL;
    var slot = oldest;
    for (var a = 0; a < TRAIL; a++) {
      var off = baseOff + slot;
      var x0 = bufX[off], y0 = bufY[off], z0 = bufZ[off];
      var x1 = x0 * cyR + z0 * syR, z1 = -x0 * syR + z0 * cyR;
      var y2 = y0 * cxR - z1 * sxR, z2 = y0 * sxR + z1 * cxR;
      var persp = 3.2 / (3.4 - z2);
      pxBuf[a] = cx + x1 * scale * persp;
      pyBuf[a] = cy + y2 * scale * persp;
      pdBuf[a] = persp;
      slot++;
      if (slot === TRAIL) slot = 0;
    }

    var kBase = stKind[s] * SEGS;
    for (var sg = 0; sg < SEGS; sg++) {
      var i0 = sg * SEG_LEN;
      var i1 = (sg === SEGS - 1) ? (TRAIL - 1) : ((sg + 1) * SEG_LEN);
      ctx.beginPath();
      ctx.moveTo(pxBuf[i0], pyBuf[i0]);
      for (var i = i0 + 1; i <= i1; i++) {
        ctx.lineTo(pxBuf[i], pyBuf[i]);
      }
      var lIdx = kBase + sg;
      ctx.strokeStyle = glowLut[lIdx];
      ctx.lineWidth = glowW[sg] * bassWidth;
      ctx.stroke();

      ctx.strokeStyle = coreLut[lIdx];
      ctx.lineWidth = coreW[sg] * bassWidth;
      ctx.stroke();

      if (sg >= 2) {
        ctx.strokeStyle = hotLut[lIdx];
        ctx.lineWidth = hotW[sg] * (1.0 + sBass * 0.35);
        ctx.stroke();
      }
    }

    // Leading energy flare sprite at ribbon tip
    var hx = pxBuf[TRAIL - 1], hy = pyBuf[TRAIL - 1], hp = pdBuf[TRAIL - 1];
    var fSize = (16 + sBass * 18) * hp;
    var fImg = stKind[s] === 1 ? flareCv1 : (stKind[s] === 2 ? flareCv2 : flareCv0);
    ctx.drawImage(fImg, hx - fSize, hy - fSize, fSize * 2, fSize * 2);
  }

  ctx.globalCompositeOperation = 'source-over';
}
requestAnimationFrame(loop);
</script></body></html>";
        }

        private static string GetFamiliarDotRingHtml()
        {
            return @"<!DOCTYPE html><html><head><meta charset='utf-8'><style>html,body,canvas{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#060510;display:block;}</style>" + CommonBridgeScript + @"</head><body><canvas id='c'></canvas><script>
var cv = document.getElementById('c'), ctx = cv.getContext('2d', { alpha: false });
var W = 0, H = 0;
function resize(){
  var dpr = Math.min(window.devicePixelRatio || 1, 1.5);
  W = window.innerWidth; H = window.innerHeight;
  cv.width = Math.floor(W * dpr); cv.height = Math.floor(H * dpr);
  ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
}
window.addEventListener('resize', resize); resize();

// Pre-computed LUTs for 64 radial LED spokes & 96-point topographic contours (zero inner-loop trig, zero GC)
var SPOKES = 64, RINGS = 18, COLS = 64, ROWS = 9;
var spCos = new Float32Array(SPOKES), spSin = new Float32Array(SPOKES), spBand = new Uint8Array(SPOKES);
for (var i = 0; i < SPOKES; i++) {
  var ang = (i / SPOKES) * 6.2831853 - 1.5707963;
  spCos[i] = Math.cos(ang);
  spSin[i] = Math.sin(ang);
  // Symmetric mirror of 32 WASAPI bands around the vertical axis
  spBand[i] = i < 32 ? i : (63 - i);
}

var TOPO_RINGS = 8, TOPO_PTS = 96;
var tCos1 = new Float32Array(TOPO_PTS), tSin1 = new Float32Array(TOPO_PTS);
var tCos2 = new Float32Array(TOPO_PTS), tSin2 = new Float32Array(TOPO_PTS);
var tCos3 = new Float32Array(TOPO_PTS), tSin3 = new Float32Array(TOPO_PTS);
var tCos5 = new Float32Array(TOPO_PTS), tSin5 = new Float32Array(TOPO_PTS);
for (var ti = 0; ti < TOPO_PTS; ti++) {
  var a = (ti / TOPO_PTS) * 6.2831853;
  tCos1[ti] = Math.cos(a); tSin1[ti] = Math.sin(a);
  tCos2[ti] = Math.cos(a * 2); tSin2[ti] = Math.sin(a * 2);
  tCos3[ti] = Math.cos(a * 3); tSin3[ti] = Math.sin(a * 3);
  tCos5[ti] = Math.cos(a * 5); tSin5[ti] = Math.sin(a * 5);
}
var TOPO_COL = new Array(TOPO_RINGS);
for (var tr = 0; tr < TOPO_RINGS; tr++) {
  var al = 0.045 + (1 - tr / TOPO_RINGS) * 0.11;
  TOPO_COL[tr] = (tr % 3 === 2) ? ('rgba(56,189,248,' + (al * 0.72).toFixed(3) + ')') : ('rgba(139,92,246,' + al.toFixed(3) + ')');
}

// Smooth audio envelopes & peak-hold trackers (32 WASAPI bands)
var sBands = new Float32Array(32), pBands = new Float32Array(32);

// 7 pre-allocated color-batched dot buffers (7 fills vs 1,728 individual arc fills!)
// 0: Dormant matrix | 1: Accent Violet | 2: Neon Magenta-Violet | 3: Electric Cyan | 4: Ice Peak | 5: Violet Glow | 6: Cyan Glow
var BK = 7, MAX_DOTS = 1850;
var bX = new Float32Array(BK * MAX_DOTS), bY = new Float32Array(BK * MAX_DOTS), bR = new Float32Array(BK * MAX_DOTS);
var bCnt = new Int32Array(BK);
var BK_COL = [
  'rgba(139,92,246,0.16)',
  'rgba(139,92,246,0.88)',
  'rgba(220,121,249,0.92)',
  'rgba(56,189,248,0.94)',
  'rgba(224,242,254,0.98)',
  'rgba(139,92,246,0.18)',
  'rgba(56,189,248,0.22)'
];

// Pre-baked central ambient Midnight Violet + Electric Cyan glow sprite
var auraCv = document.createElement('canvas'); auraCv.width = 256; auraCv.height = 256;
var auraCtx = auraCv.getContext('2d');
var lastAccHex = '', ringStrokeCol = 'rgba(139,92,246,0.42)';

function rebuildAccent(hex) {
  hex = (hex || '#8b5cf6').replace('#', '');
  var parsed = parseInt(hex, 16);
  if (hex.length !== 6 || isNaN(parsed)) { hex = '8b5cf6'; parsed = 0x8b5cf6; }
  var cr = (parsed >> 16) & 255, cg = (parsed >> 8) & 255, cb = parsed & 255;
  BK_COL[0] = 'rgba(' + cr + ',' + cg + ',' + cb + ',0.16)';
  BK_COL[1] = 'rgba(' + cr + ',' + cg + ',' + cb + ',0.88)';
  BK_COL[5] = 'rgba(' + cr + ',' + cg + ',' + cb + ',0.18)';
  ringStrokeCol = 'rgba(' + cr + ',' + cg + ',' + cb + ',0.44)';
  for (var tr = 0; tr < TOPO_RINGS; tr++) {
    var al = 0.045 + (1 - tr / TOPO_RINGS) * 0.11;
    TOPO_COL[tr] = (tr % 3 === 2) ? ('rgba(56,189,248,' + (al * 0.72).toFixed(3) + ')') : ('rgba(' + cr + ',' + cg + ',' + cb + ',' + al.toFixed(3) + ')');
  }
  auraCtx.clearRect(0, 0, 256, 256);
  var gr = auraCtx.createRadialGradient(128, 128, 18, 128, 128, 128);
  gr.addColorStop(0, 'rgba(6,5,16,0.92)');
  gr.addColorStop(0.32, 'rgba(' + cr + ',' + cg + ',' + cb + ',0.24)');
  gr.addColorStop(0.58, 'rgba(56,189,248,0.14)');
  gr.addColorStop(0.82, 'rgba(232,121,249,0.06)');
  gr.addColorStop(1, 'rgba(6,5,16,0)');
  auraCtx.fillStyle = gr; auraCtx.fillRect(0, 0, 256, 256);
}
rebuildAccent('#8b5cf6'); lastAccHex = '#8b5cf6';

function pushDot(bk, x, y, r) {
  var cnt = bCnt[bk];
  if (cnt >= MAX_DOTS) return;
  var off = bk * MAX_DOTS + cnt;
  bX[off] = x; bY[off] = y; bR[off] = r;
  bCnt[bk] = cnt + 1;
}

var simT = 0, sBass = 0;

function loop(now) {
  window.__aura.rafId = requestAnimationFrame(loop);
  if (!window.__auraShouldRender(now)) return;
  if (W <= 0 || H <= 0) return;

  var p = window.__aura.params || {};
  var acc = p.accentColor || '#8b5cf6';
  if (acc !== lastAccHex) { lastAccHex = acc; rebuildAccent(acc); }
  var spd = p.speed !== undefined ? p.speed : 1.0;
  var boost = p.audioBoost !== undefined ? p.audioBoost : 1.4;
  var dt = window.__aura.dt || 0.016667;

  var aud = window.__aura.audio;
  var bands = (aud && aud.bands) || null;
  var rawBass = ((aud && aud.bass) || 0) * boost;
  if (rawBass > 2.2) rawBass = 2.2;

  var atk = 1 - Math.exp(-26 * dt), rel = 1 - Math.exp(-8.5 * dt);
  sBass += (rawBass - sBass) * (rawBass > sBass ? atk : rel);
  simT += dt * (0.75 + sBass * 0.45) * spd;

  var peakDecay = 0.58 * dt;
  for (var b = 0; b < 32; b++) {
    var idle = 0.09 + 0.055 * Math.sin(simT * 1.45 + b * 0.28) + 0.035 * Math.cos(simT * 2.15 - b * 0.42);
    var v = (bands ? (bands[b] || 0) : 0) * boost;
    // Slight high-frequency lift so treble LEDs shimmer crisply alongside bass
    v *= (0.92 + (b / 31) * 0.42);
    if (v < idle) v = idle;
    if (v > 1.0) v = 1.0;
    sBands[b] += (v - sBands[b]) * (v > sBands[b] ? atk : rel);
    if (sBands[b] >= pBands[b]) pBands[b] = sBands[b];
    else { pBands[b] -= peakDecay; if (pBands[b] < sBands[b]) pBands[b] = sBands[b]; }
  }

  var w = W, h = H, minD = Math.min(w, h);
  var mx = (window.__aura.mouse.x - 0.5), my = (window.__aura.mouse.y - 0.5);
  var cx = w * 0.5 + mx * 24, cy = h * 0.46 + my * 20;
  var topoCx = w * 0.5 - mx * 18, topoCy = h * 0.46 - my * 16;

  // 1. Deep Midnight Violet backdrop
  ctx.globalCompositeOperation = 'source-over';
  ctx.fillStyle = '#060510';
  ctx.fillRect(0, 0, w, h);

  // 2. Dark topographic contour rings (trig-free inner loop via harmonic LUTs!)
  ctx.lineWidth = 1.15;
  var topoBase = minD * 0.16;
  var topoStep = minD * 0.068;
  for (var tr = 0; tr < TOPO_RINGS; tr++) {
    var r0 = topoBase + tr * topoStep + sBass * (8 + tr * 3.2);
    var ph2 = simT * (0.38 + tr * 0.04) + tr * 0.9;
    var ph3 = -simT * (0.29 + tr * 0.03) + tr * 1.4;
    var ph5 = simT * 0.52 - tr * 0.7;
    var c2p = Math.cos(ph2), s2p = Math.sin(ph2);
    var c3p = Math.cos(ph3), s3p = Math.sin(ph3);
    var c5p = Math.cos(ph5), s5p = Math.sin(ph5);
    var a2 = (0.048 + tr * 0.009) * r0;
    var a3 = (0.032 + tr * 0.007) * r0;
    var a5 = (0.014 + sBass * 0.022) * r0;

    ctx.strokeStyle = TOPO_COL[tr];
    ctx.beginPath();
    for (var ti = 0; ti < TOPO_PTS; ti++) {
      var w2 = tSin2[ti] * c2p + tCos2[ti] * s2p;
      var w3 = tSin3[ti] * c3p + tCos3[ti] * s3p;
      var w5 = tSin5[ti] * c5p + tCos5[ti] * s5p;
      var rr = r0 + w2 * a2 + w3 * a3 + w5 * a5;
      var tx = topoCx + tCos1[ti] * rr * 1.14;
      var ty = topoCy + tSin1[ti] * rr * 0.92;
      if (ti === 0) ctx.moveTo(tx, ty); else ctx.lineTo(tx, ty);
    }
    ctx.closePath();
    ctx.stroke();
  }

  // 3. Ambient central radial aura breathing with bass
  var auraR = minD * (0.38 + sBass * 0.09);
  ctx.drawImage(auraCv, cx - auraR, cy - auraR, auraR * 2, auraR * 2);

  // Subtle precision inner core rings
  var innerR = minD * (0.145 + sBass * 0.012);
  ctx.strokeStyle = ringStrokeCol;
  ctx.lineWidth = 1.4;
  ctx.beginPath();
  ctx.arc(cx, cy, innerR - 6, 0, 6.2831853);
  ctx.stroke();
  ctx.strokeStyle = 'rgba(56,189,248,0.28)';
  ctx.lineWidth = 1.0;
  ctx.beginPath();
  ctx.arc(cx, cy, innerR - 14, 0, 6.2831853);
  ctx.stroke();

  // 4. Populate 64 radial spokes x 18 concentric LED dots into color buckets
  bCnt.fill(0);
  var ringGap = minD * 0.0112;
  var dotBase = Math.max(1.4, minD * 0.0024);
  var rotAng = simT * 0.08 + mx * 0.24;
  var rCos = Math.cos(rotAng), rSin = Math.sin(rotAng);

  for (var s = 0; s < SPOKES; s++) {
    var bi = spBand[s];
    var amp = sBands[bi];
    var pk = pBands[bi];
    var lit = Math.floor(amp * RINGS);
    if (lit < 1) lit = 1;
    if (lit > RINGS) lit = RINGS;
    var pkRing = Math.min(RINGS - 1, Math.floor(pk * RINGS));

    // Rotate spoke unit vector via precomputed LUT + frame angle
    var ux = spCos[s] * rCos - spSin[s] * rSin;
    var uy = spCos[s] * rSin + spSin[s] * rCos;

    for (var r = 0; r < RINGS; r++) {
      var dist = innerR + r * ringGap;
      var dx = cx + ux * dist;
      var dy = cy + uy * dist;
      var dr = dotBase * (0.85 + (r / RINGS) * 0.65);

      if (r < lit) {
        var ratio = r / (RINGS - 1);
        var bk = ratio < 0.42 ? 1 : (ratio < 0.72 ? 2 : (ratio < 0.90 ? 3 : 4));
        pushDot(bk, dx, dy, dr * (1.0 + amp * 0.28));
        if (r === lit - 1 && lit >= 6) {
          pushDot(bk >= 3 ? 6 : 5, dx, dy, dr * 3.1);
        }
      } else if (r === pkRing && pk > 0.26) {
        pushDot(4, dx, dy, dr * 1.15);
        pushDot(6, dx, dy, dr * 3.4);
      } else if (r < 7 || (r % 3 === 0)) {
        pushDot(0, dx, dy, dr * 0.68);
      }
    }
  }

  // 5. Bottom subtle dot-matrix spectrum wave (64 columns x 9 rows)
  var waveW = Math.min(w * 0.76, 1180);
  var startX = (w - waveW) * 0.5;
  var colStep = waveW / (COLS - 1);
  var rowStep = Math.max(6.5, minD * 0.0095);
  var baseY = h - 22;
  var wDotR = Math.max(1.3, minD * 0.0021);

  for (var c = 0; c < COLS; c++) {
    var cbi = c < 32 ? (31 - c) : (c - 32);
    var camp = sBands[cbi];
    var cLit = Math.floor(camp * ROWS);
    if (cLit < 1) cLit = 1;
    if (cLit > ROWS) cLit = ROWS;
    var wx = startX + c * colStep;
    for (var rw = 0; rw < ROWS; rw++) {
      var wy = baseY - rw * rowStep;
      if (rw < cLit) {
        var rRat = rw / (ROWS - 1);
        var wbk = rRat < 0.45 ? 1 : (rRat < 0.78 ? 2 : 3);
        pushDot(wbk, wx, wy, wDotR * (0.9 + rRat * 0.35));
        if (rw === cLit - 1 && cLit >= 4) {
          pushDot(wbk >= 3 ? 6 : 5, wx, wy, wDotR * 2.9);
        }
      } else if (rw < 3) {
        pushDot(0, wx, wy, wDotR * 0.62);
      }
    }
  }

  // 6. Flush soft additive blooms first (buckets 5 & 6), then crisp LED dots (buckets 0..4)
  ctx.globalCompositeOperation = 'lighter';
  for (var gb = 5; gb < BK; gb++) {
    var gCnt = bCnt[gb];
    if (gCnt === 0) continue;
    ctx.fillStyle = BK_COL[gb];
    ctx.beginPath();
    var gBase = gb * MAX_DOTS;
    for (var k = 0; k < gCnt; k++) {
      var go = gBase + k, gx = bX[go], gy = bY[go], gr = bR[go];
      ctx.moveTo(gx + gr, gy);
      ctx.arc(gx, gy, gr, 0, 6.2831853);
    }
    ctx.fill();
  }

  ctx.globalCompositeOperation = 'source-over';
  for (var bk = 0; bk < 5; bk++) {
    var cnt = bCnt[bk];
    if (cnt === 0) continue;
    ctx.fillStyle = BK_COL[bk];
    ctx.beginPath();
    var base = bk * MAX_DOTS;
    for (var m = 0; m < cnt; m++) {
      var o = base + m, px = bX[o], py = bY[o], pr = bR[o];
      ctx.moveTo(px + pr, py);
      ctx.arc(px, py, pr, 0, 6.2831853);
    }
    ctx.fill();
  }
}
requestAnimationFrame(loop);
</script></body></html>";
        }
    }
}
