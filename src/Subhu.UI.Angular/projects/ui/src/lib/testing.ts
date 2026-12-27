import { Type } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';

// Helpers for the tests. The package does not contain this file, because nothing in public-api.ts uses it.

export async function render<T>(type: Type<T>): Promise<Page<T>> {
  const fixture = TestBed.createComponent(type);
  document.body.append(fixture.nativeElement);
  await fixture.whenStable();
  return new Page(fixture);
}

/** Acts on a rendered component as a user does. */
export class Page<T> {
  constructor(readonly fixture: ComponentFixture<T>) {}

  get host(): T {
    return this.fixture.componentInstance;
  }

  get<E extends HTMLElement = HTMLElement>(selector: string): E {
    const found = this.fixture.nativeElement.querySelector(selector);
    if (!found) {
      throw new Error(`Nothing matches ${selector}.`);
    }

    return found;
  }

  all(selector: string): HTMLElement[] {
    return [...this.fixture.nativeElement.querySelectorAll(selector)];
  }

  texts(selector: string): string[] {
    return this.all(selector).map((element) => element.textContent!.trim());
  }

  input(selector: string): HTMLInputElement {
    return this.get<HTMLInputElement>(selector);
  }

  /** Replaces the text and stays in the editor. */
  async type(selector: string, text: string): Promise<void> {
    const input = this.input(selector);
    input.focus();
    input.value = text;
    input.dispatchEvent(new Event('input', { bubbles: true }));
    await this.settle();
  }

  /** Replaces the text and leaves the editor. */
  async enter(selector: string, text: string): Promise<void> {
    await this.type(selector, text);
    this.input(selector).dispatchEvent(new Event('change', { bubbles: true }));
    this.input(selector).blur();
    await this.settle();
  }

  async key(selector: string, ...keys: string[]): Promise<KeyboardEvent> {
    let event!: KeyboardEvent;
    for (const key of keys) {
      event = new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true });
      this.get(selector).dispatchEvent(event);
      await this.settle();
    }

    return event;
  }

  async click(selector: string): Promise<void> {
    this.get(selector).click();
    await this.settle();
  }

  settle(): Promise<unknown> {
    return this.fixture.whenStable();
  }
}
