import { Component, signal } from '@angular/core';
import { createEvent, fireEvent, render, screen } from '@testing-library/angular';
import { Sheet } from './sheet';

@Component({
  imports: [Sheet],
  template: `<app-sheet heading="Období" icon="calendar" [(open)]="open"
    ><header>Kalendář</header>
    <p>Obsah</p></app-sheet
  >`,
})
class Host {
  readonly open = signal(true);
}

function pointer(
  element: Element,
  type: 'pointerDown' | 'pointerMove' | 'pointerUp',
  clientY: number,
  time: number,
): void {
  const event = createEvent[type](element, { button: 0, clientY, pointerId: 1 });
  Object.defineProperty(event, 'timeStamp', { value: time });
  fireEvent(element, event);
}

function drag(element: Element, distance: number, duration: number): void {
  pointer(element, 'pointerDown', 100, 0);
  pointer(element, 'pointerMove', 100 + distance, duration / 2);
  pointer(element, 'pointerUp', 100 + distance, duration);
}

describe('DragClose', () => {
  // jsdom has no pointer capture.
  beforeAll(() => {
    Element.prototype.setPointerCapture = () => undefined;
    Element.prototype.releasePointerCapture = () => undefined;
    Element.prototype.hasPointerCapture = () => true;
  });

  it('closes a sheet dragged down by its header and keeps it open on a slow short drag', async () => {
    const { fixture } = await render(Host);
    const heading = screen.getByRole('heading', { name: 'Období', hidden: true });
    Object.defineProperty(screen.getByRole('dialog', { hidden: true }), 'offsetHeight', { value: 400 });

    drag(heading, 40, 1000);
    expect(fixture.componentInstance.open()).toBe(true);

    drag(heading, 120, 1000);
    expect(fixture.componentInstance.open()).toBe(false);
  });

  it('closes on a short fast flick but not on a drag of the content or of a header in it', async () => {
    const { fixture } = await render(Host);

    drag(screen.getByText('Obsah'), 120, 50);
    drag(screen.getByText('Kalendář'), 120, 50);
    expect(fixture.componentInstance.open()).toBe(true);

    drag(screen.getByRole('heading', { name: 'Období', hidden: true }), 40, 50);
    expect(fixture.componentInstance.open()).toBe(false);
  });
});
