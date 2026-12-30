// Small helpers that the C# code calls through IJSRuntime.
//
// The camera (dragging and zooming the town) lives here in JavaScript on purpose:
// it changes many times per second, and doing it in C# would make Blazor redraw
// the whole town each time. Here it only changes one CSS transform.
(function () {
    const MAX_ZOOM = 2.5;     // for the 8 × 8 land; bigger land can be zoomed in further
    const EDGE = 70;          // how far (in pixels) the edge of the town may be pulled into the screen
    const TOP_BAR = 84;       // the space the banner needs at the top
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
    let started = false;   // true after the first start view; later the camera stays where it was

    const clamp = (value, min, max) => Math.min(max, Math.max(min, value));

    // Puts the scene where the camera says, and lines the grass pattern up with it.
    function apply() {
        if (!field || !scene) return;

        scene.style.transform =
            `translateX(-50%) translate(${camera.x}px, ${camera.y}px) scale(${camera.zoom})`;
        scene.style.setProperty('--camera-zoom', camera.zoom);

        const style = getComputedStyle(field);
        const tiles = tileCount();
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

    // How many tiles wide the land is (TownScene.razor writes it into the page).
    function tileCount() {
        return parseFloat(getComputedStyle(field).getPropertyValue('--tiles')) || 8;
    }

    // Zooming out stops when the whole town fits on the screen. At zoom 1 it already does;
    // only on a very low screen (a phone held sideways) it has to be a bit smaller.
    function minZoom() {
        return Math.min(1, (field.clientHeight - TOP_BAR - 20) / scene.offsetHeight);
    }

    function maxZoom() {
        return MAX_ZOOM * tileCount() / 8;
    }

    // Dragging stops at the edge of the town.
    function keepInView() {
        const left = keepSide(scene.offsetLeft - scene.offsetWidth / 2 + camera.x,
            scene.offsetWidth * camera.zoom, field.clientWidth, EDGE);
        const top = keepSide(scene.offsetTop + camera.y,
            scene.offsetHeight * camera.zoom, field.clientHeight, TOP_BAR);

        camera.x = left - (scene.offsetLeft - scene.offsetWidth / 2);
        camera.y = top - scene.offsetTop;
    }

    // One direction of keepInView: where the town may start, if it is this long and the screen that long.
    // A small town stays completely on the screen; a big one always covers it (except for the margin).
    function keepSide(start, townLength, screenLength, margin) {
        const a = margin;
        const b = screenLength - margin - townLength;
        return clamp(start, Math.min(a, b), Math.max(a, b));
    }

    // After the screen changed (turned phone, resized window): back inside the limits.
    function fitAndApply() {
        if (!field || !scene) return;
        camera.zoom = clamp(camera.zoom, minZoom(), maxZoom());
        keepInView();
        apply();
    }

    // The start view. The first land fits on the screen completely. Bigger land would make everything
    // tiny, so there we start closer, with the buildings in the middle of the screen.
    function goHome() {
        camera.x = 0;
        camera.y = 0;
        camera.zoom = tileCount() / 8;
        apply();

        if (camera.zoom > 1) {
            const middle = middleOfTown();
            const screen = field.getBoundingClientRect();
            camera.x += screen.left + screen.width / 2 - middle.x;
            camera.y += screen.top + screen.height / 2 - middle.y;
        }

        fitAndApply();
    }

    // Where the middle of all buildings is on the screen right now (or of the land, without buildings).
    function middleOfTown() {
        const boxes = [...scene.querySelectorAll('.town-building, .building-label')]
            .map(building => building.getBoundingClientRect());
        if (boxes.length === 0) boxes.push(scene.getBoundingClientRect());

        const x = boxes.map(box => box.left + box.width / 2);
        const y = boxes.map(box => box.top + box.height / 2);
        return {
            x: (Math.min(...x) + Math.max(...x)) / 2,
            y: (Math.min(...y) + Math.max(...y)) / 2
        };
    }

    // Zooms so that the point under (screenX, screenY) stays under the finger or mouse.
    function zoomAt(screenX, screenY, newZoom) {
        newZoom = clamp(newZoom, minZoom(), maxZoom());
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
    // They imitate medieval instruments: lute, bells, drum, horn, and wood and metal.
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
            // On an iPhone: mix with other apps, so your own music or podcast keeps playing.
            if (navigator.audioSession) navigator.audioSession.type = 'ambient';
            master = audio.createGain();
            master.gain.value = 0.6;          // overall volume
            master.connect(audio.destination);
        }
        if (audio.state === 'suspended') audio.resume();
        return audio;
    }

    // ---------- The instruments ----------
    // Medieval sounds are built from four "instruments": a plucked lute string, bells,
    // wood and metal knocks, and a horn. All of them are made in code.

    // Note names → frequencies (D Dorian, a very medieval-sounding scale).
    const N = {
        D3: 146.83, A3: 220.00, C4: 261.63, D4: 293.66, E4: 329.63, F4: 349.23, G4: 392.00,
        A4: 440.00, C5: 523.25, D5: 587.33, E5: 659.25, F5: 698.46, A5: 880.00
    };

    // A plucked string (the "Karplus-Strong" trick): a short burst of noise goes round a tiny loop,
    // getting softer each time. That loop rings like a lute or harp string.
    // The finished notes are kept, so each note is only worked out once.
    const pluckCache = new Map();

    function pluckBuffer(ctx, freq, length) {
        const key = `${freq}-${length}`;
        if (pluckCache.has(key)) return pluckCache.get(key);

        const rate = ctx.sampleRate;
        const buffer = ctx.createBuffer(1, Math.ceil(rate * length), rate);
        const out = buffer.getChannelData(0);
        const period = Math.max(2, Math.round(rate / freq));
        const loop = new Float32Array(period);

        // The pluck: soft noise (smoothed a little, so it sounds like gut, not steel).
        let last = 0;
        for (let i = 0; i < period; i++) {
            last = last * 0.5 + (Math.random() * 2 - 1) * 0.5;
            loop[i] = last;
        }

        // Each round the string loses a little energy and brightness.
        let index = 0;
        for (let i = 0; i < out.length; i++) {
            const next = (index + 1) % period;
            out[i] = loop[index];
            loop[index] = 0.996 * 0.5 * (loop[index] + loop[next]);
            index = next;
        }

        pluckCache.set(key, buffer);
        return buffer;
    }

    // out: where the sound goes. Sounds go to the speakers, music goes through its own volume first.
    function pluck(ctx, { note, start = 0, length = 1.2, volume = 0.5, tone = 2800, out = master }) {
        const at = ctx.currentTime + start;
        const source = ctx.createBufferSource();
        const warm = ctx.createBiquadFilter();
        const gain = ctx.createGain();
        source.buffer = pluckBuffer(ctx, note, length);
        // The loop is a whole number of samples long, so the string is a tiny bit out of tune. Correct that.
        source.playbackRate.value = note * (Math.round(ctx.sampleRate / note) + 0.5) / ctx.sampleRate;
        warm.type = 'lowpass';
        warm.frequency.value = tone;          // lower = darker, softer string
        gain.gain.setValueAtTime(volume, at);
        gain.gain.exponentialRampToValueAtTime(0.0001, at + length);
        source.connect(warm).connect(gain).connect(out);
        source.start(at);
    }

    // A bell: real bells ring at several pitches at once that don't fit a normal scale.
    // These ratios give a church-bell or hand-bell sound.
    function bell(ctx, { freq, start = 0, length = 1.5, volume = 0.25 }) {
        const at = ctx.currentTime + start;
        [[1, 1], [2.0, 0.6], [2.76, 0.4], [5.4, 0.25], [8.93, 0.12]].forEach(([ratio, level]) => {
            const osc = ctx.createOscillator();
            const gain = ctx.createGain();
            osc.frequency.value = freq * ratio;
            gain.gain.setValueAtTime(0.0001, at);
            gain.gain.exponentialRampToValueAtTime(volume * level, at + 0.005);
            // Higher partials fade faster, like a real bell.
            gain.gain.exponentialRampToValueAtTime(0.0001, at + length / ratio ** 0.5);
            osc.connect(gain).connect(master);
            osc.start(at);
            osc.stop(at + length + 0.05);
        });
    }

    // A short burst of noise through a filter: rustling, chopping, dust.
    function noise(ctx, { start = 0, length = 0.2, filter = 'lowpass', freq = 1200, volume = 0.25, out = master }) {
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
        source.connect(shape).connect(gain).connect(out);
        source.start(at);
    }

    // A knock on wood: a very short, falling note plus a click.
    function knock(ctx, { start = 0, freq = 320, volume = 0.4 }) {
        const at = ctx.currentTime + start;
        const osc = ctx.createOscillator();
        const gain = ctx.createGain();
        osc.type = 'triangle';
        osc.frequency.setValueAtTime(freq, at);
        osc.frequency.exponentialRampToValueAtTime(freq * 0.55, at + 0.08);
        gain.gain.setValueAtTime(volume, at);
        gain.gain.exponentialRampToValueAtTime(0.0001, at + 0.1);
        osc.connect(gain).connect(master);
        osc.start(at);
        osc.stop(at + 0.12);
        noise(ctx, { start, length: 0.03, filter: 'bandpass', freq: 2200, volume: volume * 0.5 });
    }

    // A low drum (a medieval tabor): a deep note that drops in pitch.
    function drum(ctx, { start = 0, volume = 0.5, out = master }) {
        const at = ctx.currentTime + start;
        const osc = ctx.createOscillator();
        const gain = ctx.createGain();
        osc.frequency.setValueAtTime(120, at);
        osc.frequency.exponentialRampToValueAtTime(55, at + 0.25);
        gain.gain.setValueAtTime(volume, at);
        gain.gain.exponentialRampToValueAtTime(0.0001, at + 0.35);
        osc.connect(gain).connect(out);
        osc.start(at);
        osc.stop(at + 0.4);
        noise(ctx, { start, length: 0.08, freq: 900, volume: volume * 0.4, out });
    }

    // A horn: a buzzy note through a filter that opens as it is blown, with a little wobble.
    function horn(ctx, { note, start = 0, length = 0.4, volume = 0.18, out = master }) {
        const at = ctx.currentTime + start;
        const osc = ctx.createOscillator();
        const wobble = ctx.createOscillator();
        const wobbleDepth = ctx.createGain();
        const filter = ctx.createBiquadFilter();
        const gain = ctx.createGain();

        osc.type = 'sawtooth';
        osc.frequency.value = note;
        wobble.frequency.value = 5;           // vibrato speed
        wobbleDepth.gain.value = note * 0.006; // vibrato depth
        wobble.connect(wobbleDepth).connect(osc.frequency);

        filter.type = 'lowpass';
        filter.Q.value = 2;
        filter.frequency.setValueAtTime(note * 1.5, at);
        filter.frequency.linearRampToValueAtTime(note * 4, at + 0.08);
        filter.frequency.linearRampToValueAtTime(note * 2.5, at + length);

        gain.gain.setValueAtTime(0.0001, at);
        gain.gain.exponentialRampToValueAtTime(volume, at + 0.05);
        gain.gain.setValueAtTime(volume, at + length - 0.08);
        gain.gain.exponentialRampToValueAtTime(0.0001, at + length);

        osc.connect(filter).connect(gain).connect(out);
        osc.start(at);
        wobble.start(at);
        osc.stop(at + length + 0.05);
        wobble.stop(at + length + 0.05);
    }

    // The sound effects, by name. The names match the Sound enum in Sfx.cs.
    const sounds = {
        // A soft, high lute note.
        tap: (c) => pluck(c, { note: N.D5, length: 0.35, volume: 0.25, tone: 2200 }),

        // Two coins clinking together.
        coin: (c) => {
            bell(c, { freq: 2637, length: 0.35, volume: 0.12 });
            bell(c, { freq: 3136, start: 0.09, length: 0.5, volume: 0.1 });
        },

        // A hammer on wood: a drum thump for the foundation, then two carpenter's knocks.
        build: (c) => {
            drum(c, { volume: 0.5 });
            noise(c, { length: 0.3, freq: 500, volume: 0.25 });   // dust
            knock(c, { start: 0.18, freq: 340 });
            knock(c, { start: 0.34, freq: 300 });
        },

        // A rising lute run.
        upgrade: (c) => {
            [N.D4, N.F4, N.A4, N.C5, N.D5].forEach((note, i) =>
                pluck(c, { note, start: i * 0.09, length: 1.4, volume: 0.4 }));
        },

        // Rustling sheaves, two lute notes and a coin.
        harvest: (c) => {
            noise(c, { length: 0.25, filter: 'bandpass', freq: 3200, volume: 0.18 });
            pluck(c, { note: N.A4, start: 0.08, length: 0.9, volume: 0.35 });
            pluck(c, { note: N.D5, start: 0.18, length: 1.1, volume: 0.35 });
            bell(c, { freq: 2637, start: 0.3, length: 0.4, volume: 0.08 });
        },

        // Two axe chops, then the tree falling into the leaves.
        clear: (c) => {
            knock(c, { freq: 260, volume: 0.45 });
            noise(c, { length: 0.06, filter: 'highpass', freq: 2500, volume: 0.3 });
            knock(c, { start: 0.2, freq: 240, volume: 0.45 });
            noise(c, { start: 0.2, length: 0.06, filter: 'highpass', freq: 2500, volume: 0.3 });
            noise(c, { start: 0.38, length: 0.45, freq: 700, volume: 0.25 });
        },

        // A muted, low lute "uh-uh".
        error: (c) => {
            pluck(c, { note: N.A3, length: 0.3, volume: 0.35, tone: 1200 });
            pluck(c, { note: N.G4 / 2, start: 0.12, length: 0.4, volume: 0.35, tone: 1200 });
        },

        // A slow, sad bell toll.
        fail: (c) => {
            bell(c, { freq: N.D3, length: 2.2, volume: 0.22 });
            pluck(c, { note: N.F4, start: 0.1, length: 1.2, volume: 0.2, tone: 1500 });
            pluck(c, { note: N.D4, start: 0.45, length: 1.5, volume: 0.2, tone: 1500 });
        },

        // A herald's horn with a drum: "ta-ta-taaa!"
        fanfare: (c) => {
            drum(c, { volume: 0.4 });
            horn(c, { note: N.D4, length: 0.18 });
            horn(c, { note: N.D4, start: 0.2, length: 0.18 });
            horn(c, { note: N.A4, start: 0.4, length: 0.22 });
            drum(c, { start: 0.62, volume: 0.45 });
            horn(c, { note: N.D5, start: 0.62, length: 0.8, volume: 0.2 });
        },

        // ---------- Celebrations ----------

        // A building reached a new level: a quick lute flourish that lands on a bell.
        levelup: (c) => {
            [N.D4, N.A4, N.F4, N.C5, N.A4, N.D5].forEach((note, i) =>
                pluck(c, { note, start: i * 0.07, length: 1.2, volume: 0.35 }));
            bell(c, { freq: N.D5 * 2, start: 0.45, length: 1.6, volume: 0.14 });
        },

        // Level 5: drums, a horn call and a peal of bells.
        masterwork: (c) => {
            drum(c, { volume: 0.45 });
            drum(c, { start: 0.15, volume: 0.35 });
            horn(c, { note: N.D4, start: 0.1, length: 0.2 });
            horn(c, { note: N.A4, start: 0.32, length: 0.2 });
            horn(c, { note: N.D5, start: 0.54, length: 0.9, volume: 0.2 });
            drum(c, { start: 0.54, volume: 0.5 });
            [N.D5, N.F5, N.A5, N.D5].forEach((freq, i) =>
                bell(c, { freq: freq * 2, start: 0.7 + i * 0.16, length: 1.5, volume: 0.1 }));
        },

        // A habit streak milestone: church bells ringing down the scale.
        streak: (c) => {
            [N.A5, N.F5, N.E5, N.D5].forEach((freq, i) =>
                bell(c, { freq, start: i * 0.22, length: 1.8, volume: 0.16 }));
        },

        // A big quest: a whole shower of coins.
        coins: (c) => {
            for (let i = 0; i < 9; i++) {
                bell(c, {
                    freq: 2300 + Math.random() * 1400,
                    start: i * 0.06 + Math.random() * 0.03,
                    length: 0.35,
                    volume: 0.07
                });
            }
            pluck(c, { note: N.D5, start: 0.55, length: 1, volume: 0.25 });
        },

        // A first time (first building, quest, harvest): a gentle harp run and a bell.
        first: (c) => {
            [N.D4, N.E4, N.F4, N.A4, N.C5, N.D5].forEach((note, i) =>
                pluck(c, { note, start: i * 0.06, length: 1, volume: 0.28, tone: 3500 }));
            bell(c, { freq: N.A5, start: 0.4, length: 1.4, volume: 0.12 });
        },

        // The advisor's greeting: a friendly "da-da-dum" on the lute and a soft bell.
        greet: (c) => {
            pluck(c, { note: N.A4, length: 0.8, volume: 0.32 });
            pluck(c, { note: N.D5, start: 0.14, length: 0.8, volume: 0.32 });
            pluck(c, { note: N.F5, start: 0.28, length: 1.4, volume: 0.32 });
            bell(c, { freq: N.D5 * 2, start: 0.3, length: 1.2, volume: 0.08 });
        },

        // The advisor "talking": a short, low, wobbly voice sound with a random pitch,
        // so his words sound like an old man mumbling (no real speech).
        babble: (c) => {
            const at = c.currentTime;
            const voice = c.createOscillator();
            const mouth = c.createBiquadFilter();
            const gain = c.createGain();
            const pitch = 130 + Math.random() * 70;
            voice.type = 'triangle';
            voice.frequency.setValueAtTime(pitch, at);
            voice.frequency.exponentialRampToValueAtTime(pitch * (0.85 + Math.random() * 0.3), at + 0.07);
            mouth.type = 'bandpass';
            mouth.frequency.value = 700 + Math.random() * 500;   // the "vowel"
            mouth.Q.value = 3;
            gain.gain.setValueAtTime(0.0001, at);
            gain.gain.exponentialRampToValueAtTime(0.5, at + 0.01);
            gain.gain.exponentialRampToValueAtTime(0.0001, at + 0.08);
            voice.connect(mouth).connect(gain).connect(master);
            voice.start(at);
            voice.stop(at + 0.1);
        },

        // Three hand bells: the focus timer's bell.
        chime: (c) => {
            [N.A4, N.D5, N.E5].forEach((freq, i) =>
                bell(c, { freq: freq * 2, start: i * 0.3, length: 1.8, volume: 0.15 }));
        }
    };

    // ---------- Music ----------
    // Seven songs, written for TaskKeep and played by a lute, a wooden flute, a horn and a soft drum:
    // four for the day and three for the evening, one after the other.
    const MUSIC_KEY = 'taskkeep-music-off';
    const MUSIC_VOLUME = 0.75;
    const PAUSE = 2;         // seconds between two tunes, after the last chord has faded
    let musicOn = readMusicOn();
    let tuneBus = null;      // the volume knob of the tune that is playing now, or null
    let musicTimer = null;   // looks every second if the next part has to be written

    function readMusicOn() {
        try { return localStorage.getItem(MUSIC_KEY) !== '1'; }
        catch { return true; }
    }

    // How to read a song. A bar is a chord and a melody: "Dm: D5 3 E5 1 F5 2" means the chord D minor,
    // and the notes D5 for 3 beats, E5 for 1 and F5 for 2.
    //
    // bar:     how many beats a bar has (3 = waltz, 4 = dance or march, 6 = a rolling old dance)
    // beat:    how long one beat is, in seconds
    // picking: how the lute plays the chord (see PICKING)
    // drums:   the beats with a drum, and how loud (0 to 1)
    // lead:    who plays the melody in every part
    // form:    the order of the parts. i = a short intro, a big letter = everybody plays,
    //          a small letter = the lute plays that part alone.
    const SONGS = {
        // A walk over the market. D Dorian, the oldest sound of them all.
        market: {
            bar: 6, beat: 0.25, picking: 'roll', drums: [[0, 0.17], [3, 0.09]], flute: 0.13, lute: 0.7,
            lead: { A: 'flute', B: 'flute', C: 'flute' },
            form: 'iAABBaCCAbBCA',
            A: ['Dm: D5 3 E5 1 F5 2', 'C: E5 2 D5 1 C5 3', 'Dm: D5 2 A4 1 D5 2 E5 1', 'Am: E5 4 C5 2',
                'Dm: F5 2 G5 1 A5 3', 'G: G5 2 F5 1 D5 3', 'Am: C5 2 D5 1 E5 2 C5 1', 'Dm: D5 6'],
            B: ['F: A5 3 G5 1 F5 2', 'C: G5 2 E5 1 C5 3', 'Dm: F5 2 E5 1 D5 2 E5 1', 'Am: C5 3 A4 3',
                'G: B4 2 C5 1 D5 3', 'F: F5 2 E5 1 C5 3', 'Am: C5 2 B4 1 C5 2 E5 1', 'Dm: D5 6'],
            C: ['G: B4 2 D5 1 G5 3', 'F: A5 2 G5 1 F5 3', 'C: E5 2 F5 1 G5 3', 'Dm: F5 2 E5 1 D5 3',
                'G: D5 2 B4 1 G4 3', 'F: A4 2 C5 1 F5 3', 'Am: E5 3 C5 2 B4 1', 'Dm: D5 6']
        },

        // The harvest dance: quick and happy, in G major. Everybody claps.
        harvest: {
            bar: 4, beat: 0.36, picking: 'bounce', drums: [[0, 0.26], [1, 0.1], [2, 0.2], [3, 0.1], [3.5, 0.08]],
            flute: 0.12, lute: 0.75,
            lead: { A: 'flute', B: 'lute', C: 'flute' },
            form: 'iAABBACCAaBBCAA',
            A: ['G: G5 .5 A5 .5 B5 1 B5 .5 A5 .5 G5 1', 'C: E5 .5 G5 .5 C6 1 B5 .5 A5 .5 G5 1',
                'G: B5 1 D6 1 B5 .5 A5 .5 G5 1', 'D: A5 1 F#5 1 D5 2',
                'G: G5 .5 A5 .5 B5 1 B5 .5 A5 .5 G5 1', 'C: E5 .5 G5 .5 C6 1 B5 .5 A5 .5 G5 1',
                'D: F#5 .5 G5 .5 A5 1 B5 .5 A5 .5 F#5 1', 'G: G5 2 D5 1 G5 1'],
            B: ['F: F5 1 A5 1 C6 1 A5 1', 'C: G5 1 E5 1 C5 2', 'F: A5 .5 A5 .5 F5 1 A5 .5 C6 .5 A5 1', 'G: B5 1 G5 1 D5 2',
                'Em: E5 .5 F#5 .5 G5 1 B5 1 G5 1', 'C: C6 1 B5 .5 A5 .5 G5 1 E5 1',
                'D: F#5 .5 E5 .5 F#5 .5 G5 .5 A5 1 D5 1', 'G: G5 3 D5 1'],
            C: ['Em: B5 1.5 A5 .5 G5 1 E5 1', 'Em: G5 .5 F#5 .5 E5 1 B4 2', 'C: C5 1 E5 1 G5 1.5 A5 .5', 'G: B5 2 D5 2',
                'Em: B5 1.5 C6 .5 B5 1 G5 1', 'D: A5 1 F#5 1 D5 1 E5 1', 'C: E5 .5 F#5 .5 G5 1 A5 1 F#5 1', 'G: G5 4']
        },

        // The king rides through the gate: a slow march in C major, with a horn.
        procession: {
            bar: 4, beat: 0.6, picking: 'march', drums: [[0, 0.3], [2, 0.18], [3, 0.12], [3.5, 0.12]],
            flute: 0.12, horn: 0.075, lute: 0.6,
            lead: { A: 'horn', B: 'flute' },
            form: 'iAABAaBA',
            A: ['C: G4 1.5 G4 .5 C5 2', 'F: A4 1.5 G4 .5 F4 2', 'C: E4 1 F4 1 G4 2', 'G: D4 3 G4 1',
                'C: C5 1.5 B4 .5 A4 1 G4 1', 'F: A4 1 F4 1 C4 2', 'G: D4 1 E4 1 F4 1 D4 1', 'C: C4 3 G4 1'],
            B: ['Am: E5 2 C5 1 D5 1', 'Em: B4 2 G4 2', 'F: A4 1 B4 1 C5 1 A4 1', 'C: G4 4',
                'Am: C5 1.5 D5 .5 E5 2', 'F: F5 1 E5 1 D5 1 C5 1', 'G: D5 2 B4 2', 'C: C5 4']
        },

        // Down by the river: a waltz in A minor, a bit wistful, with big jumps in the melody.
        river: {
            bar: 3, beat: 0.42, picking: 'waltz', drums: [], flute: 0.13, lute: 0.65,
            lead: { A: 'flute', B: 'flute', C: 'flute' },
            form: 'iAABBAaCCbBAACA',
            A: ['Am: A4 1 E5 2', 'Am: D5 .5 C5 .5 B4 1 A4 1', 'F: A4 1 F5 2', 'C: E5 1 D5 .5 C5 .5 G4 1',
                'Dm: D5 1 F5 1 A5 1', 'Am: E5 2 C5 1', 'E: B4 1 D5 1 G#4 1', 'Am: A4 3'],
            B: ['C: G5 2 E5 1', 'G: D5 1 E5 .5 D5 .5 B4 1', 'Am: C5 1 E5 1 A5 1', 'Em: G5 2 E5 1',
                'F: F5 1 A5 1 F5 1', 'C: E5 1 G5 1 C5 1', 'E: B4 .5 C5 .5 D5 1 B4 1', 'Am: A4 3'],
            C: ['F: C6 2 A5 1', 'G: B5 2 G5 1', 'Em: G5 1 E5 1 B4 1', 'Am: C5 2 A4 1',
                'F: A5 1 G5 .5 F5 .5 C5 1', 'Dm: D5 1 E5 .5 F5 .5 D5 1', 'E: E5 1 G#5 1 B5 1', 'Am: A5 3']
        },

        // Evening: a lullaby in F major that rocks like a cradle.
        lullaby: {
            bar: 3, beat: 0.62, picking: 'cradle', drums: [], flute: 0.09, lute: 0.5,
            lead: { A: 'lute', B: 'flute' },
            form: 'iaABabBaA',
            A: ['F: C5 2 A4 1', 'F: C5 2 A4 1', 'Bb: D5 1 C5 1 Bb4 1', 'F: A4 3',
                'Dm: F5 2 D5 1', 'Bb: D5 1 C5 1 Bb4 1', 'C: G4 1 A4 1 Bb4 1', 'F: F4 3'],
            B: ['Dm: A4 1 D5 2', 'Am: C5 2 A4 1', 'Bb: Bb4 1 D5 1 F5 1', 'C: E5 2 C5 1',
                'Dm: F5 1 E5 1 D5 1', 'Am: C5 3', 'C: G4 2 C5 1', 'F: F4 3']
        },

        // Evening: a story at the fireside, in D minor. The lute plays almost everything alone.
        fireside: {
            bar: 4, beat: 0.42, picking: 'story', drums: [], flute: 0.08, lute: 0.52,
            lead: { A: 'flute', B: 'flute' },
            form: 'iaabbaBAabaA',
            A: ['Dm: F5 2 E5 1 D5 1', 'Gm: D5 1.5 C5 .5 Bb4 2', 'F: A4 1 C5 1 F5 2', 'C: E5 3 C5 1',
                'Dm: D5 1 E5 1 F5 1 A5 1', 'Gm: G5 2 Bb4 1 D5 1', 'A: C#5 2 E5 2', 'Dm: D5 4'],
            B: ['Bb: F5 1 D5 1 F5 2', 'F: C5 1 A4 1 C5 2', 'Gm: D5 1 G5 1 F5 1 D5 1', 'Dm: A5 4',
                'Bb: Bb5 2 A5 1 G5 1', 'F: A5 2 F5 2', 'A: E5 1 C#5 1 E5 1 G5 1', 'Dm: F5 2 D5 2']
        },

        // Night: stars over the town, in E minor. Very slow, with long notes and a lot of space.
        starlight: {
            bar: 4, beat: 0.72, picking: 'still', drums: [], flute: 0.1, lute: 0.6,
            lead: { A: 'flute', B: 'flute' },
            form: 'iABaBbA',
            A: ['Em: B4 3 D5 1', 'G: B4 4', 'D: A4 3 F#4 1', 'Em: G4 2 E4 2',
                'C: G4 2 C5 2', 'G: B4 4', 'D: A4 2 D5 2', 'Em: E5 4'],
            B: ['C: E5 3 D5 1', 'G: D5 2 B4 2', 'D: A4 1 B4 1 D5 2', 'Em: B4 4',
                'C: G5 3 E5 1', 'G: D5 4', 'D: F#5 2 D5 1 A4 1', 'Em: B4 2 E4 2']
        }
    };

    const DAY_SONGS = [SONGS.market, SONGS.harvest, SONGS.river, SONGS.procession];
    const QUIET_SONGS = [SONGS.lullaby, SONGS.fireside, SONGS.starlight];

    // The four strings of the lute for every chord, from low to high.
    const CHORDS = {
        C: ['C3', 'G3', 'C4', 'E4'], D: ['D3', 'A3', 'D4', 'F#4'], Dm: ['D3', 'A3', 'D4', 'F4'],
        E: ['E3', 'B3', 'E4', 'G#4'], Em: ['E3', 'B3', 'E4', 'G4'], F: ['F3', 'A3', 'C4', 'F4'],
        G: ['G3', 'B3', 'D4', 'G4'], Gm: ['G3', 'Bb3', 'D4', 'G4'], A: ['A2', 'E3', 'A3', 'C#4'],
        Am: ['A2', 'E3', 'A3', 'C4'], Bb: ['Bb2', 'F3', 'Bb3', 'D4']
    };

    // How the lute plays a chord: [beat, strings]. Strings: 0 = the lowest, 3 = the highest.
    const PICKING = {
        roll: [[0, [0]], [1, [1]], [2, [2]], [3, [3]], [4, [2]], [5, [1]]],
        bounce: [[0, [0]], [1, [2, 3]], [2, [1]], [3, [2, 3]]],
        march: [[0, [0, 1]], [1, [2, 3]], [2, [1, 2, 3]]],
        waltz: [[0, [0]], [1, [1, 2, 3]], [2, [1, 2, 3]]],
        cradle: [[0, [0]], [1, [2]], [2, [3]]],
        story: [[0, [0]], [0.5, [2]], [1, [1]], [1.5, [3]], [2, [0]], [2.5, [2]], [3, [1]], [3.5, [3]]],
        still: [[0, [0, 1, 2, 3]]]
    };

    // "A4" → 440, "F#5", "Bb4". Counts the half steps from A4; every half step is 2^(1/12) times higher.
    function pitch(name) {
        const [, letter, sign, octave] = name.match(/^([A-G])([#b]?)(\d)$/);
        const steps = { C: -9, D: -7, E: -5, F: -4, G: -2, A: 0, B: 2 }[letter];
        const half = sign === '#' ? 1 : sign === 'b' ? -1 : 0;
        return 440 * 2 ** ((steps + half + (Number(octave) - 4) * 12) / 12);
    }

    // A wooden flute (a recorder): almost a pure tone, with a breath of air at the start
    // and a gentle wobble on long notes.
    function flute(ctx, { note, start, length, volume, out }) {
        const at = ctx.currentTime + start;
        const end = at + length * 0.94;     // a tiny gap between two notes, like a breath
        const gain = ctx.createGain();
        gain.gain.setValueAtTime(0.0001, at);
        gain.gain.linearRampToValueAtTime(volume, at + 0.05);
        gain.gain.linearRampToValueAtTime(volume * 0.75, Math.max(at + 0.06, end - 0.07));
        gain.gain.linearRampToValueAtTime(0.0001, end);
        gain.connect(out);

        const wobble = ctx.createOscillator();
        const depth = ctx.createGain();
        wobble.frequency.value = 4.8;
        depth.gain.setValueAtTime(0, at);
        depth.gain.linearRampToValueAtTime(length > 0.5 ? note * 0.005 : 0, at + Math.min(length, 0.7));
        wobble.connect(depth);

        [[1, 1], [2, 0.13], [3, 0.06]].forEach(([ratio, level]) => {
            const osc = ctx.createOscillator();
            const part = ctx.createGain();
            osc.frequency.value = note * ratio;
            part.gain.value = level;
            depth.connect(osc.frequency);
            osc.connect(part).connect(gain);
            osc.start(at);
            osc.stop(end + 0.02);
        });

        wobble.start(at);
        wobble.stop(end + 0.02);
        noise(ctx, { start, length: 0.07, filter: 'bandpass', freq: note * 2, volume: volume * 0.12, out });
    }

    // The sound of a small stone hall: a cloud of soft echoes that fades away in two seconds.
    function hall(ctx) {
        const length = Math.ceil(ctx.sampleRate * 2);
        const echoes = ctx.createBuffer(2, length, ctx.sampleRate);
        for (let side = 0; side < 2; side++) {
            const data = echoes.getChannelData(side);
            let soft = 0;
            for (let i = 0; i < length; i++) {
                soft = soft * 0.6 + (Math.random() * 2 - 1) * 0.4;   // stone swallows the high notes
                data[i] = soft * (1 - i / length) ** 3;
            }
        }
        const reverb = ctx.createConvolver();
        reverb.buffer = echoes;
        return reverb;
    }

    // Puts the notes of one part of a song (8 bars) on the timeline and returns when the next part starts.
    // round: which letter of song.form it is. start: the time on the clock of the audio.
    function playPart(ctx, song, round, start, out) {
        const letter = song.form[round];
        const intro = letter === 'i';
        const solo = !intro && letter !== letter.toUpperCase();   // a small letter: the lute plays alone
        const name = intro ? 'A' : letter.toUpperCase();
        const bars = intro ? [...song[name].slice(-2), ...song[name].slice(-2)] : song[name];
        const lead = solo ? 'lute' : song.lead[name];
        const lastPart = round === song.form.length - 1;

        // A human never plays perfectly on time or equally loud.
        const late = () => Math.random() * 0.018;
        const touch = () => 0.85 + Math.random() * 0.3;

        // The instruments count from "now", so turn the time on the clock into "in so many seconds".
        const now = ctx.currentTime;
        let at = start - now;

        bars.forEach((line, barNumber) => {
            const [chord, melody] = line.split(': ');
            const strings = CHORDS[chord].map(pitch);
            const ending = lastPart && barNumber === bars.length - 1;

            // 1. The chord. At the very end, all strings one shortly after the other.
            const picking = ending ? PICKING.still : PICKING[song.picking];
            picking.forEach(([beat, which]) => which.forEach((string, i) => pluck(ctx, {
                note: strings[string],
                start: at + beat * song.beat + i * (picking === PICKING.still ? 0.09 : 0.014) + late(),
                length: picking === PICKING.still ? 3 : 1.6,
                volume: song.lute * (beat === 0 ? 1.1 : 0.7) * touch() * (solo ? 0.75 : 1) / Math.sqrt(which.length),
                tone: 1900, out
            })));

            // 2. The drum
            if (!intro && !solo && !ending) {
                song.drums.forEach(([beat, volume]) =>
                    drum(ctx, { start: at + beat * song.beat, volume: volume * touch(), out }));
            }

            // 3. The melody
            if (!intro) {
                const words = melody.split(' ');
                let beat = 0;
                for (let i = 0; i < words.length; i += 2) {
                    const beats = Number(words[i + 1]);
                    const tone = {
                        note: pitch(words[i]), start: at + beat * song.beat + late(),
                        length: beats * song.beat * (ending ? 1.4 : 1), out
                    };

                    if (lead === 'flute') flute(ctx, { ...tone, volume: song.flute });
                    else if (lead === 'horn') horn(ctx, { ...tone, volume: song.horn });
                    else pluck(ctx, { ...tone, length: 1.8, volume: song.lute * 1.3 * touch(), tone: 3000 });
                    beat += beats;
                }
            }

            at += song.bar * song.beat;
        });

        return now + at;
    }

    // Evening, night and the focus page get quiet tunes, the day gets cheerful ones.
    function isQuietTime() {
        const asked = new URLSearchParams(location.search).get('hour');
        const hour = asked ? Number(asked) : new Date().getHours();
        return hour >= 19 || hour < 7 || location.pathname.endsWith('/focus');
    }

    function startMusic() {
        if (muted || !musicOn || tuneBus || document.hidden) return;
        const ctx = getAudio();
        if (!ctx) return;

        // tune → tuneBus (volume) → speakers, and a bit of it → hall → speakers
        const bus = ctx.createGain();
        const echo = ctx.createGain();
        bus.gain.value = MUSIC_VOLUME;
        echo.gain.value = 0.5;
        bus.connect(master);
        bus.connect(echo).connect(hall(ctx)).connect(master);
        tuneBus = bus;

        const quiet = isQuietTime();
        const songs = quiet ? QUIET_SONGS : DAY_SONGS;
        let turn = Math.floor(Math.random() * songs.length);   // start with a random one
        let round = 0;
        let next = ctx.currentTime + 0.15;   // when the next part starts

        // Always write the next part just before it is needed, so a long tune costs no extra power.
        // The clock of the audio stands still while the app is in the background, and so does the music.
        const write = () => {
            if (quiet !== isQuietTime()) {
                // It got dark, or the player opened the focus page: change the mood.
                stopMusic();
                setTimeout(startMusic, 1200);
                return;
            }

            if (ctx.currentTime < next - 3) return;

            next = playPart(ctx, songs[turn], round, next, bus);
            round++;

            if (round === songs[turn].form.length) {
                next += PAUSE;
                round = 0;
                turn = (turn + 1) % songs.length;
            }
        };

        write();
        musicTimer = setInterval(write, 1000);
    }

    // Fades out quickly and throws the rest of the tune away.
    function stopMusic() {
        clearInterval(musicTimer);
        if (!tuneBus) return;

        const bus = tuneBus;
        tuneBus = null;
        bus.gain.setTargetAtTime(0, audio.currentTime, 0.15);
        setTimeout(() => bus.disconnect(), 1000);
    }

    // Browsers only allow sound after the player has touched something, so the first tap starts the music.
    window.addEventListener('pointerup', startMusic);

    // Be quiet while the app is in the background, and go on where the tune stopped.
    document.addEventListener('visibilitychange', () => {
        if (!audio) return;
        if (document.hidden) audio.suspend();
        else if (!muted) audio.resume();
    });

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
            if (muted) {
                stopMusic();
            } else {
                play('tap');   // a small "on" sound, so you know it worked
                startMusic();
            }
            return muted;
        },

        isMusicOn: () => musicOn,

        // The same for the music only. Returns true when it is on now.
        toggleMusic: () => {
            musicOn = !musicOn;
            try { localStorage.setItem(MUSIC_KEY, musicOn ? '0' : '1'); } catch { }
            if (musicOn) startMusic();
            else stopMusic();
            return musicOn;
        },

        // Gives the player a text file (the backup). Phones that can share files open their share
        // menu, everything else downloads it. Returns 'shared', 'downloaded' or 'cancelled'.
        saveFile: async (name, text) => {
            const file = new File([text], name, { type: 'application/json' });
            const isPhone = window.matchMedia('(pointer: coarse)').matches;

            if (isPhone && navigator.canShare && navigator.canShare({ files: [file] })) {
                try {
                    await navigator.share({ files: [file] });
                    return 'shared';
                } catch (error) {
                    if (error.name === 'AbortError') return 'cancelled';
                    // Sharing isn't allowed here: download it instead.
                }
            }

            const link = document.createElement('a');
            link.href = URL.createObjectURL(file);
            link.download = name;
            link.click();
            setTimeout(() => URL.revokeObjectURL(link.href), 10000);
            return 'downloaded';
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
                window.addEventListener('resize', fitAndApply);
                windowListenersAdded = true;
            }

            if (started) {
                fitAndApply();
            } else {
                started = true;
                goHome();
            }
        },

        // Called by the 🧭 button: back to the start view.
        resetCamera: () => {
            if (field && scene) goHome();
        },

        // Called when the land has grown: show all of it.
        showAllLand: () => {
            camera.x = 0;
            camera.y = 0;
            camera.zoom = 1;
            fitAndApply();
        }
    };
})();