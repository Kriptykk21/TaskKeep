// Small helpers that the C# code calls through IJSRuntime.
//
// The camera (dragging and zooming the town) lives here in JavaScript on purpose:
// it changes many times per second, and doing it in C# would make Blazor redraw
// the whole town each time. Here it only changes one CSS transform.
(function () {
    const MIN_ZOOM = 0.7;
    const MAX_ZOOM = 2.5;
    const DRAG_THRESHOLD = 6; // pixels a finger or mouse must move before it counts as dragging

    const camera = { x: 0, y: 0, zoom: 1 };

    let field = null;   // the full-screen .town-field
    let scene = null;   // the .town-scene inside it, which we move and scale
    const pointers = new Map(); // fingers / mouse currently pressed: id → {x, y}
    let drag = null;    // where a one-finger drag started
    let pinch = null;   // the last two-finger distance and midpoint
    let moved = false;
    let suppressClick = false;
    let windowListenersAdded = false;

    const clamp = (value, min, max) => Math.min(max, Math.max(min, value));

    // Puts the scene where the camera says, and lines the grass pattern up with it.
    function apply() {
        if (!field || !scene) return;

        scene.style.transform =
            `translateX(-50%) translate(${camera.x}px, ${camera.y}px) scale(${camera.zoom})`;

        const style = getComputedStyle(field);
        const tiles = parseFloat(style.getPropertyValue('--tiles')) || 8;
        const faceTop = parseFloat(style.getPropertyValue('--face-top')) || 0;
        const width = scene.offsetWidth;                // width before zooming
        const sceneRect = scene.getBoundingClientRect(); // where it is after moving and zooming
        const fieldRect = field.getBoundingClientRect();
        const tile = (width / tiles) * camera.zoom;

        field.style.backgroundSize = `${tile}px ${tile / 2}px`;
        field.style.backgroundPosition =
            `${sceneRect.left - fieldRect.left + sceneRect.width / 2 - tile / 2}px ` +
            `${sceneRect.top - fieldRect.top + width * faceTop * camera.zoom}px`;
    }

    // Don't let the town drift completely off the screen.
    function keepInView() {
        const w = scene.offsetWidth * camera.zoom;
        const h = scene.offsetHeight * camera.zoom;
        camera.x = clamp(camera.x, -w, w);
        camera.y = clamp(camera.y, -h, h);
    }

    // Zooms so that the point under (screenX, screenY) stays under the finger or mouse.
    function zoomAt(screenX, screenY, newZoom) {
        newZoom = clamp(newZoom, MIN_ZOOM, MAX_ZOOM);
        const rect = scene.getBoundingClientRect();
        const factor = 1 - newZoom / camera.zoom;
        camera.x += (screenX - rect.left) * factor;
        camera.y += (screenY - rect.top) * factor;
        camera.zoom = newZoom;
        keepInView();
        apply();
    }

    function twoFingers() {
        const [a, b] = [...pointers.values()];
        return {
            distance: Math.hypot(a.x - b.x, a.y - b.y) || 1,
            midX: (a.x + b.x) / 2,
            midY: (a.y + b.y) / 2
        };
    }

    function onPointerDown(e) {
        const onPlaceLayer = e.target.closest('.place-layer') !== null;

        if (e.pointerType === 'mouse') {
            // Normal mode: drag with the left button. Placement mode: the left button places,
            // so drag the map with the middle or right button instead.
            const panButton = onPlaceLayer ? (e.button === 1 || e.button === 2) : e.button === 0;
            if (!panButton) return;
        }

        pointers.set(e.pointerId, { x: e.clientX, y: e.clientY });

        if (pointers.size === 1) {
            moved = false;
            // Placement mode on a phone: one finger moves the ghost, not the map.
            drag = (onPlaceLayer && e.pointerType !== 'mouse')
                ? null
                : { x: e.clientX, y: e.clientY, cameraX: camera.x, cameraY: camera.y };
        } else if (pointers.size === 2) {
            drag = null;
            pinch = twoFingers();
            moved = true;
        }
    }

    function onPointerMove(e) {
        if (!pointers.has(e.pointerId)) return;
        pointers.set(e.pointerId, { x: e.clientX, y: e.clientY });

        if (pinch && pointers.size >= 2) {
            // Two fingers: zoom by how far apart they are, and move with their midpoint.
            const now = twoFingers();
            zoomAt(now.midX, now.midY, camera.zoom * (now.distance / pinch.distance));
            camera.x += now.midX - pinch.midX;
            camera.y += now.midY - pinch.midY;
            keepInView();
            apply();
            pinch = now;
            return;
        }

        if (drag) {
            const dx = e.clientX - drag.x;
            const dy = e.clientY - drag.y;
            if (!moved && Math.hypot(dx, dy) < DRAG_THRESHOLD) return; // still a tap
            moved = true;
            field.classList.add('dragging');
            camera.x = drag.cameraX + dx;
            camera.y = drag.cameraY + dy;
            keepInView();
            apply();
        }
    }

    function onPointerUp(e) {
        if (!pointers.delete(e.pointerId)) return;

        if (pointers.size < 2) pinch = null;
        if (pointers.size === 0) {
            drag = null;
            if (field) field.classList.remove('dragging');
            // A drag ends with a "click" from the browser. Swallow it, so dragging over
            // a building doesn't also open its panel.
            if (moved) {
                suppressClick = true;
                setTimeout(() => { suppressClick = false; }, 300);
            }
        } else {
            drag = null; // one finger left after a pinch: wait for it to lift
        }
    }

    function onClickCapture(e) {
        if (suppressClick && field && field.contains(e.target)) {
            e.stopPropagation();
            e.preventDefault();
            suppressClick = false;
        }
    }

    function onWheel(e) {
        e.preventDefault(); // don't scroll the page
        zoomAt(e.clientX, e.clientY, camera.zoom * Math.exp(-e.deltaY * 0.0015));
    }

    // ---------- Sounds ----------
    // Every sound is made in code with the Web Audio API, so there are no sound files to load or licence.
    // Phones only allow sound after the player has tapped something; the first sound after a tap
    // "wakes up" the audio, and after that it keeps working.
    const MUTE_KEY = 'taskkeep-muted';
    let audio = null;
    let master = null;
    let muted = readMuted();

    function readMuted() {
        try { return localStorage.getItem(MUTE_KEY) === '1'; }
        catch { return false; }   // private mode or blocked storage: just not muted
    }

    function getAudio() {
        if (!audio) {
            const AudioContext = window.AudioContext || window.webkitAudioContext;
            if (!AudioContext) return null;
            audio = new AudioContext();
            master = audio.createGain();
            master.gain.value = 0.6;          // overall volume
            master.connect(audio.destination);
        }
        if (audio.state === 'suspended') audio.resume();
        return audio;
    }

    // One note: a frequency (optionally sliding to another), with a quick fade in and out.
    function tone(ctx, { freq, start = 0, length = 0.15, type = 'sine', volume = 0.3, slideTo = null }) {
        const at = ctx.currentTime + start;
        const osc = ctx.createOscillator();
        const gain = ctx.createGain();
        osc.type = type;
        osc.frequency.setValueAtTime(freq, at);
        if (slideTo) osc.frequency.exponentialRampToValueAtTime(slideTo, at + length);
        gain.gain.setValueAtTime(0.0001, at);
        gain.gain.exponentialRampToValueAtTime(volume, at + 0.01);
        gain.gain.exponentialRampToValueAtTime(0.0001, at + length);
        osc.connect(gain).connect(master);
        osc.start(at);
        osc.stop(at + length + 0.05);
    }

    // A short burst of noise through a filter: rustling, chopping, dust.
    function noise(ctx, { start = 0, length = 0.2, filter = 'lowpass', freq = 1200, volume = 0.25 }) {
        const at = ctx.currentTime + start;
        const buffer = ctx.createBuffer(1, Math.ceil(ctx.sampleRate * length), ctx.sampleRate);
        const data = buffer.getChannelData(0);
        for (let i = 0; i < data.length; i++) data[i] = Math.random() * 2 - 1;

        const source = ctx.createBufferSource();
        const shape = ctx.createBiquadFilter();
        const gain = ctx.createGain();
        source.buffer = buffer;
        shape.type = filter;
        shape.frequency.value = freq;
        gain.gain.setValueAtTime(volume, at);
        gain.gain.exponentialRampToValueAtTime(0.0001, at + length);
        source.connect(shape).connect(gain).connect(master);
        source.start(at);
    }

    // The sound effects, by name. The names match the Sound enum in Sfx.cs.
    const sounds = {
        tap: (c) => tone(c, { freq: 620, length: 0.06, type: 'triangle', volume: 0.15 }),

        coin: (c) => {
            tone(c, { freq: 988, length: 0.08, type: 'square', volume: 0.12 });
            tone(c, { freq: 1319, start: 0.07, length: 0.3, type: 'square', volume: 0.12 });
        },

        build: (c) => {
            noise(c, { length: 0.25, freq: 600, volume: 0.35 });                     // dust
            tone(c, { freq: 180, length: 0.18, slideTo: 70, volume: 0.4 });           // thump
            tone(c, { freq: 420, start: 0.16, length: 0.06, type: 'triangle', volume: 0.2 }); // knock
            tone(c, { freq: 420, start: 0.28, length: 0.06, type: 'triangle', volume: 0.2 }); // knock
        },

        upgrade: (c) => {
            [523, 659, 784, 1047].forEach((freq, i) =>
                tone(c, { freq, start: i * 0.08, length: 0.22, type: 'triangle', volume: 0.22 }));
        },

        harvest: (c) => {
            noise(c, { length: 0.18, filter: 'bandpass', freq: 3000, volume: 0.2 });  // rustle
            tone(c, { freq: 988, start: 0.1, length: 0.08, type: 'square', volume: 0.1 });
            tone(c, { freq: 1319, start: 0.17, length: 0.3, type: 'square', volume: 0.1 });
        },

        clear: (c) => {
            noise(c, { length: 0.12, filter: 'highpass', freq: 1500, volume: 0.3 });  // chop
            noise(c, { start: 0.12, length: 0.3, freq: 500, volume: 0.25 });          // falling
        },

        error: (c) => {
            tone(c, { freq: 220, length: 0.12, type: 'triangle', volume: 0.2 });
            tone(c, { freq: 196, start: 0.1, length: 0.16, type: 'triangle', volume: 0.2 });
        },

        fail: (c) => {
            tone(c, { freq: 392, length: 0.25, type: 'sawtooth', volume: 0.08, slideTo: 330 });
            tone(c, { freq: 330, start: 0.22, length: 0.5, type: 'sawtooth', volume: 0.08, slideTo: 196 });
        },

        fanfare: (c) => {
            [523, 659, 784].forEach((freq, i) =>
                tone(c, { freq, start: i * 0.12, length: 0.14, type: 'square', volume: 0.1 }));
            tone(c, { freq: 1047, start: 0.36, length: 0.6, type: 'square', volume: 0.12 });
        },

        // Three soft rising notes: the focus timer's bell.
        chime: (c) => {
            [660, 880, 990].forEach((freq, i) =>
                tone(c, { freq, start: i * 0.22, length: 0.7, volume: 0.25 }));
        }
    };

    function play(name) {
        if (muted) return;
        const ctx = getAudio();
        const sound = sounds[name];
        if (!ctx || !sound) return;
        sound(ctx);

        // A tiny buzz on phones that support it (Android; iPhones ignore it).
        if ((name === 'coin' || name === 'build' || name === 'upgrade') && navigator.vibrate) {
            navigator.vibrate(12);
        }
    }

    window.taskKeep = {
        // Sounds. "play" is used for everything; "chime" and "unlockSound" stay for the focus page.
        play: play,
        chime: () => play('chime'),
        unlockSound: () => { if (!muted) getAudio(); },

        isMuted: () => muted,

        // Switches the sound on or off, remembers it on this device, and returns the new state.
        toggleMute: () => {
            muted = !muted;
            try { localStorage.setItem(MUTE_KEY, muted ? '1' : '0'); } catch { }
            if (!muted) play('tap');   // a small "on" sound, so you know it worked
            return muted;
        },

        // Where an element is on the screen right now: [left, top, width, height] in CSS pixels.
        rect: (element) => {
            const r = element.getBoundingClientRect();
            return [r.left, r.top, r.width, r.height];
        },

        // Called by TownScene after it is drawn. Connects the camera to the town.
        initCamera: (fieldElement) => {
            if (!fieldElement) return;

            if (fieldElement !== field) {
                field = fieldElement;
                scene = field.querySelector('.town-scene');
                field.addEventListener('pointerdown', onPointerDown);
                field.addEventListener('wheel', onWheel, { passive: false });
                field.addEventListener('contextmenu', (e) => e.preventDefault());
            }

            if (!windowListenersAdded) {
                window.addEventListener('pointermove', onPointerMove);
                window.addEventListener('pointerup', onPointerUp);
                window.addEventListener('pointercancel', onPointerUp);
                window.addEventListener('click', onClickCapture, true);
                window.addEventListener('resize', apply);
                windowListenersAdded = true;
            }

            apply();
        },

        // Called by the 🧭 button: back to the start view.
        resetCamera: () => {
            camera.x = 0;
            camera.y = 0;
            camera.zoom = 1;
            apply();
        }
    };
})();