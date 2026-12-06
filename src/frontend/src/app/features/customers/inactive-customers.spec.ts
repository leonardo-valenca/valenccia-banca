import { registerLocaleData } from '@angular/common';
import localePt from '@angular/common/locales/pt';
import { LOCALE_ID } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';

import { CustomersService, InactiveCustomer } from './customers.service';
import { InactiveCustomers } from './inactive-customers';

describe('InactiveCustomers', () => {
  const daysAgo = (days: number) => new Date(Date.now() - days * 24 * 60 * 60 * 1000).toISOString();

  const customers: InactiveCustomer[] = [
    {
      id: 'c1',
      name: 'Ana Souza',
      phone: '51999990000',
      email: 'ana@example.com',
      preferredChannel: 'WhatsApp',
      acceptsCommercialContact: true,
      lastPurchaseAtUtc: daysAgo(120),
      purchaseCount: 3,
      purchaseTotal: 419.6,
    },
    {
      id: 'c2',
      name: 'Bruna Lima',
      phone: null,
      email: null,
      preferredChannel: null,
      acceptsCommercialContact: false,
      lastPurchaseAtUtc: daysAgo(100),
      purchaseCount: 1,
      purchaseTotal: 79.9,
    },
  ];

  let fixture: ComponentFixture<InactiveCustomers>;
  let component: InactiveCustomers;
  let customersService: { searchInactive: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    customersService = {
      searchInactive: vi.fn(() => of({ items: customers, totalCount: 2, page: 1, pageSize: 20 })),
    };
    registerLocaleData(localePt);

    TestBed.configureTestingModule({
      imports: [InactiveCustomers],
      providers: [
        provideRouter([]),
        { provide: LOCALE_ID, useValue: 'pt-BR' },
        { provide: CustomersService, useValue: customersService },
      ],
    });

    fixture = TestBed.createComponent(InactiveCustomers);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  function lastSearch() {
    return customersService.searchInactive.mock.calls.at(-1)?.[0];
  }

  function rows(): string[][] {
    return Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('tbody tr'), (row) =>
      Array.from(
        row.querySelectorAll('td'),
        (cell) => cell.textContent?.replace(/\s+/g, ' ').trim() ?? '',
      ),
    );
  }

  it('starts with 90 days and everyone who bought before them', () => {
    expect(lastSearch()).toEqual({ days: 90, onlyAcceptingContact: false, page: 1, pageSize: 20 });

    const [ana, bruna] = rows();
    expect(ana[1]).toContain('há 120 dias');
    expect(ana[4]).toContain('Prefere WhatsApp');
    expect(ana[4]).toContain('(51) 99999-0000');
    expect(ana[4]).toContain('ana@example.com');
    expect(bruna[4]).toBe('Não aceita contato comercial');
  });

  it('asks again from the first page when the period or the contact filter changes', async () => {
    component['onPage']({ first: 20, rows: 20 });
    expect(lastSearch()).toEqual(expect.objectContaining({ page: 2 }));

    component['onlyAcceptingContact'].setValue(true);
    expect(lastSearch()).toEqual(expect.objectContaining({ onlyAcceptingContact: true, page: 1 }));

    component['days'].setValue(30);
    await new Promise((resolve) => setTimeout(resolve, 450));
    expect(lastSearch()).toEqual(expect.objectContaining({ days: 30, page: 1 }));
  });

  it('does not search a period outside one day to ten years', () => {
    const calls = customersService.searchInactive.mock.calls.length;

    component['days'].setValue(0);
    component['load']();

    expect(component['daysError']()).toBe('Informe um período de 1 a 3.650 dias.');
    expect(customersService.searchInactive.mock.calls.length).toBe(calls);
  });
});
