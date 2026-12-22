// Small helpers that the C# code calls through IJSRuntime.
window.taskKeep = {
    // Where an element is on the screen right now: [left, top, width, height] in CSS pixels.
    rect: (element) => {
        const r = element.getBoundingClientRect();
        return [r.left, r.top, r.width, r.height];
    }
};