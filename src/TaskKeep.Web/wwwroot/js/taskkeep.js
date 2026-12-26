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

    // ---------- Sound (for the focus timer) ----------
    // Phones only allow sound after the player taps something, so unlockSound() is called on a tap
    // (Start, Resume) and keeps the audio ready for the chime that comes later.
    let audio = null;

    function getAudio() {
        if (!audio) {
            const AudioContext = window.AudioContext || window.webkitAudioContext;
            if (!AudioContext) return null;
            audio = new AudioContext();
        }
        if (audio.state === 'suspended') audio.resume();
        return audio;
    }

    // Three soft rising notes, made in code (no sound file needed).
    function chime() {
        const ctx = getAudio();
        if (!ctx) return;

        [660, 880, 990].forEach((frequency, i) => {
            const start = ctx.currentTime + i * 0.22;
            const tone = ctx.createOscillator();
            const volume = ctx.createGain();
            tone.type = 'sine';
            tone.frequency.value = frequency;
            volume.gain.setValueAtTime(0.0001, start);
            volume.gain.exponentialRampToValueAtTime(0.25, start + 0.02);
            volume.gain.exponentialRampToValueAtTime(0.0001, start + 0.7);
            tone.connect(volume).connect(ctx.destination);
            tone.start(start);
            tone.stop(start + 0.75);
        });
    }

    window.taskKeep = {
        unlockSound: () => { getAudio(); },
        chime: chime,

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