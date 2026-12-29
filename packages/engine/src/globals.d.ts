// Timer globals available in Node and browsers.
// Declared here so the engine needs neither DOM nor Node type libraries.
declare function setTimeout(fn: () => void, ms?: number): unknown;
declare function clearTimeout(handle: any): void;
declare function queueMicrotask(fn: () => void): void;
