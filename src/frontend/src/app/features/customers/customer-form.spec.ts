import { registerLocaleData } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import localePt from '@angular/common/locales/pt';
import { LOCALE_ID, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Confirmation, ConfirmationService, MessageService } from 'primeng/api';
import { of, throwError } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { SalesService } from '../sales/sales.service';
import { CustomerForm } from './customer-form';
import { Customer, CustomersService } from './customers.service';

describe('CustomerForm', () => {
  // The page shows the browser's local time, so the instants come from local time and the
  // expected text holds on a machine in any time zone, such as the UTC runners of the CI.
  const customer: Customer = {
    id: 'c1',
    name: 'Ana Souza',
    phone: '51999990000',
    email: 'ana@example.com',
    preferredChannel: 'WhatsApp',
    acceptsCommercialContact: true,
    commercialContactRecordedAtUtc: new Date(2026, 10, 15, 13, 30).toISOString(),
    commercialContactRecordedByName: 'Maria Silva',
    isActive: true,
    isAnonymized: false,
    createdAtUtc: new Date(2026, 10, 15, 13, 30).toISOString(),
    purchases: { count: 2, total: 319.6, lastAtUtc: new Date(2026, 10, 15, 14, 0).toISOString() },
  };

  let isAdministrator: boolean;
  let customersService: Record<string, ReturnType<typeof vi.fn>>;
  let salesService: { search: ReturnType<typeof vi.fn> };
  let router: Router;
  let harness: RouterTestingHarness;

  async function open(url: string): Promise<CustomerForm> {
    // As in app.config.ts, so dates are formatted the way users see them.
    registerLocaleData(localePt);

    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: 'clientes/novo', component: CustomerForm },
          { path: 'clientes/:id', component: CustomerForm },
        ]),
        { provide: LOCALE_ID, useValue: 'pt-BR' },
        MessageService,
        ConfirmationService,
        { provide: CustomersService, useValue: customersService },
        { provide: SalesService, useValue: salesService },
        { provide: AuthService, useValue: { isAdministrator: signal(isAdministrator) } },
      ],
    });

    harness = await RouterTestingHarness.create();
    const component = await harness.navigateByUrl(url, CustomerForm);
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
    await harness.fixture.whenStable();
    return component;
  }

  function page(): HTMLElement {
    return harness.routeNativeElement as HTMLElement;
  }

  function buttons(): (string | undefined)[] {
    return Array.from(page().querySelectorAll('button'), (button) => button.textContent?.trim());
  }

  function acceptConfirmation(): void {
    vi.spyOn(TestBed.inject(ConfirmationService), 'confirm').mockImplementation(
      (confirmation: Confirmation) => {
        confirmation.accept?.();
        return TestBed.inject(ConfirmationService);
      },
    );
  }

  beforeEach(() => {
    isAdministrator = true;
    salesService = {
      search: vi.fn(() =>
        of({
          items: [
            {
              id: 's1',
              number: 12,
              createdAtUtc: new Date(2026, 10, 15, 14, 0).toISOString(),
              customerId: 'c1',
              customerName: 'Ana Souza',
              operatorName: 'Maria Silva',
              paymentMethod: 'Pix',
              pieceCount: 4,
              total: 319.6,
              isCancelled: false,
            },
          ],
          totalCount: 1,
          page: 1,
          pageSize: 10,
        }),
      ),
    };
    customersService = {
      get: vi.fn(() => of(customer)),
      create: vi.fn((fields) => of({ ...customer, ...fields, id: 'new-id' })),
      update: vi.fn((_id, fields) => of({ ...customer, ...fields })),
      setActive: vi.fn(() => of(void 0)),
      anonymize: vi.fn(() => of(void 0)),
      delete: vi.fn(() => of(void 0)),
    };
  });

  it('registers a customer with only the name, starting without commercial contact', async () => {
    const component = await open('/clientes/novo');
    component['form'].controls.name.setValue('Ana Souza');

    component['save']();

    expect(customersService['create']).toHaveBeenCalledWith({
      name: 'Ana Souza',
      phone: null,
      email: null,
      preferredChannel: null,
      acceptsCommercialContact: false,
    });
    expect(router.navigate).toHaveBeenCalledWith(['/clientes', 'new-id']);
  });

  it('does not save a phone without area code or a channel without its contact', async () => {
    const component = await open('/clientes/novo');
    component['form'].patchValue({ name: 'Ana Souza', phone: '99999-0000' });

    component['save']();
    expect(component['form'].controls.phone.hasError('phoneFormat')).toBe(true);

    component['form'].patchValue({ phone: '', email: '', preferredChannel: 'Email' });
    component['save']();
    expect(component['form'].hasError('channelWithoutContact')).toBe(true);

    expect(customersService['create']).not.toHaveBeenCalled();
  });

  it('shows a saved customer with the phone formatted and who recorded the consent', async () => {
    const component = await open('/clientes/c1');

    expect(component['form'].getRawValue()).toEqual({
      name: 'Ana Souza',
      phone: '(51) 99999-0000',
      email: 'ana@example.com',
      preferredChannel: 'WhatsApp',
      acceptsCommercialContact: true,
    });
    expect(
      page().querySelector('[data-testid="consent-record"]')?.textContent?.replace(/\s+/g, ' '),
    ).toContain('Autorização registrada em 15/11/2026 13:30 por Maria Silva.');
  });

  it('shows the purchases of the customer with their totals', async () => {
    await open('/clientes/c1');

    expect(salesService.search).toHaveBeenCalledWith(
      expect.objectContaining({ customerId: 'c1', page: 1, pageSize: 10 }),
    );
    const summary = Array.from(
      page().querySelectorAll('[data-testid="purchase-summary"] dd'),
      (value) => value.textContent?.trim(),
    );
    expect(summary).toEqual(['2', expect.stringMatching(/R\$\s319,60/), '15/11/2026']);
    expect(page().querySelector('a[href="/vendas/s1"]')?.textContent?.trim()).toBe('Venda nº 12');
  });

  it('saves the changes and shows the customer the server answers with', async () => {
    customersService['update'].mockReturnValue(
      of({
        ...customer,
        acceptsCommercialContact: false,
        commercialContactRecordedByName: 'João Lima',
      }),
    );
    const component = await open('/clientes/c1');

    component['form'].controls.acceptsCommercialContact.setValue(false);
    component['save']();

    expect(customersService['update']).toHaveBeenCalledWith(
      'c1',
      expect.objectContaining({ phone: '(51) 99999-0000', acceptsCommercialContact: false }),
    );
    expect(component['customer']()?.commercialContactRecordedByName).toBe('João Lima');
    expect(component['form'].pristine).toBe(true);
  });

  it('lets an administrator anonymize or delete after confirmation', async () => {
    const component = await open('/clientes/c1');
    expect(buttons()).toEqual(expect.arrayContaining(['Inativar', 'Anonimizar', 'Excluir']));
    acceptConfirmation();

    component['confirmAnonymize'](customer);
    expect(customersService['anonymize']).toHaveBeenCalledWith('c1');
    expect(customersService['get']).toHaveBeenCalledTimes(2);

    component['confirmDelete'](customer);
    expect(customersService['delete']).toHaveBeenCalledWith('c1');
    expect(router.navigateByUrl).toHaveBeenCalledWith('/clientes');
  });

  it('lets an attendant inactivate a customer but not erase the data', async () => {
    isAdministrator = false;
    const component = await open('/clientes/c1');

    expect(buttons()).toContain('Inativar');
    expect(buttons()).not.toContain('Anonimizar');
    expect(buttons()).not.toContain('Excluir');

    acceptConfirmation();
    component['confirmStatus'](customer);
    expect(customersService['setActive']).toHaveBeenCalledWith('c1', false);
    expect(component['customer']()?.isActive).toBe(false);
  });

  it('shows an anonymized customer read only', async () => {
    customersService['get'].mockReturnValue(
      of({
        ...customer,
        name: 'Cliente anonimizado',
        phone: null,
        email: null,
        preferredChannel: null,
        acceptsCommercialContact: false,
        isActive: false,
        isAnonymized: true,
      }),
    );

    const component = await open('/clientes/c1');

    expect(component['form'].disabled).toBe(true);
    expect(page().textContent).toContain('Os dados pessoais deste cliente foram apagados.');
    expect(buttons()).not.toContain('Salvar alterações');
    expect(buttons()).not.toContain('Anonimizar');
  });

  it('says the customer was not found when the API answers 404', async () => {
    customersService['get'].mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 404 })),
    );

    const component = await open('/clientes/other-store-customer');

    expect(component['loadError']()).toBe('Cliente não encontrado.');
  });
});
