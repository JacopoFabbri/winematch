import { TestBed } from '@angular/core/testing';
import { SafetyCodeDialog } from './safety-code-dialog';

const CODE = '0123456789'.repeat(6);

function settle(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, 20));
}

describe('SafetyCodeDialog', () => {
  it('shows the digits in groups and the QR, and verifies only on a match', async () => {
    const fixture = TestBed.createComponent(SafetyCodeDialog);
    fixture.componentRef.setInput('code', CODE);
    fixture.componentRef.setInput('name', 'Anna');
    fixture.componentRef.setInput('open', true);
    const emitted: boolean[] = [];
    fixture.componentInstance.verifiedChange.subscribe((v) => emitted.push(v));
    fixture.detectChanges();
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect((fixture.nativeElement as HTMLElement).querySelector('img')?.getAttribute('src')).toMatch(/^data:image\/svg/);
    });
    const element = fixture.nativeElement as HTMLElement;
    const dialog = fixture.componentInstance as unknown as { compare(read: string | null): void };

    expect([...element.querySelectorAll('code')].map((c) => c.textContent)).toHaveLength(12);
    expect(element.textContent).toContain('quello che vede Anna');

    dialog.compare(null);
    await settle();
    fixture.detectChanges();
    expect(element.textContent).toContain("non c'è un QR leggibile");
    expect(emitted).toEqual([]);

    dialog.compare('9'.repeat(60));
    fixture.detectChanges();
    expect(element.textContent).toContain('I codici sono diversi');
    dialog.compare(CODE);
    fixture.detectChanges();
    expect(element.textContent).toContain('la chat è verificata');
    expect(emitted).toEqual([false, true]);
  });
});
