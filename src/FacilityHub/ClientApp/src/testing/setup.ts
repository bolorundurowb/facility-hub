// jsdom lacks IntersectionObserver and the inert property, both of which CoreUI components use when they render.
class IntersectionObserverStub {
  observe() {}
  unobserve() {}
  disconnect() {}
  takeRecords() { return []; }
}

if (!('IntersectionObserver' in globalThis)) {
  Object.assign(globalThis, { IntersectionObserver: IntersectionObserverStub });
}

if (!('inert' in HTMLElement.prototype)) {
  Object.defineProperty(HTMLElement.prototype, 'inert', {
    get(this: HTMLElement) { return this.hasAttribute('inert'); },
    set(this: HTMLElement, value: boolean) { this.toggleAttribute('inert', value); },
  });
}

beforeEach(() => {
  localStorage.clear();
});
