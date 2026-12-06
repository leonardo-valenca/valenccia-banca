import { registerLocaleData } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import localePt from '@angular/common/locales/pt';
import { LOCALE_ID, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { MessageService } from 'primeng/api';
import { of, throwError } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { SaleDetail } from './sale-detail';
import { Sale, SalesService } from './sales.service';

describe('SaleDetail', () => {
  // The page shows the browser's local time, so the instants come from local time and the
  // expected text holds on a machine in any time zone, such as the UTC runners of the CI.
  const sale: Sale = {
    id: 's1',
    number: 12,
    createdAtUtc: new Date(2026, 10, 15, 14, 45).toISOString(),
    customerId: 'c1',
    customerName: 'Ana Souza',
    operatorName: 'João Lima',
    paymentMethod: 'DebitCard',
    total: 239.7,
    items: [
      {
        variantId: 'v1',
        productId: 'p1',
        productName: 'Camiseta Básica',
        modelCode: 'CAMBAS',
        color: 'Preto',
        size: 'M',
        sku: 'CAMBAS-PRE-M',
        quantity: 3,
        unitPrice: 79.9,
        subtotal: 239.7,
      },
    ],
    cancellation: null,
  };

  let isAdministrator: boolean;
  let salesService: { get: ReturnType<typeof vi.fn>; cancel: ReturnType<typeof vi.fn> };
  let harness: RouterTestingHarness;

  async function open(): Promise<SaleDetail> {
    registerLocaleData(localePt);
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'vendas/:id', component: SaleDetail }]),
        { provide: LOCALE_ID, useValue: 'pt-BR' },
        MessageService,
        { provide: SalesService, useValue: salesService },
        { provide: AuthService, useValue: { isAdministrator: signal(isAdministrator) } },
      ],
    });

    harness = await RouterTestingHarness.create();
    const component = await harness.navigateByUrl('/vendas/s1', SaleDetail);
    await harness.fixture.whenStable();
    return component;
  }

  function page(): HTMLElement {
    return harness.routeNativeElement as HTMLElement;
  }

  function buttons(): (string | undefined)[] {
    return Array.from(page().querySelectorAll('button'), (button) => button.textContent?.trim());
  }

  beforeEach(() => {
    isAdministrator = true;
    salesService = {
      get: vi.fn(() => of(sale)),
      cancel: vi.fn((_id, reason) =>
        of({
          ...sale,
          cancellation: {
            cancelledAtUtc: new Date(2026, 10, 15, 15, 0).toISOString(),
            cancelledByName: 'Maria Silva',
            reason,
          },
        }),
      ),
    };
  });

  it('shows the items, the total, the customer and how it was paid', async () => {
    await open();

    const text = page().textContent?.replace(/\s+/g, ' ');
    expect(text).toContain('Venda nº 12');
    expect(text).toContain('15/11/2026 14:45');
    expect(text).toContain('Cartão de débito');
    expect(text).toContain('João Lima');
    expect(page().querySelector('a[href="/clientes/c1"]')?.textContent?.trim()).toBe('Ana Souza');
    expect(text).toMatch(/CAMBAS-PRE-M\s*3\s*R\$\s79,90\s*R\$\s239,70/);
  });

  it('lets an administrator cancel with a reason', async () => {
    const component = await open();
    expect(buttons()).toContain('Cancelar venda');

    component['openCancel']();
    component['confirmCancel']();
    expect(salesService.cancel).not.toHaveBeenCalled();

    component['reason'].setValue('Venda lançada em dobro');
    component['confirmCancel']();
    await harness.fixture.whenStable();

    expect(salesService.cancel).toHaveBeenCalledWith('s1', 'Venda lançada em dobro');
    expect(
      page().querySelector('[data-testid="sale-cancellation"]')?.textContent?.replace(/\s+/g, ' '),
    ).toContain('por Maria Silva. Motivo: Venda lançada em dobro.');
    expect(buttons()).not.toContain('Cancelar venda');
  });

  it('does not offer the cancellation to an attendant', async () => {
    isAdministrator = false;

    await open();

    expect(buttons()).not.toContain('Cancelar venda');
  });

  it('says the sale was not found when the API answers 404', async () => {
    salesService.get.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 404 })));

    const component = await open();

    expect(component['loadError']()).toBe('Venda não encontrada.');
  });
});
