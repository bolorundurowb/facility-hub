import { ComponentFixture } from '@angular/core/testing';

const find = (fixture: ComponentFixture<unknown>, selector: string): HTMLElement => {
  const element = fixture.nativeElement.querySelector(selector);
  if (!element) {
    throw new Error(`No element matches "${selector}"`);
  }
  return element;
};

export const text = (fixture: ComponentFixture<unknown>, selector: string): string =>
  find(fixture, selector).textContent?.trim() ?? '';

export const typeInto = async (fixture: ComponentFixture<unknown>, selector: string, value: string) => {
  const input = find(fixture, selector) as HTMLInputElement;
  input.value = value;
  input.dispatchEvent(new Event('input'));
  fixture.detectChanges();
  await fixture.whenStable();
};

export const click = async (fixture: ComponentFixture<unknown>, selector: string) => {
  find(fixture, selector).click();
  fixture.detectChanges();
  await fixture.whenStable();
  fixture.detectChanges();
};

export const button = (fixture: ComponentFixture<unknown>, selector: string): HTMLButtonElement =>
  find(fixture, selector) as HTMLButtonElement;

// CoreUI keeps hidden modals in the DOM, so their buttons are left out of what the page offers.
export const buttonTexts = (fixture: ComponentFixture<unknown>): string[] =>
  Array.from(fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>)
    .filter(b => !b.closest('c-modal'))
    .map(b => b.textContent?.trim() ?? '');

// Forms open in modals whose submit button often repeats the label of the button that opens them.
export const clickButtonLabelled = async (fixture: ComponentFixture<unknown>, label: string, position: 'first' | 'last' = 'first') => {
  const matches = Array.from(fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>)
    .filter(b => b.textContent?.trim() === label);
  if (!matches.length) {
    throw new Error(`No button is labelled "${label}"`);
  }
  matches[position === 'first' ? 0 : matches.length - 1].click();
  fixture.detectChanges();
  await fixture.whenStable();
  fixture.detectChanges();
};
