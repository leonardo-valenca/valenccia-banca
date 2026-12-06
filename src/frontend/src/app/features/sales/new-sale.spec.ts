import { registerLocaleData } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import localePt from '@angular/common/locales/pt';
import { LOCALE_ID } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { of, throwError } from 'rxjs';

import { Customer, CustomersService } from '../customers/customers.service';
import { StockProduct, StockService } from '../stock/stock.service';
import { NewSale } from './new-sale';
import { SalesService } from './sales.service';

describe('NewSale', () => {
  const shirt: StockProduct = {
    id: 'p1',
    modelCode: 'CAMBAS',
    name: 'Camiseta Básica',
    categoryName: 'Camisetas',
    price: 79.9,
    isActive: true,
    variants: [
      {
        id: 'v1',
        color: 'Preto',
        size: 'M',
        sku: 'CAMBAS-PRE-M',
        isActive: true,
        stockQuantity: 3,
      },
      {
        id: 'v2',
        color: 'Preto',
        size: 'P',
        sku: 'CAMBAS-PRE-P',
        isActive: true,
        stockQuantity: 0,
      },
    ],
  };

  let fixture: ComponentFixture<NewSale>;
  let component: NewSale;
  let stockService: { search: ReturnType<typeof vi.fn> };
  let salesService: { register: ReturnType<typeof vi.fn> };
  let router: Router;

  beforeEach(async () => {
    stockService = {
      search: vi.fn(() => of({ items: [shirt], totalCount: 1, page: 1, pageSize: 8 })),
    };
    salesService = {
      register: vi.fn(() => of({ id: 's1', number: 7 })),
    };
    registerLocaleData(localePt);

    TestBed.configureTestingModule({
      imports: [NewSale],
      providers: [
        provideRouter([]),
        { provide: LOCALE_ID, useValue: 'pt-BR' },
        MessageService,
        { provide: StockService, useValue: stockService },
        { provide: SalesService, useValue: salesService },
        {
          provide: CustomersService,
          useValue: { search: () => of({ items: [], totalCount: 0, page: 1, pageSize: 8 }) },
        },
      ],
    });

    fixture = TestBed.createComponent(NewSale);
    component = fixture.componentInstance;
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    await fixture.whenStable();
  });

  function typeSkuAndPressEnter(sku: string): void {
    component['search'].setValue(sku);
    component['addTypedSku'](new KeyboardEvent('keydown', { key: 'Enter' }));
  }

  it('adds a piece by its full SKU and adds one more when it is typed again', () => {
    typeSkuAndPressEnter('cambas-pre-m');
    typeSkuAndPressEnter('CAMBAS-PRE-M');

    expect(component['cart']()).toEqual([
      expect.objectContaining({ variantId: 'v1', unitPrice: 79.9, available: 3, quantity: 2 }),
    ]);
    expect(component['total']()).toBeCloseTo(159.8);
    expect(component['search'].value).toBe('');
  });

  it('lists the pieces found and does not add one without stock', async () => {
    component['findProducts']('Camiseta');
    await fixture.whenStable();

    const buttons = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll<HTMLButtonElement>(
        'ul[aria-label="Peças encontradas"] button',
      ),
    );
    expect(buttons.map((button) => button.disabled)).toEqual([false, true]);

    component['add'](shirt, shirt.variants[1]);
    expect(component['cart']()).toEqual([]);
  });

  it('warns when the quantity is above the balance the screen knows', async () => {
    typeSkuAndPressEnter('CAMBAS-PRE-M');
    component['setQuantity']('v1', 5);
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Saldo: 3');
  });

  it('sends only the variants and quantities, and opens the registered sale', () => {
    typeSkuAndPressEnter('CAMBAS-PRE-M');
    component['setQuantity']('v1', 2);
    component['paymentMethod'].setValue('Pix');
    component['useCreatedCustomer']({ id: 'c1', name: 'Ana Souza' } as Customer);

    component['confirm']();

    expect(salesService.register).toHaveBeenCalledWith({
      customerId: 'c1',
      paymentMethod: 'Pix',
      items: [{ variantId: 'v1', quantity: 2 }],
    });
    expect(router.navigate).toHaveBeenCalledWith(['/vendas', 's1']);
  });

  it('asks for a piece and a payment method before registering', async () => {
    component['confirm']();
    expect(component['formError']()).toBe('Inclua ao menos uma peça na venda.');

    typeSkuAndPressEnter('CAMBAS-PRE-M');
    component['confirm']();
    await fixture.whenStable();

    expect(salesService.register).not.toHaveBeenCalled();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Escolha a forma de pagamento.',
    );
  });

  it('shows the server message when a piece ran out in the meantime', () => {
    salesService.register.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { errors: { 'Sale.NotEnoughStock': ['O saldo de CAMBAS-PRE-M é 0.'] } },
          }),
      ),
    );
    typeSkuAndPressEnter('CAMBAS-PRE-M');
    component['paymentMethod'].setValue('Cash');

    component['confirm']();

    expect(component['formError']()).toBe('O saldo de CAMBAS-PRE-M é 0.');
    expect(router.navigate).not.toHaveBeenCalled();
  });

  it('says so when the typed SKU matches nothing active', () => {
    stockService.search.mockReturnValue(of({ items: [], totalCount: 0, page: 1, pageSize: 8 }));

    typeSkuAndPressEnter('XYZ-1');

    expect(component['searchMessage']()).toBe('Nenhuma peça ativa encontrada para XYZ-1.');
    expect(component['cart']()).toEqual([]);
  });
});
