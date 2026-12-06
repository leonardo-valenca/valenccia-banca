import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';

import { Customers } from './customers';
import { CustomersService } from './customers.service';

describe('Customers', () => {
  let fixture: ComponentFixture<Customers>;
  let component: Customers;
  let customersService: { search: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    customersService = {
      search: vi.fn(() =>
        of({
          items: [
            {
              id: 'c1',
              name: 'Ana Souza',
              phone: '51999990000',
              email: 'ana@example.com',
              acceptsCommercialContact: true,
              isActive: true,
              isAnonymized: false,
            },
            {
              id: 'c2',
              name: 'Cliente anonimizado',
              phone: null,
              email: null,
              acceptsCommercialContact: false,
              isActive: false,
              isAnonymized: true,
            },
          ],
          totalCount: 2,
          page: 1,
          pageSize: 20,
        }),
      ),
    };

    TestBed.configureTestingModule({
      imports: [Customers],
      providers: [provideRouter([]), { provide: CustomersService, useValue: customersService }],
    });

    fixture = TestBed.createComponent(Customers);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  function lastSearch() {
    return customersService.search.mock.calls.at(-1)?.[0];
  }

  it('lists the active customers with the phone formatted and the contact choice', () => {
    expect(lastSearch()).toEqual({ search: '', isActive: true, page: 1, pageSize: 20 });

    const rows = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('tbody tr'),
      (row) => Array.from(row.querySelectorAll('td'), (cell) => cell.textContent?.trim()),
    );
    expect(rows[0]).toEqual(['Ana Souza', '(51) 99999-0000', 'ana@example.com', 'Aceita', 'Ativo']);
    expect(rows[1]).toEqual(['Cliente anonimizado', '', '', 'Não aceita', 'Anonimizado']);
  });

  it('asks for the page the table moves to and starts over on a new filter', () => {
    component['onPage']({ first: 40, rows: 20 });
    expect(lastSearch()).toEqual(expect.objectContaining({ page: 3 }));

    component['status'].setValue('all');
    expect(lastSearch()).toEqual(expect.objectContaining({ isActive: null, page: 1 }));
  });
});
